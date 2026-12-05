using System.Diagnostics;
using System.Reflection;
using Fregues.Agent.Ferramentas;
using Fregues.Agent.Llm;
using Fregues.Domain;

namespace Fregues.Agent;

public record ChamadaRegistrada(string Nome, string Argumentos, bool Sucesso, string Resultado);

public record RespostaAgente(
    string Texto,
    IReadOnlyList<ChamadaRegistrada> Chamadas,
    int ChamadasLlm,
    int TokensEntrada,
    int TokensSaida,
    int TokensEmCache,
    long LatenciaMs,
    IReadOnlyList<decimal> ValoresSemOrigem,
    bool AlucinacaoCorrigida,
    bool PedidoConfirmado);

public class OpcoesAgente
{
    public int MaximoIteracoes { get; set; } = 12;
    public int TurnosNoContexto { get; set; } = 6;
    public bool CorrigirValoresSemOrigem { get; set; } = true;
}

public class AgenteFregues
{
    public const string MensagemFalha = "Desculpe, não consegui concluir agora. Pode repetir de outro jeito?";

    private static readonly string[] DiasDaSemana = { "domingo", "segunda-feira", "terça-feira", "quarta-feira", "quinta-feira", "sexta-feira", "sábado" };

    private readonly ILlmClient _llm;
    private readonly ExecutorFerramentas _executor;
    private readonly Loja _loja;
    private readonly OpcoesAgente _opcoes;
    private readonly TimeProvider _relogio;
    private readonly string _promptSistema;

    public AgenteFregues(ILlmClient llm, ExecutorFerramentas executor, Loja loja, OpcoesAgente? opcoes = null, TimeProvider? relogio = null)
    {
        _llm = llm;
        _executor = executor;
        _loja = loja;
        _opcoes = opcoes ?? new OpcoesAgente();
        _relogio = relogio ?? TimeProvider.System;
        _promptSistema = CarregarPromptSistema()
            .Replace("{LOJA}", loja.Nome)
            .Replace("{CIDADE}", $"{loja.Bairro}, {loja.Cidade}");
    }

