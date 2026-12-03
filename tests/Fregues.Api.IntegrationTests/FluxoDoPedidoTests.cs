using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Fregues.Api.IntegrationTests;

public class FluxoDoPedidoTests : IClassFixture<FabricaFregues>
{
    private readonly FabricaFregues _fabrica;

    public FluxoDoPedidoTests(FabricaFregues fabrica)
    {
        _fabrica = fabrica;
    }

    private static async Task<JsonElement> EnviarAsync(HttpClient cliente, Guid? sessaoId, string mensagem)
    {
        var resposta = await cliente.PostAsJsonAsync("/api/chat", new { sessaoId, mensagem });
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await resposta.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static object DadosEntrega(Guid sessaoId) => new
    {
        sessaoId,
        nome = "Dona Maria",
        telefone = "(27) 99999-1234",
        endereco = "Rua Augusto Calmon, 100",
        bairro = "Jardim da Penha",
        formaPagamento = "Dinheiro",
        trocoPara = 100,
        faixaEtaria = "60-mais"
    };

    [Fact]
    public async Task Chat_cria_sessao_e_devolve_o_carrinho()
    {
        var cliente = _fabrica.CreateClient();

        var corpo = await EnviarAsync(cliente, null, "quero 2 arroz 5 kg");

        Assert.NotEqual(Guid.Empty, corpo.GetProperty("sessaoId").GetGuid());
        Assert.Equal(1, corpo.GetProperty("carrinho").GetProperty("itens").GetArrayLength());
        Assert.True(corpo.GetProperty("modoSimulado").GetBoolean());
    }

    [Fact]
    public async Task Pedido_completo_grava_e_baixa_o_estoque()
    {
        var cliente = _fabrica.CreateClient();
        var painel = await _fabrica.ClientePainelAsync();

        var inicio = await EnviarAsync(cliente, null, "quero 2 arroz 5 kg");
        var sessaoId = inicio.GetProperty("sessaoId").GetGuid();
        var produtoId = inicio.GetProperty("carrinho").GetProperty("itens")[0].GetProperty("produtoId").GetInt32();
        var estoqueAntes = await EstoqueAsync(painel, produtoId);

        await EnviarAsync(cliente, sessaoId, "moro em jardim da penha");
        var confirmacao = await EnviarAsync(cliente, sessaoId, "confirmo");
        Assert.Equal("AguardandoDadosEntrega", confirmacao.GetProperty("estado").GetString());

        var resposta = await cliente.PostAsJsonAsync("/api/pedidos", DadosEntrega(sessaoId), FabricaFregues.Json);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var pedido = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(3m, pedido.GetProperty("taxaEntrega").GetDecimal());
        Assert.Equal(estoqueAntes - 2, await EstoqueAsync(painel, produtoId));

        var segunda = await cliente.PostAsJsonAsync("/api/pedidos", DadosEntrega(sessaoId), FabricaFregues.Json);
        Assert.Equal(HttpStatusCode.BadRequest, segunda.StatusCode);
    }

    [Fact]
    public async Task Pedido_sem_confirmacao_na_conversa_e_recusado()
    {
        var cliente = _fabrica.CreateClient();
        var inicio = await EnviarAsync(cliente, null, "quero 2 arroz 5 kg");

        var resposta = await cliente.PostAsJsonAsync("/api/pedidos", DadosEntrega(inicio.GetProperty("sessaoId").GetGuid()), FabricaFregues.Json);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Pedido_com_dados_invalidos_lista_os_erros()
    {
        var cliente = _fabrica.CreateClient();
        var inicio = await EnviarAsync(cliente, null, "quero 2 arroz 5 kg");
        var sessaoId = inicio.GetProperty("sessaoId").GetGuid();
        await EnviarAsync(cliente, sessaoId, "moro em jardim da penha");
        await EnviarAsync(cliente, sessaoId, "confirmo");

        var resposta = await cliente.PostAsJsonAsync("/api/pedidos", new { sessaoId, nome = "", telefone = "1", endereco = "", bairro = "Serra", formaPagamento = "Pix" }, FabricaFregues.Json);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(corpo.GetProperty("detalhes").GetArrayLength() >= 4);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Mensagem_vazia_e_recusada(string mensagem)
    {
        var resposta = await _fabrica.CreateClient().PostAsJsonAsync("/api/chat", new { mensagem });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Mensagem_longa_demais_e_recusada()
    {
        var resposta = await _fabrica.CreateClient().PostAsJsonAsync("/api/chat", new { mensagem = new string('a', 501) });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Loja_informa_bairros_e_pedido_minimo()
    {
        var corpo = await _fabrica.CreateClient().GetFromJsonAsync<JsonElement>("/api/loja");

        Assert.Equal("Mercadinho Bom Preço", corpo.GetProperty("nome").GetString());
        Assert.True(corpo.GetProperty("bairros").GetArrayLength() > 5);
    }

    private static async Task<decimal> EstoqueAsync(HttpClient painel, int produtoId)
    {
        var produtos = await painel.GetFromJsonAsync<JsonElement>("/api/painel/produtos");
        return produtos.EnumerateArray().First(p => p.GetProperty("id").GetInt32() == produtoId).GetProperty("estoque").GetDecimal();
    }
}
