using System.Collections.Concurrent;
using Fregues.Agent;

namespace Fregues.Api.Sessoes;

public class ArmazemSessoes
{
    private static readonly TimeSpan Expiracao = TimeSpan.FromHours(3);

    private readonly ConcurrentDictionary<Guid, SessaoChat> _sessoes = new();
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _travas = new();
    private readonly TimeProvider _relogio;

    public ArmazemSessoes(TimeProvider relogio)
    {
        _relogio = relogio;
    }

    public SessaoChat ObterOuCriar(Guid? id)
    {
        LimparExpiradas();
        if (id is { } existente && _sessoes.TryGetValue(existente, out var sessao))
        {
            return sessao;
        }

        var nova = new SessaoChat(Guid.NewGuid(), _relogio.GetUtcNow());
        _sessoes[nova.Id] = nova;
        return nova;
    }

    public SessaoChat? Obter(Guid id) => _sessoes.TryGetValue(id, out var sessao) ? sessao : null;

    public SemaphoreSlim Trava(Guid id) => _travas.GetOrAdd(id, _ => new SemaphoreSlim(1, 1));

    private void LimparExpiradas()
    {
        var limite = _relogio.GetUtcNow() - Expiracao;
        foreach (var (id, sessao) in _sessoes)
        {
            if (sessao.Metricas.UltimaAtividadeEm < limite && _sessoes.TryRemove(id, out _))
            {
                _travas.TryRemove(id, out _);
            }
        }
    }
}
