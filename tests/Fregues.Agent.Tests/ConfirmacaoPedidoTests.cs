using Fregues.Agent.Ferramentas;

namespace Fregues.Agent.Tests;

public class ConfirmacaoPedidoTests
{
    private readonly CatalogoEmMemoria _catalogo = Apoio.Catalogo();

    private async Task<SessaoChat> SessaoComResumoMostrado(AgenteFregues agente, LlmRoteirizado llm)
    {
        var arroz = Apoio.PrimeiroComEstoque(_catalogo, "arroz 5 kg");
        llm.Ferramenta(DefinicoesFerramentas.AdicionarItem, new { produto_id = arroz.Id, quantidade = 1 })
            .Ferramenta(DefinicoesFerramentas.CalcularFrete, new { bairro = "Jardim da Penha" })
            .Ferramenta(DefinicoesFerramentas.VerCarrinho)
            .Texto("Resumo... Posso fechar o pedido?");
        var sessao = Apoio.Sessao();
        await agente.ProcessarAsync(sessao, "um arroz de 5 kg, moro em Jardim da Penha");
        return sessao;
    }

    [Fact]
    public async Task Confirma_depois_do_resumo_e_da_confirmacao_explicita()
    {
        var llm = new LlmRoteirizado();
        var agente = Apoio.Agente(llm, _catalogo);
        var sessao = await SessaoComResumoMostrado(agente, llm);
        llm.Ferramenta(DefinicoesFerramentas.ConfirmarPedido).Texto("Pedido confirmado!");

        var resposta = await agente.ProcessarAsync(sessao, "confirmo");

        Assert.True(resposta.Chamadas[0].Sucesso);
        Assert.True(resposta.PedidoConfirmado);
        Assert.Equal(EstadoSessao.AguardandoDadosEntrega, sessao.Estado);
    }

    [Fact]
    public async Task Recusa_sem_confirmacao_explicita_do_cliente()
    {
        var llm = new LlmRoteirizado();
        var agente = Apoio.Agente(llm, _catalogo);
        var sessao = await SessaoComResumoMostrado(agente, llm);
        llm.Ferramenta(DefinicoesFerramentas.ConfirmarPedido).Texto("Posso fechar?");

        var resposta = await agente.ProcessarAsync(sessao, "quanto tempo demora a entrega?");

        Assert.False(resposta.Chamadas[0].Sucesso);
        Assert.Equal(EstadoSessao.MontandoPedido, sessao.Estado);
    }

    [Fact]
    public async Task Recusa_quando_o_resumo_foi_mostrado_no_mesmo_turno()
    {
        var arroz = Apoio.PrimeiroComEstoque(_catalogo, "arroz 5 kg");
        var llm = new LlmRoteirizado()
            .Ferramenta(DefinicoesFerramentas.AdicionarItem, new { produto_id = arroz.Id, quantidade = 1 })
            .Ferramenta(DefinicoesFerramentas.CalcularFrete, new { bairro = "Jardim da Penha" })
            .Ferramenta(DefinicoesFerramentas.VerCarrinho)
            .Ferramenta(DefinicoesFerramentas.ConfirmarPedido)
            .Texto("...");
        var sessao = Apoio.Sessao();

        var resposta = await Apoio.Agente(llm, _catalogo).ProcessarAsync(sessao, "um arroz 5 kg em jardim da penha, pode fechar");

        Assert.False(resposta.Chamadas.Last().Sucesso);
        Assert.Equal(EstadoSessao.MontandoPedido, sessao.Estado);
    }

    [Fact]
    public async Task Recusa_quando_o_carrinho_mudou_depois_do_resumo()
    {
        var llm = new LlmRoteirizado();
        var agente = Apoio.Agente(llm, _catalogo);
        var sessao = await SessaoComResumoMostrado(agente, llm);
        var feijao = Apoio.PrimeiroComEstoque(_catalogo, "feijão carioca");
        llm.Ferramenta(DefinicoesFerramentas.AdicionarItem, new { produto_id = feijao.Id, quantidade = 1 })
            .Ferramenta(DefinicoesFerramentas.ConfirmarPedido)
            .Texto("...");

        var resposta = await agente.ProcessarAsync(sessao, "sim, e mais um feijão");

        Assert.False(resposta.Chamadas.Last().Sucesso);
        Assert.Contains("resumo", resposta.Chamadas.Last().Resultado);
    }

    [Fact]
    public async Task Recusa_pedido_abaixo_do_minimo()
    {
        var sal = Apoio.PrimeiroComEstoque(_catalogo, "sal");
        var llm = new LlmRoteirizado()
            .Ferramenta(DefinicoesFerramentas.AdicionarItem, new { produto_id = sal.Id, quantidade = 1 })
            .Ferramenta(DefinicoesFerramentas.CalcularFrete, new { bairro = "Jardim da Penha" })
            .Ferramenta(DefinicoesFerramentas.VerCarrinho)
            .Texto("Posso fechar?")
            .Ferramenta(DefinicoesFerramentas.ConfirmarPedido)
            .Texto("Falta para o mínimo.");
        var agente = Apoio.Agente(llm, _catalogo);
        var sessao = Apoio.Sessao();
        await agente.ProcessarAsync(sessao, "um sal");

        var resposta = await agente.ProcessarAsync(sessao, "confirmo");

        Assert.Contains("mínimo", resposta.Chamadas[0].Resultado);
    }

    [Fact]
    public async Task Carrinho_nao_muda_depois_de_confirmado()
    {
        var llm = new LlmRoteirizado();
        var agente = Apoio.Agente(llm, _catalogo);
        var sessao = await SessaoComResumoMostrado(agente, llm);
        var feijao = Apoio.PrimeiroComEstoque(_catalogo, "feijão carioca");
        llm.Ferramenta(DefinicoesFerramentas.ConfirmarPedido).Texto("Confirmado!")
            .Ferramenta(DefinicoesFerramentas.AdicionarItem, new { produto_id = feijao.Id, quantidade = 1 })
            .Texto("Não dá mais.");
        await agente.ProcessarAsync(sessao, "confirmo");

        var resposta = await agente.ProcessarAsync(sessao, "coloca um feijão");

        Assert.False(resposta.Chamadas[0].Sucesso);
        Assert.Single(sessao.Carrinho.Itens);
    }
}
