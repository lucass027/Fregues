namespace Fregues.Domain;

public class Produto
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Marca { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public string Unidade { get; set; } = "unidade";
    public decimal Preco { get; set; }
    public decimal Estoque { get; set; }
    public List<string> Apelidos { get; set; } = new();
    public bool Ativo { get; set; } = true;

    public bool VendidoPorQuilo => Unidade == "kg";

    public bool TemEstoque => Estoque > 0;
}
