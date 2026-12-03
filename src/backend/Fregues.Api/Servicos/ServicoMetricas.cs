using Fregues.Agent;
using Fregues.Agent.Llm;
using Fregues.Domain;
using Fregues.Infrastructure.Dados;

namespace Fregues.Api.Servicos;

public class ServicoMetricas
{
    private readonly FreguesDbContext _contexto;
    private readonly ILlmClient _llm;

    public ServicoMetricas(FreguesDbContext contexto, ILlmClient llm)
    {
        _contexto = contexto;
        _llm = llm;
    }

    public async Task RegistrarTurnoAsync(SessaoChat sessao, CancellationToken cancellationToken)
    {
        var registro = await ObterOuCriarAsync(sessao, cancellationToken);
        Copiar(sessao, registro);
        await _contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task RegistrarConclusaoAsync(SessaoChat sessao, Pedido pedido, string? faixaEtaria, CancellationToken cancellationToken)
    {
        var registro = await ObterOuCriarAsync(sessao, cancellationToken);
        Copiar(sessao, registro);
        registro.PedidoId = pedido.Id;
        registro.ConcluidoEm = pedido.CriadoEm;
        registro.FaixaEtaria = faixaEtaria;
        await _contexto.SaveChangesAsync(cancellationToken);
    }

    private async Task<RegistroSessao> ObterOuCriarAsync(SessaoChat sessao, CancellationToken cancellationToken)
    {
        var registro = await _contexto.Sessoes.FindAsync(new object[] { sessao.Id }, cancellationToken);
        if (registro is null)
        {
            registro = new RegistroSessao { Id = sessao.Id, InicioEm = sessao.Metricas.InicioEm, ModeloLlm = _llm.Modelo };
            _contexto.Sessoes.Add(registro);
        }

        return registro;
    }

    private static void Copiar(SessaoChat sessao, RegistroSessao registro)
    {
        var metricas = sessao.Metricas;
        registro.UltimaAtividadeEm = metricas.UltimaAtividadeEm;
        registro.Mensagens = metricas.Mensagens;
        registro.ChamadasLlm = metricas.ChamadasLlm;
        registro.TokensEntrada = metricas.TokensEntrada;
        registro.TokensSaida = metricas.TokensSaida;
        registro.TokensEmCache = metricas.TokensEmCache;
        registro.LatenciasMs = string.Join(',', metricas.LatenciasMs);
        registro.AlucinacoesCorrigidas = metricas.AlucinacoesCorrigidas;
        registro.AlucinacoesNaoCorrigidas = metricas.AlucinacoesNaoCorrigidas;
    }
}
