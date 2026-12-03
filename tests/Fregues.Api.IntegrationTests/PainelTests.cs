using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Fregues.Api.IntegrationTests;

public class PainelTests : IClassFixture<FabricaFregues>
{
    private readonly FabricaFregues _fabrica;

    public PainelTests(FabricaFregues fabrica)
    {
        _fabrica = fabrica;
    }

    [Theory]
    [InlineData("/api/painel/pedidos")]
    [InlineData("/api/painel/produtos")]
    [InlineData("/api/painel/indicadores")]
    public async Task Painel_exige_login(string rota)
    {
        var resposta = await _fabrica.CreateClient().GetAsync(rota);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Senha_errada_nao_entra()
    {
        var resposta = await _fabrica.CreateClient().PostAsJsonAsync("/api/painel/login", new { senha = "errada" });

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Lojista_aceita_e_cancela_pedido_devolvendo_o_estoque()
    {
        var cliente = _fabrica.CreateClient();
        var painel = await _fabrica.ClientePainelAsync();
        var pedidoId = await CriarPedidoAsync(cliente);

        var pedidos = await painel.GetFromJsonAsync<JsonElement>("/api/painel/pedidos");
        var pedido = pedidos.EnumerateArray().First(p => p.GetProperty("id").GetInt32() == pedidoId);
        Assert.Equal("Recebido", pedido.GetProperty("status").GetString());
        var item = pedido.GetProperty("itens")[0];
        var produtos = await painel.GetFromJsonAsync<JsonElement>($"/api/painel/produtos?busca={Uri.EscapeDataString(item.GetProperty("nome").GetString()!)}");
        var estoqueAntes = produtos[0].GetProperty("estoque").GetDecimal();

        var aceite = await painel.PatchAsJsonAsync($"/api/painel/pedidos/{pedidoId}/status", new { status = "EmSeparacao" }, FabricaFregues.Json);
        Assert.Equal(HttpStatusCode.OK, aceite.StatusCode);

        var cancelamento = await painel.PatchAsJsonAsync($"/api/painel/pedidos/{pedidoId}/status", new { status = "Cancelado" }, FabricaFregues.Json);
        Assert.Equal(HttpStatusCode.OK, cancelamento.StatusCode);

        produtos = await painel.GetFromJsonAsync<JsonElement>($"/api/painel/produtos?busca={Uri.EscapeDataString(item.GetProperty("nome").GetString()!)}");
        Assert.Equal(estoqueAntes + item.GetProperty("quantidade").GetDecimal(), produtos[0].GetProperty("estoque").GetDecimal());
    }

    [Fact]
    public async Task Lojista_ajusta_estoque_e_o_agente_passa_a_ver()
    {
        var painel = await _fabrica.ClientePainelAsync();
        var produtos = await painel.GetFromJsonAsync<JsonElement>("/api/painel/produtos?busca=banana");
        var banana = produtos[0].GetProperty("id").GetInt32();

        var resposta = await painel.PatchAsJsonAsync($"/api/painel/produtos/{banana}", new { estoque = 0 });
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var chat = await _fabrica.CreateClient().PostAsJsonAsync("/api/chat", new { mensagem = "quero 1 banana" });
        var corpo = await chat.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, corpo.GetProperty("carrinho").GetProperty("itens").GetArrayLength());
    }

    [Fact]
    public async Task Indicadores_contam_sessoes_e_pedidos()
    {
        var cliente = _fabrica.CreateClient();
        await CriarPedidoAsync(cliente);
        var painel = await _fabrica.ClientePainelAsync();

        var indicadores = await painel.GetFromJsonAsync<JsonElement>("/api/painel/indicadores");

        Assert.True(indicadores.GetProperty("sessoes").GetInt32() >= 1);
        Assert.True(indicadores.GetProperty("pedidos").GetInt32() >= 1);
        Assert.True(indicadores.GetProperty("taxaConclusao").GetDouble() > 0);
        Assert.Contains(indicadores.GetProperty("porFaixaEtaria").EnumerateArray(), f => f.GetProperty("faixaEtaria").GetString() == "60-mais");
    }

    private static async Task<int> CriarPedidoAsync(HttpClient cliente)
    {
        var inicio = await cliente.PostAsJsonAsync("/api/chat", new { mensagem = "quero 3 feijão carioca" });
        var corpo = await inicio.Content.ReadFromJsonAsync<JsonElement>();
        var sessaoId = corpo.GetProperty("sessaoId").GetGuid();
        await cliente.PostAsJsonAsync("/api/chat", new { sessaoId, mensagem = "moro em mata da praia" });
        await cliente.PostAsJsonAsync("/api/chat", new { sessaoId, mensagem = "confirmo" });
        var pedido = await cliente.PostAsJsonAsync("/api/pedidos", new
        {
            sessaoId,
            nome = "Seu José",
            telefone = "27988887777",
            endereco = "Rua da Lama, 5",
            bairro = "Mata da Praia",
            formaPagamento = "Pix",
            faixaEtaria = "60-mais"
        }, FabricaFregues.Json);
        Assert.Equal(HttpStatusCode.Created, pedido.StatusCode);
        return (await pedido.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("pedidoId").GetInt32();
    }
}
