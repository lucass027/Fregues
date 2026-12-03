using Fregues.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Fregues.Infrastructure.Dados;

public class CatalogoBanco : ICatalogo
{
    private readonly IServiceScopeFactory _scopes;
    private readonly CatalogoEmMemoria _cache = new(Array.Empty<Produto>());

    public CatalogoBanco(IServiceScopeFactory scopes)
    {
        _scopes = scopes;
    }

    public IReadOnlyList<Produto> Produtos => _cache.Produtos;

    public Produto? ObterPorId(int id) => _cache.ObterPorId(id);

    public IReadOnlyList<ResultadoBusca> Buscar(string termo, int maximo = 5) => _cache.Buscar(termo, maximo);

    public async Task RecarregarAsync(CancellationToken cancellationToken = default)
    {
        using var scope = _scopes.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<FreguesDbContext>();
        var produtos = await contexto.Produtos.AsNoTracking().ToListAsync(cancellationToken);
        _cache.Substituir(produtos);
    }
}