    public static string CarregarPromptSistema()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Fregues.Agent.Prompts.sistema.md")
            ?? throw new InvalidOperationException("Prompt de sistema não encontrado.");
        using var leitor = new StreamReader(stream);
        return leitor.ReadToEnd();
    }

    public async Task<RespostaAgente> ProcessarAsync(SessaoChat sessao, string mensagem, CancellationToken cancellationToken = default)
    {
        var cronometro = Stopwatch.StartNew();
        var chamadas = new List<ChamadaRegistrada>();
        var chamadasLlm = 0;
        var tokensEntrada = 0;
        var tokensSaida = 0;
        var tokensCache = 0;
        var corrigiu = false;
        IReadOnlyList<decimal> semOrigem = Array.Empty<decimal>();
        var estadoAntes = sessao.Estado;

        sessao.Turno++;
        sessao.UltimaMensagemUsuario = mensagem;
        sessao.Historico.Add(LlmMensagem.Usuario(mensagem));

        string? texto = null;
        LlmMensagem? correcao = null;
        var pediuReescrita = false;
        var cobrouConfirmacao = false;
        var versaoAntes = sessao.Carrinho.Versao;

        for (var iteracao = 0; iteracao < _opcoes.MaximoIteracoes; iteracao++)
        {
            var contexto = MontarContexto(sessao, correcao);
            var resposta = await _llm.CompletarAsync(contexto, DefinicoesFerramentas.Todas, cancellationToken);
            chamadasLlm++;
            tokensEntrada += resposta.TokensEntrada;
            tokensSaida += resposta.TokensSaida;
            tokensCache += resposta.TokensEmCache;

            if (resposta.Chamadas.Count > 0)
            {
                sessao.Historico.Add(LlmMensagem.Assistente(resposta.Texto, resposta.Chamadas));
                foreach (var chamada in resposta.Chamadas)
                {
                    var resultado = _executor.Executar(sessao, chamada);
                    sessao.Historico.Add(LlmMensagem.Resultado(chamada, resultado.Json));
                    sessao.SaidasDeFerramentas.Add(resultado.Json);
                    chamadas.Add(new ChamadaRegistrada(chamada.Nome, chamada.ArgumentosJson, resultado.Sucesso, resultado.Json));
                }

                continue;
            }

            var candidato = Limpar(resposta.Texto);
            if (RespostaQuebrada(candidato) && !pediuReescrita)
            {
                correcao = LlmMensagem.Sistema("Sua última resposta saiu com texto quebrado. Responda de novo em português, com frases curtas e sem reticências repetidas.");
                pediuReescrita = true;
                continue;
            }

            semOrigem = VerificadorPrecos.ValoresSemOrigem(candidato, sessao.SaidasDeFerramentas);

            if (semOrigem.Count > 0 && _opcoes.CorrigirValoresSemOrigem && !corrigiu)
            {
                correcao = LlmMensagem.Sistema(
                    $"Atenção: sua resposta citou {string.Join(", ", semOrigem.Select(Moeda.Formatar))}, valor que não veio de nenhuma ferramenta. " +
                    "Reescreva a resposta usando apenas valores retornados pelas ferramentas. Se precisar de um preço, chame a ferramenta.");
                corrigiu = true;
                continue;
            }

            var confirmacaoFalsa = AnunciaConfirmacao(candidato) && sessao.Estado == EstadoSessao.MontandoPedido;
            if (confirmacaoFalsa && !cobrouConfirmacao)
            {
                correcao = LlmMensagem.Sistema(
                    "Você disse ao cliente que o pedido foi confirmado, mas ele não foi: confirmar_pedido não foi chamado ou devolveu erro. " +
                    "Se o cliente já confirmou o resumo, chame confirmar_pedido agora. Se a ferramenta recusar, explique ao cliente o que falta, sem dizer que o pedido foi confirmado.");
                cobrouConfirmacao = true;
                continue;
            }

            texto = RespostaQuebrada(candidato) || confirmacaoFalsa ? null : candidato;
            break;
        }

        if (texto is null && cobrouConfirmacao && sessao.Estado == EstadoSessao.MontandoPedido && !sessao.Carrinho.Vazio && sessao.Carrinho.Bairro is not null)
        {
            var resumo = _executor.Executar(sessao, new ChamadaFerramenta("resumo-automatico", DefinicoesFerramentas.VerCarrinho, "{}"));
            sessao.SaidasDeFerramentas.Add(resumo.Json);
            texto = ResumoParaConfirmar(sessao.Carrinho);
        }

        texto ??= sessao.Carrinho.Versao != versaoAntes ? ResumoDoCarrinho(sessao.Carrinho) : MensagemFalha;
        if (sessao.Estado == EstadoSessao.MontandoPedido && sessao.Carrinho.TaxaEntrega is not null && !sessao.Carrinho.Vazio
            && texto.Contains(Moeda.Formatar(sessao.Carrinho.Total)))
        {
            sessao.TurnoUltimoResumo = sessao.Turno;
            sessao.VersaoCarrinhoNoResumo = sessao.Carrinho.Versao;
        }

        semOrigem = VerificadorPrecos.ValoresSemOrigem(texto, sessao.SaidasDeFerramentas);

        if (corrigiu && semOrigem.Count == 0)
        {
            sessao.Metricas.AlucinacoesCorrigidas++;
        }

        if (semOrigem.Count > 0)
        {
            sessao.Metricas.AlucinacoesNaoCorrigidas++;
        }

        sessao.Historico.Add(LlmMensagem.Assistente(texto));
        cronometro.Stop();

        var metricas = sessao.Metricas;
        metricas.Mensagens++;
        metricas.ChamadasLlm += chamadasLlm;
        metricas.TokensEntrada += tokensEntrada;
        metricas.TokensSaida += tokensSaida;
        metricas.TokensEmCache += tokensCache;
        metricas.LatenciasMs.Add(cronometro.ElapsedMilliseconds);
        metricas.UltimaAtividadeEm = _relogio.GetUtcNow();

        return new RespostaAgente(
            texto,
            chamadas,
            chamadasLlm,
            tokensEntrada,
            tokensSaida,
            tokensCache,
            cronometro.ElapsedMilliseconds,
            semOrigem,
            corrigiu && semOrigem.Count == 0,
            estadoAntes == EstadoSessao.MontandoPedido && sessao.Estado == EstadoSessao.AguardandoDadosEntrega);
    }

    public static bool RespostaQuebrada(string texto)
    {
        if (texto.Length > 1500)
        {
            return true;
        }

        var reticencias = texto.Split("...").Length - 1 + texto.Count(c => c == '…');
        if (reticencias >= 6 || texto.Contains("Oops", StringComparison.OrdinalIgnoreCase) || texto.Contains("Sorry", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return texto.Length > 40 && texto.Count(char.IsLetterOrDigit) < texto.Length * 0.45;
    }

    private static string Limpar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return MensagemFalha;
        }

        var limpo = new string(texto.Where(c => c is not ('\u200B' or '\u200C' or '\u200D' or '\u2060' or '\uFEFF')).ToArray()).Trim();
        return limpo.Length == 0 ? MensagemFalha : limpo;
    }

    public static bool AnunciaConfirmacao(string texto)
    {
        var normalizado = $" {Texto.Normalizar(texto)} ";
        string[] expressoes =
        [
            " pedido confirmado ", " pedido foi confirmado ", " pedido esta confirmado ", " confirmei o pedido ", " confirmei seu pedido ",
            " pedido fechado ", " pedido foi fechado ", " fechei o pedido ", " fechei seu pedido ", " pedido foi enviado "
        ];
        return expressoes.Any(normalizado.Contains);
    }

    private static string ResumoParaConfirmar(Carrinho carrinho)
    {
        var linhas = carrinho.Itens.Select(i => $"- {Carrinho.FormatarQuantidade(i.Quantidade, i.Unidade)} {i.Nome}: {Moeda.Formatar(i.Total)}");
        return $"Antes de fechar, confira o seu pedido:\n{string.Join('\n', linhas)}\nSubtotal: {Moeda.Formatar(carrinho.Subtotal)}\n" +
            $"Entrega ({carrinho.Bairro}): {Moeda.Formatar(carrinho.TaxaEntrega ?? 0)}\nTotal: {Moeda.Formatar(carrinho.Total)}\nPosso fechar o pedido? Responda \"sim\" para confirmar.";
    }

    private static string ResumoDoCarrinho(Carrinho carrinho)
    {
        var linhas = carrinho.Itens.Select(i => $"- {Carrinho.FormatarQuantidade(i.Quantidade, i.Unidade)} {i.Nome}: {Moeda.Formatar(i.Total)}");
        return $"Seu carrinho agora:\n{string.Join('\n', linhas)}\nSubtotal: {Moeda.Formatar(carrinho.Subtotal)}\nQuer mais alguma coisa? Quando terminar, me diga o seu bairro.";
    }

    private List<LlmMensagem> MontarContexto(SessaoChat sessao, LlmMensagem? correcao)
    {
        var mensagens = new List<LlmMensagem>
        {
            LlmMensagem.Sistema(_promptSistema),
            LlmMensagem.Sistema(ContextoDinamico(sessao))
        };

        mensagens.AddRange(JanelaDoHistorico(sessao.Historico, _opcoes.TurnosNoContexto));

        if (correcao is not null)
        {
            mensagens.Add(correcao);
        }

        return mensagens;
    }

    private string ContextoDinamico(SessaoChat sessao)
    {
        var agora = TimeZoneInfo.ConvertTime(_relogio.GetUtcNow(), FusoBrasilia());
        var estado = sessao.Estado switch
        {
            EstadoSessao.AguardandoDadosEntrega => "O pedido já foi confirmado; o cliente está preenchendo os dados de entrega na tela.",
            EstadoSessao.Finalizada => "O pedido já foi enviado para a loja.",
            _ => sessao.Carrinho.Vazio ? "O carrinho está vazio." : $"O carrinho tem {sessao.Carrinho.Itens.Count} item(ns)."
        };

        return $"Agora: {DiasDaSemana[(int)agora.DayOfWeek]}, {agora.ToString("dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture)}. {estado}";
    }

    public static IEnumerable<LlmMensagem> JanelaDoHistorico(IReadOnlyList<LlmMensagem> historico, int turnos)
    {
        var inicio = 0;
        var contagem = 0;
        for (var i = historico.Count - 1; i >= 0; i--)
        {
            if (historico[i].Papel == PapelMensagem.Usuario)
            {
                contagem++;
                inicio = i;
                if (contagem == turnos)
                {
                    break;
                }
            }
        }

        return historico.Skip(inicio);
    }

    private static TimeZoneInfo FusoBrasilia()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.CreateCustomTimeZone("BRT", TimeSpan.FromHours(-3), "BRT", "BRT");
        }
    }
}
