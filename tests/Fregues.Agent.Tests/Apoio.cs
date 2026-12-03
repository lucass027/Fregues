using System.Text.Json;
using Fregues.Agent.Ferramentas;
using Fregues.Agent.Llm;
using Fregues.Domain;

namespace Fregues.Agent.Tests;

public class LlmRoteirizado : ILlmClient
{
    private readonly Queue<LlmResposta> _respostas = new();
    private int _contador;

    public List<IReadOnlyList<LlmMensagem>> Recebidas { get; } = new();

    public string Modelo => "roteirizado";

    public LlmRoteirizado Ferramenta(string nome, object? argumentos = null)
    {
        _contador++;
        _respostas.Enqueue(new LlmResposta(null, new[] { new ChamadaFerramenta($"c{_contador}", nome, JsonSerializer.Serialize(argumentos ?? new { })) }, 100, 20, 60));
        return this;
    }

    public LlmRoteirizado Texto(string texto)
    {
        _respostas.Enqueue(new LlmResposta(texto, Array.Empty<ChamadaFerramenta>(), 100, 30, 60));
        return this;
    }

    public Task<LlmResposta> CompletarAsync(IReadOnlyList<LlmMensagem> mensagens, IReadOnlyList<DefinicaoFerramenta> ferramentas, CancellationToken cancellationToken = default)
    {
        Recebidas.Add(mensagens.ToList());
        if (_respostas.Count == 0)
        {
            throw new InvalidOperationException("O roteiro do LLM acabou.");
        }

        return Task.FromResult(_respostas.Dequeue());
    }
}

public static class Apoio
{
    private static readonly JsonSerializerOptions Opcoes = new() { PropertyNameCaseInsensitive = true };

    public static Loja Loja() =>
        JsonSerializer.Deserialize<Loja>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "seed", "loja.json")), Opcoes)!;

    public static CatalogoEmMemoria Catalogo() =>
        new(JsonSerializer.Deserialize<List<Produto>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "seed", "catalogo.json")), Opcoes)!);

    public static AgenteFregues Agente(ILlmClient llm, CatalogoEmMemoria? catalogo = null)
    {
        var loja = Loja();
        return new AgenteFregues(llm, new ExecutorFerramentas(catalogo ?? Catalogo(), loja), loja);
    }

    public static SessaoChat Sessao() => new(Guid.NewGuid(), DateTimeOffset.UtcNow);

    public static Produto PrimeiroComEstoque(CatalogoEmMemoria catalogo, string termo) =>
        catalogo.Buscar(termo).First(r => r.Produto.TemEstoque).Produto;
}
