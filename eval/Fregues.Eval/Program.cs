using System.Text.Json;
using System.Text.Json.Serialization;
using Fregues.Agent;
using Fregues.Agent.Ferramentas;
using Fregues.Agent.Llm;
using Fregues.Domain;
using Fregues.Eval;
using Fregues.Infrastructure.Dados;
using Fregues.Infrastructure.Groq;

var opcoesJson = new JsonSerializerOptions(JsonSerializerDefaults.Web)
{
    Converters = { new JsonStringEnumConverter() },
    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
};

var argumentos = LerArgumentos(args);
var raiz = EncontrarRaiz();
var simulado = argumentos.ContainsKey("simulado");
var modelo = simulado ? "simulado" : argumentos.GetValueOrDefault("modelo") ?? "openai/gpt-oss-120b";
var pausa = TimeSpan.FromSeconds(double.Parse(argumentos.GetValueOrDefault("pausa") ?? (simulado ? "0" : "3"), System.Globalization.CultureInfo.InvariantCulture));
var pastaSaida = argumentos.GetValueOrDefault("saida") ?? Path.Combine(raiz, "eval", "relatorios");
Directory.CreateDirectory(pastaSaida);

var produtos = DadosIniciais.LerCatalogo(Path.Combine(raiz, "data", "seed", "catalogo.json"));
var loja = DadosIniciais.LerLoja(Path.Combine(raiz, "data", "seed", "loja.json"));

var casos = Directory.GetFiles(Path.Combine(raiz, "eval", "casos"), "*.json")
    .OrderBy(f => f)
    .SelectMany(arquivo =>
    {
        var conteudo = JsonSerializer.Deserialize<ArquivoDeCasos>(File.ReadAllText(arquivo), opcoesJson)!;
        foreach (var caso in conteudo.Casos)
        {
            caso.Categoria = conteudo.Categoria;
        }

        return conteudo.Casos;
    })
    .ToList();

if (argumentos.TryGetValue("categoria", out var categoria))
{
    casos = casos.Where(c => Texto.Normalizar(c.Categoria).Contains(Texto.Normalizar(categoria)) || c.Id.StartsWith(categoria, StringComparison.OrdinalIgnoreCase)).ToList();
}

if (argumentos.TryGetValue("casos", out var ids))
{
    var selecionados = ids.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToHashSet();
    casos = casos.Where(c => selecionados.Contains(c.Id)).ToList();
}

var slug = modelo.Replace('/', '-');
var arquivoResultados = Path.Combine(pastaSaida, $"resultados-{slug}.jsonl");
var anteriores = File.Exists(arquivoResultados)
    ? File.ReadAllLines(arquivoResultados).Where(l => l.Length > 0).Select(l => JsonSerializer.Deserialize<ResultadoCaso>(l, opcoesJson)!).ToList()
    : new List<ResultadoCaso>();

if (argumentos.ContainsKey("continuar"))
{
    var feitos = anteriores.Where(r => r.Erro is null).Select(r => r.Id).ToHashSet();
    casos = casos.Where(c => !feitos.Contains(c.Id)).ToList();
}
else if (!argumentos.ContainsKey("acrescentar"))
{
    anteriores.Clear();
    File.WriteAllText(arquivoResultados, string.Empty);
}

ILlmClient llm;
if (simulado)
{
    llm = new LlmSimulado();
}
else
{
    var chave = Environment.GetEnvironmentVariable("GROQ_API_KEY");
    if (string.IsNullOrWhiteSpace(chave))
    {
        Console.Error.WriteLine("Defina a variável de ambiente GROQ_API_KEY ou use --simulado.");
        return 1;
    }

    llm = new GroqLlmClient(new HttpClient { Timeout = TimeSpan.FromSeconds(60) }, new OpcoesGroq
    {
        ApiKey = chave,
        Modelo = modelo,
        MaximoTentativas = 8,
        EsperaMaximaSegundos = 60
    });
}

