namespace Fregues.Agent.Llm;

public enum PapelMensagem
{
    Sistema,
    Usuario,
    Assistente,
    Ferramenta
}

public record ChamadaFerramenta(string Id, string Nome, string ArgumentosJson);

public record LlmMensagem(
    PapelMensagem Papel,
    string? Conteudo,
    IReadOnlyList<ChamadaFerramenta>? Chamadas = null,
    string? IdChamada = null,
    string? NomeFerramenta = null)
{
    public static LlmMensagem Sistema(string conteudo) => new(PapelMensagem.Sistema, conteudo);

    public static LlmMensagem Usuario(string conteudo) => new(PapelMensagem.Usuario, conteudo);

    public static LlmMensagem Assistente(string? conteudo, IReadOnlyList<ChamadaFerramenta>? chamadas = null) =>
        new(PapelMensagem.Assistente, conteudo, chamadas);

    public static LlmMensagem Resultado(ChamadaFerramenta chamada, string conteudo) =>
        new(PapelMensagem.Ferramenta, conteudo, null, chamada.Id, chamada.Nome);
}

public record DefinicaoFerramenta(string Nome, string Descricao, string ParametrosJsonSchema);

public record LlmResposta(
    string? Texto,
    IReadOnlyList<ChamadaFerramenta> Chamadas,
    int TokensEntrada,
    int TokensSaida,
    int TokensEmCache = 0);

public interface ILlmClient
{
    string Modelo { get; }

    Task<LlmResposta> CompletarAsync(
        IReadOnlyList<LlmMensagem> mensagens,
        IReadOnlyList<DefinicaoFerramenta> ferramentas,
        CancellationToken cancellationToken = default);
}

public class LlmIndisponivelException : Exception
{
    public LlmIndisponivelException(string mensagem, Exception? interna = null) : base(mensagem, interna)
    {
    }
}
