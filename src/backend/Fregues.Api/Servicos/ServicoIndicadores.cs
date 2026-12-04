using Fregues.Domain;
using Fregues.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Fregues.Api.Servicos;

public record IndicadorFaixa(string FaixaEtaria, int Pedidos, double? MinutosMedios);

public record Indicadores(
    int Sessoes,
    int Pedidos,
    double? TaxaConclusao,
    double? MinutosMediosAtePedido,
    double? MinutosMedianaAtePedido,
    IReadOnlyList<IndicadorFaixa> PorFaixaEtaria,
    double? MinutosMediosAteAceite,
    double? LatenciaMediaMs,
    double? LatenciaP95Ms,
    double? ChamadasLlmPorPedido,
    double? TokensPorPedido,
    decimal? CustoApiPorPedidoReais,
    decimal? TicketMedio,
    decimal? ComissaoEvitada12,
    decimal? ComissaoEvitada23,
    int AlucinacoesCorrigidas,
    int AlucinacoesNaoCorrigidas,
    string Modelo,
    int Avaliacoes,
    double? SusMedio,
    double? SusMedio60Mais,
    double? PercentualSemAjuda);

public class ServicoIndicadores
{
    private const decimal DolarPorMilhaoEntrada = 0.15m;
    private const decimal DolarPorMilhaoSaida = 0.60m;

    private readonly FreguesDbContext _contexto;
    private readonly decimal _cambio;

    public ServicoIndicadores(FreguesDbContext contexto, IConfiguration configuracao)
    {
        _contexto = contexto;
        _cambio = configuracao.GetValue<decimal?>("Indicadores:Cambio") ?? 5.40m;
    }

    public async Task<Indicadores> CalcularAsync(CancellationToken cancellationToken)
    {
        var sessoes = (await _contexto.Sessoes.AsNoTracking().ToListAsync(cancellationToken))
            .Where(s => s.Mensagens > 0)
            .ToList();
        var pedidos = (await _contexto.Pedidos.AsNoTracking().ToListAsync(cancellationToken))
            .Where(p => p.Status != StatusPedido.Cancelado)
            .ToList();

        var concluidas = sessoes.Where(s => s.PedidoId is not null && s.ConcluidoEm is not null).ToList();
        var minutos = concluidas.Select(s => (s.ConcluidoEm!.Value - s.InicioEm).TotalMinutes).OrderBy(m => m).ToList();
        var latencias = sessoes
            .SelectMany(s => s.LatenciasMs.Split(',', StringSplitOptions.RemoveEmptyEntries))
            .Select(double.Parse)
            .OrderBy(l => l)
            .ToList();

        var porFaixa = concluidas
            .GroupBy(s => s.FaixaEtaria ?? "nao-informada")
            .Select(g => new IndicadorFaixa(g.Key, g.Count(), Arredondar(g.Average(s => (s.ConcluidoEm!.Value - s.InicioEm).TotalMinutes))))
            .OrderBy(f => f.FaixaEtaria)
            .ToList();

        var avaliacoes = await _contexto.Avaliacoes.AsNoTracking().ToListAsync(cancellationToken);
        var avaliacoes60 = avaliacoes.Where(a => a.FaixaEtaria == "60-mais").ToList();

        var aceites = pedidos.Where(p => p.AceitoEm is not null).Select(p => (p.AceitoEm!.Value - p.CriadoEm).TotalMinutes).ToList();

        decimal? custoPorPedido = null;
        if (concluidas.Count > 0)
        {
            var entrada = (decimal)concluidas.Average(s => s.TokensEntrada);
            var saida = (decimal)concluidas.Average(s => s.TokensSaida);
            custoPorPedido = Math.Round((entrada * DolarPorMilhaoEntrada + saida * DolarPorMilhaoSaida) / 1_000_000m * _cambio, 4);
        }

        decimal? ticket = pedidos.Count > 0 ? Math.Round(pedidos.Average(p => p.Total), 2) : null;

        return new Indicadores(
            sessoes.Count,
            pedidos.Count,
            sessoes.Count > 0 ? Math.Round(100.0 * concluidas.Count / sessoes.Count, 1) : null,
            minutos.Count > 0 ? Arredondar(minutos.Average()) : null,
            minutos.Count > 0 ? Arredondar(Percentil(minutos, 0.5)) : null,
            porFaixa,
            aceites.Count > 0 ? Arredondar(aceites.Average()) : null,
            latencias.Count > 0 ? Math.Round(latencias.Average(), 0) : null,
            latencias.Count > 0 ? Math.Round(Percentil(latencias, 0.95), 0) : null,
            concluidas.Count > 0 ? Arredondar(concluidas.Average(s => s.ChamadasLlm)) : null,
            concluidas.Count > 0 ? Math.Round(concluidas.Average(s => s.TokensEntrada + s.TokensSaida), 0) : null,
            custoPorPedido,
            ticket,
            ticket is null ? null : Math.Round(ticket.Value * 0.12m - (custoPorPedido ?? 0), 2),
            ticket is null ? null : Math.Round(ticket.Value * 0.23m - (custoPorPedido ?? 0), 2),
            sessoes.Sum(s => s.AlucinacoesCorrigidas),
            sessoes.Sum(s => s.AlucinacoesNaoCorrigidas),
            sessoes.LastOrDefault()?.ModeloLlm ?? string.Empty,
            avaliacoes.Count,
            avaliacoes.Count > 0 ? Arredondar((double)avaliacoes.Average(a => a.Pontuacao)) : null,
            avaliacoes60.Count > 0 ? Arredondar((double)avaliacoes60.Average(a => a.Pontuacao)) : null,
            avaliacoes.Count > 0 ? Math.Round(100.0 * avaliacoes.Count(a => !a.PrecisouDeAjuda) / avaliacoes.Count, 1) : null);
    }

    private static double Percentil(IReadOnlyList<double> ordenados, double percentil)
    {
        var posicao = (ordenados.Count - 1) * percentil;
        var inferior = (int)Math.Floor(posicao);
        var superior = (int)Math.Ceiling(posicao);
        return ordenados[inferior] + (ordenados[superior] - ordenados[inferior]) * (posicao - inferior);
    }

    private static double Arredondar(double valor) => Math.Round(valor, 1);
}
