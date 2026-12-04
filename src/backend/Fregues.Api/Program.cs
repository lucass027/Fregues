using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Fregues.Agent;
using Fregues.Agent.Llm;
using Fregues.Api;
using Fregues.Api.Painel;
using Fregues.Api.Servicos;
using Fregues.Api.Sessoes;
using Fregues.Domain;
using Fregues.Infrastructure;
using Fregues.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(opcoes =>
{
    opcoes.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AdicionarFregues(builder.Configuration);
builder.Services.AddSingleton<ArmazemSessoes>();
builder.Services.AddSingleton<AutenticacaoPainel>();
builder.Services.AddScoped<ServicoMetricas>();
builder.Services.AddScoped<ServicoPedidos>();
builder.Services.AddScoped<ServicoIndicadores>();

var limitePorMinuto = builder.Configuration.GetValue<int?>("Limites:MensagensPorMinutoPorIp") ?? 20;
builder.Services.AddRateLimiter(opcoes =>
{
    opcoes.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    opcoes.AddPolicy("chat", contexto => RateLimitPartition.GetFixedWindowLimiter(
        contexto.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = limitePorMinuto, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddCors(opcoes => opcoes.AddDefaultPolicy(politica =>
{
    var origens = builder.Configuration.GetSection("Cors:Origens").Get<string[]>() ?? Array.Empty<string>();
    if (origens.Length > 0)
    {
        politica.WithOrigins(origens).AllowAnyHeader().AllowAnyMethod();
    }
}));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var contexto = scope.ServiceProvider.GetRequiredService<FreguesDbContext>();
    await DadosIniciais.PrepararBancoAsync(contexto);
}

await app.Services.GetRequiredService<CatalogoBanco>().RecarregarAsync();

app.UseCors();
app.UseRateLimiter();
app.UseDefaultFiles();
app.UseStaticFiles();

var modoSimulado = app.Services.GetRequiredService<ILlmClient>() is LlmSimulado;
var maximoMensagensPorSessao = app.Configuration.GetValue<int?>("Limites:MensagensPorSessao") ?? 60;
const int TamanhoMaximoMensagem = 500;

var api = app.MapGroup("/api");

api.MapGet("/saude", () => Results.Ok(new { status = "ok", modoSimulado }));

api.MapGet("/loja", (Loja loja) => Results.Ok(new
{
    loja.Nome,
    loja.Bairro,
    loja.Cidade,
    loja.Whatsapp,
    loja.PedidoMinimo,
    bairros = loja.Frete,
    modoSimulado
}));

api.MapPost("/chat", async (RequisicaoChat requisicao, ArmazemSessoes armazem, AgenteFregues agente, Loja loja, ServicoMetricas metricas, ILogger<Program> logger, CancellationToken ct) =>
{
    var mensagem = requisicao.Mensagem?.Trim() ?? string.Empty;
    if (mensagem.Length == 0)
    {
        return Results.BadRequest(new ErroDto("Escreva uma mensagem."));
    }

    if (mensagem.Length > TamanhoMaximoMensagem)
    {
        return Results.BadRequest(new ErroDto($"A mensagem pode ter no máximo {TamanhoMaximoMensagem} caracteres."));
    }

    var sessao = armazem.ObterOuCriar(requisicao.SessaoId);
    var trava = armazem.Trava(sessao.Id);
    if (!await trava.WaitAsync(TimeSpan.FromSeconds(60), ct))
    {
        return Results.Json(new ErroDto("Aguarde a resposta anterior."), statusCode: StatusCodes.Status409Conflict);
    }

    try
    {
        if (sessao.Metricas.Mensagens >= maximoMensagensPorSessao)
        {
            return Results.Json(new ErroDto("Esta conversa atingiu o limite de mensagens. Recarregue a página para começar outra."), statusCode: StatusCodes.Status429TooManyRequests);
        }

        RespostaAgente resposta;
        try
        {
            resposta = await agente.ProcessarAsync(sessao, mensagem, ct);
        }
        catch (LlmIndisponivelException ex)
        {
            logger.LogError(ex, "LLM indisponível");
            if (sessao.Historico.Count > 0 && sessao.Historico[^1].Papel == PapelMensagem.Usuario)
            {
                sessao.Historico.RemoveAt(sessao.Historico.Count - 1);
            }

            return Results.Json(new ErroDto("O assistente está com muita procura agora. Tente de novo em alguns segundos."), statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        await metricas.RegistrarTurnoAsync(sessao, ct);
        return Results.Ok(new RespostaChat(sessao.Id, resposta.Texto, MapearCarrinho(sessao, loja), sessao.Estado.ToString(), modoSimulado));
    }
    finally
    {
        trava.Release();
    }
}).RequireRateLimiting("chat");

api.MapGet("/sessoes/{id:guid}/carrinho", (Guid id, ArmazemSessoes armazem, Loja loja) =>
{
    var sessao = armazem.Obter(id);
    return sessao is null
        ? Results.NotFound(new ErroDto("Conversa não encontrada."))
        : Results.Ok(new { carrinho = MapearCarrinho(sessao, loja), estado = sessao.Estado.ToString() });
});

api.MapPost("/pedidos", async (RequisicaoPedido requisicao, ArmazemSessoes armazem, ServicoPedidos pedidos, CancellationToken ct) =>
{
    var sessao = armazem.Obter(requisicao.SessaoId);
    if (sessao is null)
    {
        return Results.NotFound(new ErroDto("Conversa não encontrada. Recarregue a página."));
    }

    var trava = armazem.Trava(sessao.Id);
    await trava.WaitAsync(ct);
    try
    {
        var resultado = await pedidos.CriarAsync(sessao, requisicao, ct);
        if (resultado.Pedido is not { } pedido)
        {
            return Results.BadRequest(new ErroDto("Não foi possível registrar o pedido.", resultado.Erros));
        }

        return Results.Created($"/api/pedidos/{pedido.Id}", new RespostaPedido(pedido.Id, pedido.Subtotal, pedido.TaxaEntrega, pedido.Total, pedido.Status.ToString()));
    }
    finally
    {
        trava.Release();
    }
});

api.MapGet("/pedidos/{id:int}", async (int id, Guid sessaoId, FreguesDbContext contexto, CancellationToken ct) =>
{
    var pedido = await contexto.Pedidos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && p.SessaoId == sessaoId, ct);
    return pedido is null
        ? Results.NotFound(new ErroDto("Pedido não encontrado."))
        : Results.Ok(new { pedido.Id, status = pedido.Status.ToString(), pedido.Total });
});

api.MapPost("/pedidos/{id:int}/avaliacao", async (int id, RequisicaoAvaliacao requisicao, FreguesDbContext contexto, TimeProvider relogio, CancellationToken ct) =>
{
    var pedidoExiste = await contexto.Pedidos.AnyAsync(p => p.Id == id && p.SessaoId == requisicao.SessaoId, ct);
    if (!pedidoExiste)
    {
        return Results.NotFound(new ErroDto("Pedido não encontrado."));
    }

    var erros = QuestionarioSus.Validar(requisicao.Respostas);
    if (erros.Count > 0)
    {
        return Results.BadRequest(new ErroDto("Avaliação incompleta.", erros));
    }

    if (await contexto.Avaliacoes.AnyAsync(a => a.PedidoId == id, ct))
    {
        return Results.Conflict(new ErroDto("Este pedido já foi avaliado."));
    }

    var sessao = await contexto.Sessoes.AsNoTracking().FirstOrDefaultAsync(s => s.Id == requisicao.SessaoId, ct);
    var comentario = requisicao.Comentario?.Trim();
    var avaliacao = new AvaliacaoUso
    {
        PedidoId = id,
        FaixaEtaria = sessao?.FaixaEtaria,
        Respostas = string.Join(',', requisicao.Respostas!),
        Pontuacao = QuestionarioSus.Pontuar(requisicao.Respostas!),
        PrecisouDeAjuda = requisicao.PrecisouDeAjuda,
        Comentario = string.IsNullOrEmpty(comentario) ? null : comentario[..Math.Min(comentario.Length, 500)],
        CriadoEm = relogio.GetUtcNow()
    };
    contexto.Avaliacoes.Add(avaliacao);
    await contexto.SaveChangesAsync(ct);
    return Results.Created($"/api/pedidos/{id}/avaliacao", new RespostaAvaliacao(avaliacao.Pontuacao));
});

api.MapPost("/painel/login", (RequisicaoLogin requisicao, AutenticacaoPainel autenticacao) =>
{
    var token = autenticacao.Entrar(requisicao.Senha ?? string.Empty);
    return token is null
        ? Results.Json(new ErroDto("Senha incorreta."), statusCode: StatusCodes.Status401Unauthorized)
        : Results.Ok(new { token });
}).RequireRateLimiting("chat");

var painel = api.MapGroup("/painel").AddEndpointFilter<FiltroPainel>();

painel.MapGet("/pedidos", async (ServicoPedidos pedidos, CancellationToken ct) =>
    Results.Ok((await pedidos.ListarAsync(ct)).Select(MapearPedido)));

painel.MapPatch("/pedidos/{id:int}/status", async (int id, RequisicaoStatus requisicao, ServicoPedidos pedidos, CancellationToken ct) =>
{
    var pedido = await pedidos.AlterarStatusAsync(id, requisicao.Status, ct);
    return pedido is null ? Results.NotFound(new ErroDto("Pedido não encontrado.")) : Results.Ok(MapearPedido(pedido));
});

painel.MapGet("/produtos", async (string? busca, FreguesDbContext contexto, CancellationToken ct) =>
{
    var produtos = await contexto.Produtos.AsNoTracking().ToListAsync(ct);
    var filtrados = string.IsNullOrWhiteSpace(busca)
        ? produtos.OrderBy(p => p.Categoria).ThenBy(p => p.Nome)
        : BuscaProdutos.Buscar(produtos, busca, 30).Select(r => r.Produto);
    return Results.Ok(filtrados.Select(p => new ProdutoPainelDto(p.Id, p.Nome, p.Categoria, p.Unidade, p.Preco, p.Estoque, p.Ativo)));
});

painel.MapPatch("/produtos/{id:int}", async (int id, RequisicaoProduto requisicao, FreguesDbContext contexto, CatalogoBanco catalogo, CancellationToken ct) =>
{
    var produto = await contexto.Produtos.FindAsync(new object[] { id }, ct);
    if (produto is null)
    {
        return Results.NotFound(new ErroDto("Produto não encontrado."));
    }

    if (requisicao.Estoque is < 0 or > 10000 || requisicao.Preco is <= 0 or > 10000)
    {
        return Results.BadRequest(new ErroDto("Valor fora do permitido."));
    }

    produto.Estoque = requisicao.Estoque ?? produto.Estoque;
    produto.Preco = requisicao.Preco ?? produto.Preco;
    produto.Ativo = requisicao.Ativo ?? produto.Ativo;
    await contexto.SaveChangesAsync(ct);
    await catalogo.RecarregarAsync(ct);
    return Results.Ok(new ProdutoPainelDto(produto.Id, produto.Nome, produto.Categoria, produto.Unidade, produto.Preco, produto.Estoque, produto.Ativo));
});

painel.MapGet("/indicadores", async (ServicoIndicadores indicadores, CancellationToken ct) =>
    Results.Ok(await indicadores.CalcularAsync(ct)));

app.MapFallbackToFile("index.html");

app.Run();

static CarrinhoDto MapearCarrinho(SessaoChat sessao, Loja loja)
{
    var carrinho = sessao.Carrinho;
    return new CarrinhoDto(
        carrinho.Itens.Select(i => new ItemCarrinhoDto(i.ProdutoId, i.Nome, i.Quantidade, i.Unidade, i.PrecoUnitario, i.Total)).ToList(),
        carrinho.Subtotal,
        carrinho.Bairro,
        carrinho.TaxaEntrega,
        carrinho.TaxaEntrega is null ? null : carrinho.Total,
        loja.PedidoMinimo);
}

static PedidoPainelDto MapearPedido(Pedido p) => new(
    p.Id,
    p.CriadoEm,
    p.Status.ToString(),
    p.NomeCliente,
    p.Telefone,
    p.Endereco,
    p.Bairro,
    p.FormaPagamento.ToString(),
    p.TrocoPara,
    p.Observacao,
    p.Subtotal,
    p.TaxaEntrega,
    p.Total,
    p.Itens.Select(i => new ItemPedidoDto(i.Nome, i.Quantidade, i.Unidade, i.PrecoUnitario, i.Total)).ToList());

public partial class Program;
