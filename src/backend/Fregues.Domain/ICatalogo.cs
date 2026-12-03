namespace Fregues.Domain;

public interface ICatalogo
{
    Produto? ObterPorId(int id);

    IReadOnlyList<ResultadoBusca> Buscar(string termo, int maximo = 5);
}

public class CatalogoEmMemoria : ICatalogo
{
    private volatile IReadOnlyList<Produto> _produtos;

    public CatalogoEmMemoria(IEnumerable<Produto> produtos)
    {
        _produtos = produtos.ToList();
    }

    public IReadOnlyList<Produto> Produtos => _produtos;

    public void Substituir(IEnumerable<Produto> produtos)
    {
        _produtos = produtos.ToList();
    }

    public Produto? ObterPorId(int id) => _produtos.FirstOrDefault(p => p.Id == id && p.Ativo);

    public IReadOnlyList<ResultadoBusca> Buscar(string termo, int maximo = 5) =>
        BuscaProdutos.Buscar(_produtos, termo, maximo);
}
