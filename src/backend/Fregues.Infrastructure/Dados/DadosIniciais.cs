using System.Text.Json;
using System.Text.RegularExpressions;
using Fregues.Domain;
using Microsoft.EntityFrameworkCore;

namespace Fregues.Infrastructure.Dados;

public static class DadosIniciais
{
    private static readonly JsonSerializerOptions Opcoes = new() { PropertyNameCaseInsensitive = true };

    public static string PastaSeed => Path.Combine(AppContext.BaseDirectory, "seed");

    public static IReadOnlyList<Produto> LerCatalogo(string? caminho = null)
    {
        var arquivo = caminho ?? Path.Combine(PastaSeed, "catalogo.json");
        return JsonSerializer.Deserialize<List<Produto>>(File.ReadAllText(arquivo), Opcoes)
               ?? throw new InvalidOperationException("Catálogo vazio.");
    }

    public static Loja LerLoja(string? caminho = null)
    {
        var arquivo = caminho ?? Path.Combine(PastaSeed, "loja.json");
        return JsonSerializer.Deserialize<Loja>(File.ReadAllText(arquivo), Opcoes)
               ?? throw new InvalidOperationException("Configuração da loja vazia.");
    }

    public static async Task PrepararBancoAsync(FreguesDbContext contexto, CancellationToken cancellationToken = default)
    {
        await contexto.Database.EnsureCreatedAsync(cancellationToken);
        await CriarTabelaSeFaltarAsync(contexto, "avaliacoes", cancellationToken);
        if (await contexto.Produtos.AnyAsync(cancellationToken))
        {
            return;
        }

        contexto.Produtos.AddRange(LerCatalogo());
        await contexto.SaveChangesAsync(cancellationToken);
    }

    private static async Task CriarTabelaSeFaltarAsync(FreguesDbContext contexto, string tabela, CancellationToken cancellationToken)
    {
        var nome = $"\"?{tabela}\"?";
        var comandos = contexto.Database.GenerateCreateScript()
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(c => Regex.IsMatch(c, $@"^CREATE TABLE {nome} \(") || Regex.IsMatch(c, $@"^CREATE (UNIQUE )?INDEX .+ ON {nome} \("))
            .Select(c => Regex.Replace(c, @"^CREATE (UNIQUE )?(TABLE|INDEX) ", "CREATE $1$2 IF NOT EXISTS "));

        foreach (var comando in comandos)
        {
            await contexto.Database.ExecuteSqlRawAsync(comando, cancellationToken);
        }
    }
}
