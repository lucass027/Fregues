namespace Fregues.Domain;

public record ResultadoOperacao(bool Sucesso, string Mensagem)
{
    public static ResultadoOperacao Ok(string mensagem) => new(true, mensagem);

    public static ResultadoOperacao Falha(string mensagem) => new(false, mensagem);
}

public class ItemCarrinho
{
    public int ProdutoId { get; init; }
    public string Nome { get; init; } = string.Empty;
    public string Unidade { get; init; } = string.Empty;
    public decimal PrecoUnitario { get; init; }
    public decimal Quantidade { get; set; }

    public decimal Total => Math.Round(PrecoUnitario * Quantidade, 2, MidpointRounding.AwayFromZero);
}

public class Carrinho
{
    public const decimal MaximoUnidadesPorItem = 30;
    public const decimal MaximoQuilosPorItem = 10;

    private readonly List<ItemCarrinho> _itens = new();

    public IReadOnlyList<ItemCarrinho> Itens => _itens;

    public int Versao { get; private set; }

    public string? Bairro { get; private set; }

    public decimal? TaxaEntrega { get; private set; }

    public decimal Subtotal => _itens.Sum(i => i.Total);

    public decimal Total => Subtotal + (TaxaEntrega ?? 0);

    public bool Vazio => _itens.Count == 0;

    public ResultadoOperacao Adicionar(Produto produto, decimal quantidade)
    {
        if (!produto.Ativo)
        {
            return ResultadoOperacao.Falha("Produto indisponível no catálogo.");
        }

        var validacao = ValidarQuantidade(produto, quantidade);
        if (!validacao.Sucesso)
        {
            return validacao;
        }

        var existente = _itens.FirstOrDefault(i => i.ProdutoId == produto.Id);
        var novaQuantidade = (existente?.Quantidade ?? 0) + quantidade;
        var limite = produto.VendidoPorQuilo ? MaximoQuilosPorItem : MaximoUnidadesPorItem;

        if (novaQuantidade > limite)
        {
            return ResultadoOperacao.Falha($"O limite por pedido é {limite.ToString("0.##", Moeda.FormatoBrasileiro)} {UnidadeLimite(produto)} deste produto.");
        }

        if (!produto.TemEstoque)
        {
            return ResultadoOperacao.Falha($"{produto.Nome} está sem estoque.");
        }

        if (novaQuantidade > produto.Estoque)
        {
            return ResultadoOperacao.Falha($"Só há {produto.Estoque.ToString("0.##", Moeda.FormatoBrasileiro)} {UnidadeLimite(produto)} de {produto.Nome} em estoque.");
        }

        if (existente is null)
        {
            _itens.Add(new ItemCarrinho
            {
                ProdutoId = produto.Id,
                Nome = produto.Nome,
                Unidade = produto.Unidade,
                PrecoUnitario = produto.Preco,
                Quantidade = quantidade
            });
        }
        else
        {
            existente.Quantidade = novaQuantidade;
        }

        Versao++;
        return ResultadoOperacao.Ok($"{FormatarQuantidade(quantidade, produto.Unidade)} de {produto.Nome} adicionado ao carrinho.");
    }

    public ResultadoOperacao DefinirQuantidade(Produto produto, decimal quantidade)
    {
        if (quantidade == 0)
        {
            return Remover(produto.Id);
        }

        var validacao = ValidarQuantidade(produto, quantidade);
        if (!validacao.Sucesso)
        {
            return validacao;
        }

        var limite = produto.VendidoPorQuilo ? MaximoQuilosPorItem : MaximoUnidadesPorItem;
        if (quantidade > limite)
        {
            return ResultadoOperacao.Falha($"O limite por pedido é {limite.ToString("0.##", Moeda.FormatoBrasileiro)} {UnidadeLimite(produto)} deste produto.");
        }

        if (quantidade > produto.Estoque)
        {
            return ResultadoOperacao.Falha($"Só há {produto.Estoque.ToString("0.##", Moeda.FormatoBrasileiro)} {UnidadeLimite(produto)} de {produto.Nome} em estoque.");
        }

        var existente = _itens.FirstOrDefault(i => i.ProdutoId == produto.Id);
        if (existente is null)
        {
            return Adicionar(produto, quantidade);
        }

        existente.Quantidade = quantidade;
        Versao++;
        return ResultadoOperacao.Ok($"Quantidade de {produto.Nome} alterada para {FormatarQuantidade(quantidade, produto.Unidade)}.");
    }

    public ResultadoOperacao Remover(int produtoId)
    {
        var item = _itens.FirstOrDefault(i => i.ProdutoId == produtoId);
        if (item is null)
        {
            return ResultadoOperacao.Falha("Este produto não está no carrinho.");
        }

        _itens.Remove(item);
        Versao++;
        return ResultadoOperacao.Ok($"{item.Nome} removido do carrinho.");
    }

    public void DefinirEntrega(string bairro, decimal taxa)
    {
        Bairro = bairro;
        TaxaEntrega = taxa;
        Versao++;
    }

    public void Limpar()
    {
        _itens.Clear();
        Bairro = null;
        TaxaEntrega = null;
        Versao++;
    }

    public static ResultadoOperacao ValidarQuantidade(Produto produto, decimal quantidade)
    {
        if (quantidade <= 0)
        {
            return ResultadoOperacao.Falha("A quantidade precisa ser maior que zero.");
        }

        if (produto.VendidoPorQuilo)
        {
            if (quantidade % 0.25m != 0)
            {
                return ResultadoOperacao.Falha("Produtos por quilo são vendidos em múltiplos de 250 g (0,25 kg).");
            }
        }
        else if (quantidade != Math.Floor(quantidade))
        {
            return ResultadoOperacao.Falha($"{produto.Nome} é vendido por {produto.Unidade}; use uma quantidade inteira.");
        }

        return ResultadoOperacao.Ok("Quantidade válida.");
    }

    public static string FormatarQuantidade(decimal quantidade, string unidade) =>
        unidade == "kg" ? $"{quantidade.ToString("0.##", Moeda.FormatoBrasileiro)} kg" : $"{quantidade:0}";

    private static string UnidadeLimite(Produto produto) => produto.VendidoPorQuilo ? "kg" : "unidades";
}
