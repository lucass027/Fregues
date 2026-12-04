namespace Fregues.Infrastructure.Dados;

public class AvaliacaoUso
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public string? FaixaEtaria { get; set; }
    public string Respostas { get; set; } = string.Empty;
    public decimal Pontuacao { get; set; }
    public bool PrecisouDeAjuda { get; set; }
    public string? Comentario { get; set; }
    public DateTimeOffset CriadoEm { get; set; }
}
