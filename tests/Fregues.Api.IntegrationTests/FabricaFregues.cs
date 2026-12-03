using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Fregues.Api.IntegrationTests;

public class FabricaFregues : WebApplicationFactory<Program>
{
    public const string SenhaPainel = "senha-de-teste";

    private readonly string _banco = Path.Combine(Path.GetTempPath(), $"fregues-teste-{Guid.NewGuid():N}.db");

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Llm:Modo", "simulado");
        builder.UseSetting("ConnectionStrings:Fregues", $"Data Source={_banco}");
        builder.UseSetting("Painel:Senha", SenhaPainel);
        builder.UseSetting("Limites:MensagensPorMinutoPorIp", "1000");
    }

    public async Task<HttpClient> ClientePainelAsync()
    {
        var cliente = CreateClient();
        var resposta = await cliente.PostAsJsonAsync("/api/painel/login", new { senha = SenhaPainel });
        resposta.EnsureSuccessStatusCode();
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", corpo.GetProperty("token").GetString());
        return cliente;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(_banco);
        }
        catch (IOException)
        {
        }
    }
}
