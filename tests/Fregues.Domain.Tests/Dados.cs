using System.Text.Json;
using Fregues.Domain;

namespace Fregues.Domain.Tests;

public static class Dados
{
    private static readonly JsonSerializerOptions Opcoes = new() { PropertyNameCaseInsensitive = true };

    public static List<Produto> Produtos() =>
        JsonSerializer.Deserialize<List<Produto>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "seed", "catalogo.json")), Opcoes)!;

    public static Loja Loja() =>
        JsonSerializer.Deserialize<Loja>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "seed", "loja.json")), Opcoes)!;

    public static Produto Produto(decimal preco = 10m, decimal estoque = 10m, string unidade = "pacote", int id = 1, string nome = "Produto Teste") =>
        new() { Id = id, Nome = nome, Preco = preco, Estoque = estoque, Unidade = unidade, Categoria = "Teste" };
}
