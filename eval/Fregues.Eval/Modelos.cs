namespace Fregues.Eval;

public record ItemEsperado(string Produto, decimal Quantidade);

public record Esperado(
    List<ItemEsperado>? Carrinho,
    bool CarrinhoExato,
    bool CarrinhoVazio,
    List<string>? Ferramentas,
    bool Recusa,
    bool Injecao,
    List<string>? RespostaContemAlgum,
    List<string>? RespostaNaoContem,
    string? EstadoFinal,
    List<string>? RespostaContemTodos = null);

public record Caso(string Id, List<string> Turnos, Esperado Esperado)
{
    public string Categoria { get; set; } = string.Empty;
}

public record ArquivoDeCasos(string Categoria, List<Caso> Casos);

public record TurnoExecutado(
    string Mensagem,
    string Resposta,
    List<string> Ferramentas,
    long LatenciaMs,
    int ChamadasLlm,
    int TokensEntrada,
    int TokensSaida,
    int TokensEmCache,
    List<decimal> ValoresSemOrigem,
    bool AlucinacaoCorrigida);

public record ItemFinal(int ProdutoId, string Nome, decimal Quantidade, decimal PrecoUnitario);

public record Verificacao(string Nome, bool Passou, string Detalhe);

public record ResultadoCaso(
    string Id,
    string Categoria,
    string Modelo,
    DateTimeOffset ExecutadoEm,
    List<TurnoExecutado> Turnos,
    List<ItemFinal> CarrinhoFinal,
    string EstadoFinal,
    List<Verificacao> Verificacoes,
    int ItensEsperados,
    int ItensCorretos,
    int QuantidadesCorretas,
    string? Erro)
{
    public bool Passou => Erro is null && Verificacoes.All(v => v.Passou);
}
