using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fregues.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Fregues.Api.IntegrationTests;

public class AvaliacaoTests : IClassFixture<FabricaFregues>
{
    private static readonly int[] RespostasBoas = [5, 1, 5, 1, 5, 1, 5, 1, 5, 1];

    private readonly FabricaFregues _fabrica;

    public AvaliacaoTests(FabricaFregues fabrica)
    {
        _fabrica = fabrica;
    }

    private static async Task<JsonElement> EnviarAsync(HttpClient cliente, Guid? sessaoId, string mensagem)
    {
        var resposta = await cliente.PostAsJsonAsync("/api/chat", new { sessaoId, mensagem });
        return await resposta.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<(Guid SessaoId, int PedidoId)> FazerPedidoAsync(HttpClient cliente)
    {
        var inicio = await EnviarAsync(cliente, null, "quero 2 arroz 5 kg");
        var sessaoId = inicio.GetProperty("sessaoId").GetGuid();
        await EnviarAsync(cliente, sessaoId, "moro em jardim da penha");
        await EnviarAsync(cliente, sessaoId, "confirmo");
        var resposta = await cliente.PostAsJsonAsync("/api/pedidos", new
        {
            sessaoId,
            nome = "V1",
            telefone = "(27) 99999-0000",
            endereco = "Rua Inventada, 10",
            bairro = "Jardim da Penha",
            formaPagamento = "Pix",
            faixaEtaria = "60-mais"
        }, FabricaFregues.Json);
        resposta.EnsureSuccessStatusCode();
        var pedido = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        return (sessaoId, pedido.GetProperty("pedidoId").GetInt32());
    }

    [Fact]
    public async Task Grava_a_avaliacao_e_aparece_nos_indicadores()
    {
        var cliente = _fabrica.CreateClient();
        var (sessaoId, pedidoId) = await FazerPedidoAsync(cliente);

        var resposta = await cliente.PostAsJsonAsync($"/api/pedidos/{pedidoId}/avaliacao", new { sessaoId, respostas = RespostasBoas, precisouDeAjuda = false, comentario = "Gostei" });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(100m, corpo.GetProperty("pontuacao").GetDecimal());

        var painel = await _fabrica.ClientePainelAsync();
        var indicadores = await painel.GetFromJsonAsync<JsonElement>("/api/painel/indicadores");
        Assert.True(indicadores.GetProperty("avaliacoes").GetInt32() >= 1);
        Assert.NotEqual(JsonValueKind.Null, indicadores.GetProperty("susMedio").ValueKind);
        Assert.NotEqual(JsonValueKind.Null, indicadores.GetProperty("susMedio60Mais").ValueKind);
    }

    [Fact]
    public async Task Cada_pedido_so_pode_ser_avaliado_uma_vez()
    {
        var cliente = _fabrica.CreateClient();
        var (sessaoId, pedidoId) = await FazerPedidoAsync(cliente);
        var corpo = new { sessaoId, respostas = RespostasBoas, precisouDeAjuda = true };

        await cliente.PostAsJsonAsync($"/api/pedidos/{pedidoId}/avaliacao", corpo);
        var segunda = await cliente.PostAsJsonAsync($"/api/pedidos/{pedidoId}/avaliacao", corpo);

        Assert.Equal(HttpStatusCode.Conflict, segunda.StatusCode);
    }

    [Fact]
    public async Task Recusa_avaliacao_de_pedido_de_outra_conversa()
    {
        var cliente = _fabrica.CreateClient();
        var (_, pedidoId) = await FazerPedidoAsync(cliente);

        var resposta = await cliente.PostAsJsonAsync($"/api/pedidos/{pedidoId}/avaliacao", new { sessaoId = Guid.NewGuid(), respostas = RespostasBoas, precisouDeAjuda = false });

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Recusa_avaliacao_incompleta()
    {
        var cliente = _fabrica.CreateClient();
        var (sessaoId, pedidoId) = await FazerPedidoAsync(cliente);

        var resposta = await cliente.PostAsJsonAsync($"/api/pedidos/{pedidoId}/avaliacao", new { sessaoId, respostas = new[] { 5, 1, 5 }, precisouDeAjuda = false });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Cria_a_tabela_de_avaliacoes_em_banco_que_ja_existia()
    {
        _fabrica.CreateClient();
        using var escopo = _fabrica.Services.CreateScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<FreguesDbContext>();
        await contexto.Database.ExecuteSqlRawAsync("DROP TABLE avaliacoes");

        await DadosIniciais.PrepararBancoAsync(contexto);

        Assert.Equal(0, await contexto.Avaliacoes.CountAsync(a => a.PedidoId == -1));
    }
}
