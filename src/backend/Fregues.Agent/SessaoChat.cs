using Fregues.Agent.Llm;
using Fregues.Domain;

namespace Fregues.Agent;

public enum EstadoSessao
{
    MontandoPedido,
    AguardandoDadosEntrega,
    Finalizada
}

public class MetricasSessao
{
    public DateTimeOffset InicioEm { get; set; }
    public DateTimeOffset UltimaAtividadeEm { get; set; }
    public int Mensagens { get; set; }
    public int ChamadasLlm { get; set; }
    public int TokensEntrada { get; set; }
    public int TokensSaida { get; set; }
    public int TokensEmCache { get; set; }
    public List<long> LatenciasMs { get; } = new();
    public int AlucinacoesCorrigidas { get; set; }
    public int AlucinacoesNaoCorrigidas { get; set; }
    public int MensagensBloqueadas { get; set; }
}

public class SessaoChat
{
    public SessaoChat(Guid id, DateTimeOffset agora)
    {
        Id = id;
        Metricas.InicioEm = agora;
        Metricas.UltimaAtividadeEm = agora;
    }

    public Guid Id { get; }

    public Carrinho Carrinho { get; } = new();

    public List<LlmMensagem> Historico { get; } = new();

    public List<string> SaidasDeFerramentas { get; } = new();

    public EstadoSessao Estado { get; set; } = EstadoSessao.MontandoPedido;

    public int Turno { get; set; }

    public int? TurnoUltimoResumo { get; set; }

    public int? VersaoCarrinhoNoResumo { get; set; }

    public string UltimaMensagemUsuario { get; set; } = string.Empty;

    public int? PedidoId { get; set; }

    public MetricasSessao Metricas { get; } = new();

    public object Trava { get; } = new();

    public bool ResumoValidoParaConfirmacao =>
        TurnoUltimoResumo is not null
        && TurnoUltimoResumo < Turno
        && VersaoCarrinhoNoResumo == Carrinho.Versao;
}
