namespace Fregues.Infrastructure.Dados;

public class RegistroSessao
{
    public Guid Id { get; set; }
    public DateTimeOffset InicioEm { get; set; }
    public DateTimeOffset UltimaAtividadeEm { get; set; }
    public int Mensagens { get; set; }
    public int ChamadasLlm { get; set; }
    public int TokensEntrada { get; set; }
    public int TokensSaida { get; set; }
    public int TokensEmCache { get; set; }
    public string LatenciasMs { get; set; } = string.Empty;
    public int AlucinacoesCorrigidas { get; set; }
    public int AlucinacoesNaoCorrigidas { get; set; }
    public int? PedidoId { get; set; }
    public DateTimeOffset? ConcluidoEm { get; set; }
    public string? FaixaEtaria { get; set; }
    public string ModeloLlm { get; set; } = string.Empty;
}
