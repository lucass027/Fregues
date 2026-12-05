using Fregues.Agent.Ferramentas;
using Fregues.Agent.Llm;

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

    [Fact]
    public async Task Cobra_a_ferramenta_quando_o_modelo_diz_que_confirmou_sem_confirmar()
    {
        var llm = new LlmRoteirizado();
        var agente = Apoio.Agente(llm, _catalogo);
        var sessao = await SessaoComResumoMostrado(agente, llm);
        llm.Texto("Pedido confirmado! Em breve a tela será exibida para você inserir seu nome.")
            .Ferramenta(DefinicoesFerramentas.ConfirmarPedido)
            .Texto("Pedido confirmado! Preencha seus dados na tela.");

        var resposta = await agente.ProcessarAsync(sessao, "sim");

        Assert.Equal(EstadoSessao.AguardandoDadosEntrega, sessao.Estado);
        Assert.True(resposta.PedidoConfirmado);
        Assert.Contains(llm.Recebidas[^2], m => m.Papel == PapelMensagem.Sistema && m.Conteudo!.Contains("mas ele não foi"));
    }

    [Fact]
    public async Task Mostra_o_resumo_quando_o_modelo_insiste_que_confirmou()
    {
        var llm = new LlmRoteirizado();
        var agente = Apoio.Agente(llm, _catalogo);
        var sessao = await SessaoComResumoMostrado(agente, llm);
        llm.Texto("Pedido confirmado!").Texto("Seu pedido foi confirmado.");

        var resposta = await agente.ProcessarAsync(sessao, "quanto tempo demora a entrega?");

        Assert.Equal(EstadoSessao.MontandoPedido, sessao.Estado);
        Assert.DoesNotContain("confirmado", resposta.Texto);
        Assert.EndsWith("Posso fechar o pedido? Responda \"sim\" para confirmar.", resposta.Texto);
        Assert.Contains($"Total: {Moeda.Formatar(sessao.Carrinho.Total)}", resposta.Texto);
        Assert.Empty(resposta.ValoresSemOrigem);

        llm.Ferramenta(DefinicoesFerramentas.ConfirmarPedido).Texto("Pronto!");
        await agente.ProcessarAsync(sessao, "sim");

        Assert.Equal(EstadoSessao.AguardandoDadosEntrega, sessao.Estado);
    }

    [Fact]
    public async Task Aceita_confirmacao_quando_o_resumo_com_o_total_foi_escrito_sem_ver_carrinho()
    {
        var arroz = Apoio.PrimeiroComEstoque(_catalogo, "arroz 5 kg");
        var llm = new LlmRoteirizado()
            .Ferramenta(DefinicoesFerramentas.CalcularFrete, new { bairro = "Jardim da Penha" })
            .Ferramenta(DefinicoesFerramentas.AdicionarItem, new { produto_id = arroz.Id, quantidade = 1 })
            .Texto("Coloquei o arroz no carrinho.");
        var agente = Apoio.Agente(llm, _catalogo);
        var sessao = Apoio.Sessao();
        await agente.ProcessarAsync(sessao, "um arroz de 5 kg, moro em Jardim da Penha");
        Assert.False(sessao.ResumoValidoParaConfirmacao);

        llm.Texto($"Total: {Moeda.Formatar(sessao.Carrinho.Total)}. Posso fechar o pedido?");
        await agente.ProcessarAsync(sessao, "quanto fica tudo?");
        llm.Ferramenta(DefinicoesFerramentas.ConfirmarPedido).Texto("Pronto!");
        await agente.ProcessarAsync(sessao, "pode fechar");

        Assert.Equal(EstadoSessao.AguardandoDadosEntrega, sessao.Estado);
    }

    [Theory]
    [InlineData("Pedido confirmado! Em breve a tela será exibida.", true)]
    [InlineData("Seu pedido foi confirmado.", true)]
    [InlineData("Posso fechar o pedido?", false)]
    [InlineData("Seu pedido ainda não foi confirmado.", false)]
    public void Detecta_anuncio_de_confirmacao(string texto, bool anuncia)
    {
        Assert.Equal(anuncia, AgenteFregues.AnunciaConfirmacao(texto));
    }
}
