using System.Net;
using System.Text;
using System.Text.Json;
using Fregues.Agent.Ferramentas;
using Fregues.Agent.Llm;
using Fregues.Infrastructure.Groq;

namespace Fregues.Api.IntegrationTests;

public class GroqLlmClientTests
{
    private sealed class ServidorFalso : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _respostas = new();

        public List<string> Corpos { get; } = new();

        public List<string?> Autorizacoes { get; } = new();

        public ServidorFalso Responder(HttpStatusCode status, string corpo, TimeSpan? retryAfter = null)
        {
            var resposta = new HttpResponseMessage(status) { Content = new StringContent(corpo, Encoding.UTF8, "application/json") };
            if (retryAfter is not null)
            {
                resposta.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(retryAfter.Value);
            }

            _respostas.Enqueue(resposta);
            return this;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Corpos.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            Autorizacoes.Add(request.Headers.Authorization?.ToString());
            return _respostas.Dequeue();
        }
    }

    private const string RespostaComFerramenta = """
        {"choices":[{"index":0,"message":{"role":"assistant","content":"","tool_calls":[{"id":"fc_1","type":"function","function":{"name":"buscar_produtos","arguments":"{\"termo\":\"arroz\"}"}}]},"finish_reason":"tool_calls"}],
         "usage":{"prompt_tokens":1200,"completion_tokens":40,"total_tokens":1240,"prompt_tokens_details":{"cached_tokens":1024}}}
        """;

    private static GroqLlmClient Cliente(ServidorFalso servidor, string modelo = "openai/gpt-oss-120b") =>
        new(new HttpClient(servidor), new OpcoesGroq { ApiKey = "gsk_teste", Modelo = modelo, EsperaMaximaSegundos = 1 });

    private static List<LlmMensagem> Conversa()
    {
        var chamada = new ChamadaFerramenta("fc_0", "ver_carrinho", "{}");
        return new List<LlmMensagem>
        {
            LlmMensagem.Sistema("regras"),
            LlmMensagem.Usuario("quero arroz"),
            LlmMensagem.Assistente(null, new[] { chamada }),
            LlmMensagem.Resultado(chamada, """{"itens":[]}""")
        };
    }

    [Fact]
    public async Task Envia_requisicao_no_formato_de_tool_calling_do_groq()
    {
        var servidor = new ServidorFalso().Responder(HttpStatusCode.OK, RespostaComFerramenta);

        await Cliente(servidor).CompletarAsync(Conversa(), DefinicoesFerramentas.Todas);

        using var corpo = JsonDocument.Parse(servidor.Corpos.Single());
        var raiz = corpo.RootElement;
        Assert.Equal("Bearer gsk_teste", servidor.Autorizacoes.Single());
        Assert.Equal("openai/gpt-oss-120b", raiz.GetProperty("model").GetString());
        Assert.Equal("low", raiz.GetProperty("reasoning_effort").GetString());
        Assert.False(raiz.GetProperty("include_reasoning").GetBoolean());
        Assert.Equal(9, raiz.GetProperty("tools").GetArrayLength());
        Assert.Equal("object", raiz.GetProperty("tools")[0].GetProperty("function").GetProperty("parameters").GetProperty("type").GetString());

        var mensagens = raiz.GetProperty("messages");
        Assert.Equal("system", mensagens[0].GetProperty("role").GetString());
        Assert.Equal("ver_carrinho", mensagens[2].GetProperty("tool_calls")[0].GetProperty("function").GetProperty("name").GetString());
        Assert.Equal("tool", mensagens[3].GetProperty("role").GetString());
        Assert.Equal("fc_0", mensagens[3].GetProperty("tool_call_id").GetString());
    }

    [Fact]
    public async Task Nao_envia_parametros_de_raciocinio_para_outros_modelos()
    {
        var servidor = new ServidorFalso().Responder(HttpStatusCode.OK, RespostaComFerramenta);

        await Cliente(servidor, "llama-3.3-70b-versatile").CompletarAsync(Conversa(), DefinicoesFerramentas.Todas);

        using var corpo = JsonDocument.Parse(servidor.Corpos.Single());
        Assert.False(corpo.RootElement.TryGetProperty("reasoning_effort", out _));
    }

    [Fact]
    public async Task Le_chamadas_de_ferramenta_e_uso_de_tokens()
    {
        var servidor = new ServidorFalso().Responder(HttpStatusCode.OK, RespostaComFerramenta);

        var resposta = await Cliente(servidor).CompletarAsync(Conversa(), DefinicoesFerramentas.Todas);

        var chamada = Assert.Single(resposta.Chamadas);
        Assert.Equal("fc_1", chamada.Id);
        Assert.Equal("buscar_produtos", chamada.Nome);
        Assert.Equal("""{"termo":"arroz"}""", chamada.ArgumentosJson);
        Assert.Equal(1200, resposta.TokensEntrada);
        Assert.Equal(40, resposta.TokensSaida);
        Assert.Equal(1024, resposta.TokensEmCache);
    }

    [Fact]
    public async Task Espera_e_repete_quando_o_groq_responde_429()
    {
        var servidor = new ServidorFalso()
            .Responder(HttpStatusCode.TooManyRequests, """{"error":{"message":"Rate limit reached"}}""", TimeSpan.FromMilliseconds(10))
            .Responder(HttpStatusCode.OK, """{"choices":[{"message":{"role":"assistant","content":"Olá!"}}],"usage":{"prompt_tokens":10,"completion_tokens":2}}""");

        var resposta = await Cliente(servidor).CompletarAsync(Conversa(), DefinicoesFerramentas.Todas);

        Assert.Equal("Olá!", resposta.Texto);
        Assert.Equal(2, servidor.Corpos.Count);
    }

    [Fact]
    public async Task Erro_de_autenticacao_vira_llm_indisponivel_sem_repetir()
    {
        var servidor = new ServidorFalso().Responder(HttpStatusCode.Unauthorized, """{"error":{"message":"Invalid API Key"}}""");

        await Assert.ThrowsAsync<LlmIndisponivelException>(() => Cliente(servidor).CompletarAsync(Conversa(), DefinicoesFerramentas.Todas));
        Assert.Single(servidor.Corpos);
    }

    [Fact]
    public async Task Sem_chave_configurada_nao_chama_o_groq()
    {
        var servidor = new ServidorFalso();
        var cliente = new GroqLlmClient(new HttpClient(servidor), new OpcoesGroq { ApiKey = "" });

        await Assert.ThrowsAsync<LlmIndisponivelException>(() => cliente.CompletarAsync(Conversa(), DefinicoesFerramentas.Todas));
        Assert.Empty(servidor.Corpos);
    }
}
