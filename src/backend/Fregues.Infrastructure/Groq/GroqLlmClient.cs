using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Fregues.Agent.Llm;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Fregues.Infrastructure.Groq;

public class OpcoesGroq
{
    public string ApiKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://api.groq.com/openai/v1";
    public string Modelo { get; set; } = "openai/gpt-oss-120b";
    public double Temperatura { get; set; } = 0.3;
    public string EsforcoRaciocinio { get; set; } = "low";
    public int MaximoTokensResposta { get; set; } = 900;
    public int MaximoTentativas { get; set; } = 4;
    public int EsperaMaximaSegundos { get; set; } = 25;
}

public class GroqLlmClient : ILlmClient
{
    private readonly HttpClient _http;
    private readonly OpcoesGroq _opcoes;
    private readonly ILogger<GroqLlmClient> _logger;

    public GroqLlmClient(HttpClient http, OpcoesGroq opcoes, ILogger<GroqLlmClient>? logger = null)
    {
        _http = http;
        _opcoes = opcoes;
        _logger = logger ?? NullLogger<GroqLlmClient>.Instance;
    }

    public string Modelo => _opcoes.Modelo;

    public async Task<LlmResposta> CompletarAsync(IReadOnlyList<LlmMensagem> mensagens, IReadOnlyList<DefinicaoFerramenta> ferramentas, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_opcoes.ApiKey))
        {
            throw new LlmIndisponivelException("A chave GROQ_API_KEY não foi configurada.");
        }

        var corpo = MontarCorpo(mensagens, ferramentas).ToJsonString();

        for (var tentativa = 1; ; tentativa++)
        {
            using var requisicao = new HttpRequestMessage(HttpMethod.Post, $"{_opcoes.BaseUrl.TrimEnd('/')}/chat/completions")
            {
                Content = new StringContent(corpo, Encoding.UTF8, "application/json")
            };
            requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _opcoes.ApiKey);

            HttpResponseMessage resposta;
            try
            {
                resposta = await _http.SendAsync(requisicao, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
            {
                if (tentativa >= _opcoes.MaximoTentativas)
                {
                    throw new LlmIndisponivelException("Não foi possível falar com o Groq.", ex);
                }

                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, tentativa)), cancellationToken);
                continue;
            }

            using (resposta)
            {
                var conteudo = await resposta.Content.ReadAsStringAsync(cancellationToken);

                if (resposta.IsSuccessStatusCode)
                {
                    return LerResposta(conteudo);
                }

                var podeRepetir = resposta.StatusCode == HttpStatusCode.TooManyRequests
                                  || (int)resposta.StatusCode >= 500
                                  || (resposta.StatusCode == HttpStatusCode.BadRequest && conteudo.Contains("tool_use_failed", StringComparison.Ordinal));

                _logger.LogWarning("Groq respondeu {Status} na tentativa {Tentativa}", (int)resposta.StatusCode, tentativa);

                if (!podeRepetir || tentativa >= _opcoes.MaximoTentativas)
                {
                    throw new LlmIndisponivelException($"O Groq respondeu {(int)resposta.StatusCode}: {Resumir(conteudo)}");
                }

                await Task.Delay(TempoDeEspera(resposta, tentativa), cancellationToken);
            }
        }
    }

    private JsonObject MontarCorpo(IReadOnlyList<LlmMensagem> mensagens, IReadOnlyList<DefinicaoFerramenta> ferramentas)
    {
        var corpo = new JsonObject
        {
            ["model"] = _opcoes.Modelo,
            ["messages"] = new JsonArray(mensagens.Select(ConverterMensagem).ToArray<JsonNode?>()),
            ["temperature"] = _opcoes.Temperatura,
            ["max_completion_tokens"] = _opcoes.MaximoTokensResposta
        };

        if (ferramentas.Count > 0)
        {
            corpo["tools"] = new JsonArray(ferramentas.Select(f => (JsonNode?)new JsonObject
            {
                ["type"] = "function",
                ["function"] = new JsonObject
                {
                    ["name"] = f.Nome,
                    ["description"] = f.Descricao,
                    ["parameters"] = JsonNode.Parse(f.ParametrosJsonSchema)
                }
            }).ToArray());
            corpo["tool_choice"] = "auto";
        }

        if (_opcoes.Modelo.StartsWith("openai/gpt-oss", StringComparison.OrdinalIgnoreCase))
        {
            corpo["reasoning_effort"] = _opcoes.EsforcoRaciocinio;
            corpo["include_reasoning"] = false;
        }

        return corpo;
    }

    private static JsonNode ConverterMensagem(LlmMensagem mensagem)
    {
        switch (mensagem.Papel)
        {
            case PapelMensagem.Sistema:
                return new JsonObject { ["role"] = "system", ["content"] = mensagem.Conteudo };
            case PapelMensagem.Usuario:
                return new JsonObject { ["role"] = "user", ["content"] = mensagem.Conteudo };
            case PapelMensagem.Ferramenta:
                return new JsonObject
                {
                    ["role"] = "tool",
                    ["tool_call_id"] = mensagem.IdChamada,
                    ["name"] = mensagem.NomeFerramenta,
                    ["content"] = mensagem.Conteudo
                };
            default:
                var assistente = new JsonObject { ["role"] = "assistant", ["content"] = mensagem.Conteudo ?? string.Empty };
                if (mensagem.Chamadas is { Count: > 0 })
                {
                    assistente["tool_calls"] = new JsonArray(mensagem.Chamadas.Select(c => (JsonNode?)new JsonObject
                    {
                        ["id"] = c.Id,
                        ["type"] = "function",
                        ["function"] = new JsonObject { ["name"] = c.Nome, ["arguments"] = c.ArgumentosJson }
                    }).ToArray());
                }

                return assistente;
        }
    }

    private static LlmResposta LerResposta(string conteudo)
    {
        using var documento = JsonDocument.Parse(conteudo);
        var raiz = documento.RootElement;
        var mensagem = raiz.GetProperty("choices")[0].GetProperty("message");

        string? texto = null;
        if (mensagem.TryGetProperty("content", out var conteudoMensagem) && conteudoMensagem.ValueKind == JsonValueKind.String)
        {
            texto = conteudoMensagem.GetString();
        }

        var chamadas = new List<ChamadaFerramenta>();
        if (mensagem.TryGetProperty("tool_calls", out var toolCalls) && toolCalls.ValueKind == JsonValueKind.Array)
        {
            foreach (var chamada in toolCalls.EnumerateArray())
            {
                var funcao = chamada.GetProperty("function");
                chamadas.Add(new ChamadaFerramenta(
                    chamada.GetProperty("id").GetString() ?? Guid.NewGuid().ToString("N"),
                    funcao.GetProperty("name").GetString() ?? string.Empty,
                    funcao.TryGetProperty("arguments", out var argumentos) ? argumentos.GetString() ?? "{}" : "{}"));
            }
        }

        var tokensEntrada = 0;
        var tokensSaida = 0;
        var tokensCache = 0;
        if (raiz.TryGetProperty("usage", out var uso) && uso.ValueKind == JsonValueKind.Object)
        {
            tokensEntrada = LerInteiro(uso, "prompt_tokens");
            tokensSaida = LerInteiro(uso, "completion_tokens");
            if (uso.TryGetProperty("prompt_tokens_details", out var detalhes) && detalhes.ValueKind == JsonValueKind.Object)
            {
                tokensCache = LerInteiro(detalhes, "cached_tokens");
            }
        }

        return new LlmResposta(texto, chamadas, tokensEntrada, tokensSaida, tokensCache);
    }

    private TimeSpan TempoDeEspera(HttpResponseMessage resposta, int tentativa)
    {
        var maximo = TimeSpan.FromSeconds(_opcoes.EsperaMaximaSegundos);
        if (resposta.Headers.RetryAfter?.Delta is { } delta)
        {
            return delta < maximo ? delta + TimeSpan.FromMilliseconds(250) : maximo;
        }

        if (resposta.Headers.TryGetValues("retry-after", out var valores)
            && double.TryParse(valores.FirstOrDefault(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var segundos))
        {
            var espera = TimeSpan.FromSeconds(segundos + 0.25);
            return espera < maximo ? espera : maximo;
        }

        var exponencial = TimeSpan.FromSeconds(Math.Pow(2, tentativa));
        return exponencial < maximo ? exponencial : maximo;
    }

    private static int LerInteiro(JsonElement elemento, string nome) =>
        elemento.TryGetProperty(nome, out var valor) && valor.TryGetInt32(out var numero) ? numero : 0;

    private static string Resumir(string conteudo) => conteudo.Length <= 300 ? conteudo : conteudo[..300];
}
