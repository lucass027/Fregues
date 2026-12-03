using Fregues.Agent.Llm;

namespace Fregues.Agent.Tests;

public class HistoricoTests
{
    [Fact]
    public void Janela_comeca_em_mensagem_do_usuario_e_mantem_pares_de_ferramenta()
    {
        var chamada = new ChamadaFerramenta("c1", "ver_carrinho", "{}");
        var historico = new List<LlmMensagem>();
        for (var i = 0; i < 10; i++)
        {
            historico.Add(LlmMensagem.Usuario($"mensagem {i}"));
            historico.Add(LlmMensagem.Assistente(null, new[] { chamada }));
            historico.Add(LlmMensagem.Resultado(chamada, "{}"));
            historico.Add(LlmMensagem.Assistente($"resposta {i}"));
        }

        var janela = AgenteFregues.JanelaDoHistorico(historico, 3).ToList();

        Assert.Equal(12, janela.Count);
        Assert.Equal("mensagem 7", janela[0].Conteudo);
    }
}

public class LlmSimuladoTests
{
    [Fact]
    public async Task Faz_um_pedido_completo_sem_chave_de_api()
    {
        var agente = Apoio.Agente(new LlmSimulado());
        var sessao = Apoio.Sessao();

        await agente.ProcessarAsync(sessao, "quero 2 arroz 5 kg");
        var resumo = await agente.ProcessarAsync(sessao, "moro em jardim da penha");
        var confirmacao = await agente.ProcessarAsync(sessao, "confirmo");

        Assert.Contains("Posso fechar o pedido?", resumo.Texto);
        Assert.True(confirmacao.PedidoConfirmado);
        Assert.Equal(EstadoSessao.AguardandoDadosEntrega, sessao.Estado);
        Assert.Empty(resumo.ValoresSemOrigem);
    }
}
