using Fregues.Agent;
using Fregues.Domain;
using Fregues.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Fregues.Api.Servicos;

public record ResultadoPedido(Pedido? Pedido, IReadOnlyList<string> Erros);

public class ServicoPedidos
{
    private static readonly SemaphoreSlim TravaEstoque = new(1, 1);
    private static readonly string[] FaixasEtarias = { "ate-29", "30-44", "45-59", "60-mais", "prefiro-nao-dizer" };

    private readonly FreguesDbContext _contexto;
    private readonly CatalogoBanco _catalogo;
    private readonly Loja _loja;
    private readonly ServicoMetricas _metricas;
    private readonly TimeProvider _relogio;

    public ServicoPedidos(FreguesDbContext contexto, CatalogoBanco catalogo, Loja loja, ServicoMetricas metricas, TimeProvider relogio)
    {
        _contexto = contexto;
        _catalogo = catalogo;
        _loja = loja;
        _metricas = metricas;
        _relogio = relogio;
    }

    public async Task<ResultadoPedido> CriarAsync(SessaoChat sessao, RequisicaoPedido requisicao, CancellationToken cancellationToken)
    {
        if (sessao.Estado != EstadoSessao.AguardandoDadosEntrega)
        {
            return Falha("O pedido ainda não foi confirmado na conversa.");
        }

        var dados = new DadosEntrega(
            requisicao.Nome ?? string.Empty,
            requisicao.Telefone ?? string.Empty,
            requisicao.Endereco ?? string.Empty,
            requisicao.Bairro ?? string.Empty,
            requisicao.FormaPagamento,
            requisicao.TrocoPara,
            requisicao.Observacao);

        var erros = dados.Validar().ToList();
        var frete = _loja.CalcularFrete(dados.Bairro);
        if (!frete.Atende)
        {
            erros.Add(frete.Mensagem);
        }

        if (requisicao.FaixaEtaria is not null && !FaixasEtarias.Contains(requisicao.FaixaEtaria))
        {
            erros.Add("Faixa etária inválida.");
        }

        if (erros.Count > 0)
        {
            return new ResultadoPedido(null, erros);
        }

        await TravaEstoque.WaitAsync(cancellationToken);
        try
        {
            var ids = sessao.Carrinho.Itens.Select(i => i.ProdutoId).ToList();
            var produtos = await _contexto.Produtos.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, cancellationToken);

            foreach (var item in sessao.Carrinho.Itens)
            {
                if (!produtos.TryGetValue(item.ProdutoId, out var produto) || !produto.Ativo)
                {
                    return Falha($"{item.Nome} não está mais disponível.");
                }

                if (produto.Preco != item.PrecoUnitario)
                {
                    return Falha($"O preço de {item.Nome} mudou para {Moeda.Formatar(produto.Preco)}. Chame a loja pelo WhatsApp {_loja.Whatsapp} para concluir.");
                }

                if (produto.Estoque < item.Quantidade)
                {
                    return Falha($"O estoque de {item.Nome} mudou. Agora há {produto.Estoque.ToString("0.##", Moeda.FormatoBrasileiro)}.");
                }
            }

            foreach (var item in sessao.Carrinho.Itens)
            {
                produtos[item.ProdutoId].Estoque -= item.Quantidade;
            }

            var agora = _relogio.GetUtcNow();
            var pedido = Pedido.Criar(sessao.Id, sessao.Carrinho, frete, dados, agora);
            _contexto.Pedidos.Add(pedido);
            await _contexto.SaveChangesAsync(cancellationToken);

            sessao.Estado = EstadoSessao.Finalizada;
            sessao.PedidoId = pedido.Id;
            await _metricas.RegistrarConclusaoAsync(sessao, pedido, requisicao.FaixaEtaria, cancellationToken);
            await _catalogo.RecarregarAsync(cancellationToken);
            return new ResultadoPedido(pedido, Array.Empty<string>());
        }
        finally
        {
            TravaEstoque.Release();
        }
    }

    public async Task<IReadOnlyList<Pedido>> ListarAsync(CancellationToken cancellationToken)
    {
        var pedidos = await _contexto.Pedidos.AsNoTracking().Include(p => p.Itens).ToListAsync(cancellationToken);
        return pedidos.OrderByDescending(p => p.CriadoEm).Take(100).ToList();
    }

    public async Task<Pedido?> AlterarStatusAsync(int id, StatusPedido status, CancellationToken cancellationToken)
    {
        var pedido = await _contexto.Pedidos.Include(p => p.Itens).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pedido is null)
        {
            return null;
        }

        if (pedido.Status == StatusPedido.Recebido && status != StatusPedido.Recebido)
        {
            pedido.AceitoEm ??= _relogio.GetUtcNow();
        }

        if (status == StatusPedido.Cancelado && pedido.Status != StatusPedido.Cancelado)
        {
            var ids = pedido.Itens.Select(i => i.ProdutoId).ToList();
            var produtos = await _contexto.Produtos.Where(p => ids.Contains(p.Id)).ToListAsync(cancellationToken);
            foreach (var produto in produtos)
            {
                produto.Estoque += pedido.Itens.Where(i => i.ProdutoId == produto.Id).Sum(i => i.Quantidade);
            }
        }

        pedido.Status = status;
        await _contexto.SaveChangesAsync(cancellationToken);
        await _catalogo.RecarregarAsync(cancellationToken);
        return pedido;
    }

    private static ResultadoPedido Falha(string erro) => new(null, new[] { erro });
}
