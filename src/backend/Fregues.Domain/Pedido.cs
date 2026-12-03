namespace Fregues.Domain;

public enum StatusPedido
{
    Recebido,
    EmSeparacao,
    SaiuParaEntrega,
    Entregue,
    Cancelado
}

public enum FormaPagamento
{
    Dinheiro,
    Cartao,
    Pix
}

public class ItemPedido
{
    public int Id { get; set; }
    public int ProdutoId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Unidade { get; set; } = string.Empty;
    public decimal PrecoUnitario { get; set; }
    public decimal Quantidade { get; set; }
    public decimal Total { get; set; }
}

public class Pedido
{
    public int Id { get; set; }
    public Guid SessaoId { get; set; }
    public DateTimeOffset CriadoEm { get; set; }
    public StatusPedido Status { get; set; } = StatusPedido.Recebido;
    public List<ItemPedido> Itens { get; set; } = new();
    public decimal Subtotal { get; set; }
    public decimal TaxaEntrega { get; set; }
    public decimal Total { get; set; }
    public string NomeCliente { get; set; } = string.Empty;
    public string Telefone { get; set; } = string.Empty;
    public string Endereco { get; set; } = string.Empty;
    public string Bairro { get; set; } = string.Empty;
    public FormaPagamento FormaPagamento { get; set; }
    public decimal? TrocoPara { get; set; }
    public string? Observacao { get; set; }
    public DateTimeOffset? AceitoEm { get; set; }

    public static Pedido Criar(Guid sessaoId, Carrinho carrinho, ResultadoFrete frete, DadosEntrega dados, DateTimeOffset agora)
    {
        var itens = carrinho.Itens.Select(i => new ItemPedido
        {
            ProdutoId = i.ProdutoId,
            Nome = i.Nome,
            Unidade = i.Unidade,
            PrecoUnitario = i.PrecoUnitario,
            Quantidade = i.Quantidade,
            Total = i.Total
        }).ToList();

        var subtotal = itens.Sum(i => i.Total);

        return new Pedido
        {
            SessaoId = sessaoId,
            CriadoEm = agora,
            Itens = itens,
            Subtotal = subtotal,
            TaxaEntrega = frete.Taxa,
            Total = subtotal + frete.Taxa,
            NomeCliente = dados.Nome.Trim(),
            Telefone = dados.Telefone.Trim(),
            Endereco = dados.Endereco.Trim(),
            Bairro = frete.Bairro,
            FormaPagamento = dados.FormaPagamento,
            TrocoPara = dados.FormaPagamento == FormaPagamento.Dinheiro ? dados.TrocoPara : null,
            Observacao = string.IsNullOrWhiteSpace(dados.Observacao) ? null : dados.Observacao.Trim()
        };
    }
}

public record DadosEntrega(
    string Nome,
    string Telefone,
    string Endereco,
    string Bairro,
    FormaPagamento FormaPagamento,
    decimal? TrocoPara,
    string? Observacao)
{
    public IReadOnlyList<string> Validar()
    {
        var erros = new List<string>();
        if (string.IsNullOrWhiteSpace(Nome) || Nome.Trim().Length < 2)
        {
            erros.Add("Informe o nome de quem vai receber.");
        }

        var digitos = new string((Telefone ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digitos.Length is < 10 or > 11)
        {
            erros.Add("Informe um telefone com DDD.");
        }

        if (string.IsNullOrWhiteSpace(Endereco) || Endereco.Trim().Length < 5)
        {
            erros.Add("Informe o endereço com rua e número.");
        }

        if (string.IsNullOrWhiteSpace(Bairro))
        {
            erros.Add("Informe o bairro.");
        }

        if (Nome?.Length > 80 || Endereco?.Length > 200 || Observacao?.Length > 300)
        {
            erros.Add("Algum campo passou do tamanho máximo.");
        }

        return erros;
    }
}