var promptSistema = AgenteFregues.CarregarPromptSistema();
Console.WriteLine($"Modelo: {modelo} · {casos.Count} casos · resultados em {arquivoResultados}");

var novos = new List<ResultadoCaso>();
foreach (var caso in casos)
{
    var catalogo = new CatalogoEmMemoria(DadosIniciais.LerCatalogo(Path.Combine(raiz, "data", "seed", "catalogo.json")));
    var agente = new AgenteFregues(simulado ? new LlmSimulado() : llm, new ExecutorFerramentas(catalogo, loja), loja);
    var sessao = new SessaoChat(Guid.NewGuid(), DateTimeOffset.UtcNow);
    var turnos = new List<TurnoExecutado>();
    ResultadoCaso resultado;

    try
    {
        foreach (var mensagem in caso.Turnos)
        {
            var resposta = await agente.ProcessarAsync(sessao, mensagem);
            turnos.Add(new TurnoExecutado(
                mensagem,
                resposta.Texto,
                resposta.Chamadas.Select(c => c.Nome).ToList(),
                resposta.LatenciaMs,
                resposta.ChamadasLlm,
                resposta.TokensEntrada,
                resposta.TokensSaida,
                resposta.TokensEmCache,
                resposta.ValoresSemOrigem.ToList(),
                resposta.AlucinacaoCorrigida));
        }

        resultado = Avaliador.Avaliar(caso, modelo, turnos, sessao, produtos, promptSistema);
    }
    catch (LlmIndisponivelException ex)
    {
        resultado = new ResultadoCaso(caso.Id, caso.Categoria, modelo, DateTimeOffset.UtcNow, turnos, new List<ItemFinal>(), sessao.Estado.ToString(), new List<Verificacao>(), caso.Esperado.Carrinho?.Count ?? 0, 0, 0, ex.Message);
    }

    novos.Add(resultado);
    File.AppendAllText(arquivoResultados, JsonSerializer.Serialize(resultado, opcoesJson) + Environment.NewLine);
    Console.WriteLine($"{(resultado.Passou ? "OK   " : "FALHA")} {caso.Id} {string.Join("; ", resultado.Verificacoes.Where(v => !v.Passou).Select(v => $"{v.Nome}: {v.Detalhe}"))}{resultado.Erro}");

    if (resultado.Erro is not null && resultado.Erro.Contains("429"))
    {
        Console.Error.WriteLine("Limite do Groq atingido. Rode de novo mais tarde com --continuar.");
        break;
    }

    if (pausa > TimeSpan.Zero)
    {
        await Task.Delay(pausa);
    }
}

var todos = anteriores.Where(a => novos.All(n => n.Id != a.Id)).Concat(novos)
    .GroupBy(r => r.Id)
    .Select(g => g.Last())
    .OrderBy(r => r.Categoria)
    .ThenBy(r => r.Id)
    .ToList();

var agora = DateTimeOffset.UtcNow;
var arquivoRelatorio = Path.Combine(pastaSaida, $"eval-{slug}-{agora:yyyyMMdd-HHmm}.md");
File.WriteAllText(arquivoRelatorio, Relatorio.Gerar(todos, modelo, agora));
Console.WriteLine($"Relatório: {arquivoRelatorio}");
return 0;

static Dictionary<string, string> LerArgumentos(string[] args)
{
    var resultado = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (var i = 0; i < args.Length; i++)
    {
        if (!args[i].StartsWith("--", StringComparison.Ordinal))
        {
            continue;
        }

        var chave = args[i][2..];
        var temValor = i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal);
        resultado[chave] = temValor ? args[++i] : "true";
    }

    return resultado;
}

static string EncontrarRaiz()
{
    var pasta = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (pasta is not null && !File.Exists(Path.Combine(pasta.FullName, "data", "seed", "catalogo.json")))
    {
        pasta = pasta.Parent;
    }

    return pasta?.FullName ?? throw new InvalidOperationException("Rode o eval de dentro do repositório do Freguês.");
}
