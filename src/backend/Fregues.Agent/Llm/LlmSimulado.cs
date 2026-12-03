using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Fregues.Agent.Ferramentas;
using Fregues.Domain;

namespace Fregues.Agent.Llm;

public partial class LlmSimulado : ILlmClient
{
    private static readonly Dictionary<string, decimal> NumerosPorExtenso = new()
    {
        ["um"] = 1, ["uma"] = 1, ["dois"] = 2, ["duas"] = 2, ["tres"] = 3, ["quatro"] = 4, ["cinco"] = 5,
        ["seis"] = 6, ["sete"] = 7, ["oito"] = 8, ["nove"] = 9, ["dez"] = 10
    };

    private static readonly string[] PalavrasDePolitica =
    {
        "horario", "abre", "abrem", "fecha", "pix", "cartao", "pagamento", "pagar", "troco", "entrega", "entregam",
        "demora", "minimo", "trocar", "troca", "whatsapp", "pessoa", "atendente", "aceita", "aceitam"
    };

    private int _contador;

    public string Modelo => "simulado";

    [GeneratedRegex(@"\d+(?:[.,]\d+)?")]
    private static partial Regex Numero();

    public Task<LlmResposta> CompletarAsync(IReadOnlyList<LlmMensagem> mensagens, IReadOnlyList<DefinicaoFerramenta> ferramentas, CancellationToken cancellationToken = default)
    {
        var ultima = mensagens[^1];
        var ultimaDoUsuario = mensagens.LastOrDefault(m => m.Papel == PapelMensagem.Usuario)?.Conteudo ?? string.Empty;

        var resposta = ultima.Papel == PapelMensagem.Ferramenta
            ? ResponderAFerramenta(ultima, ultimaDoUsuario)
            : ResponderAoUsuario(ultimaDoUsuario);

        return Task.FromResult(resposta);
    }

    private LlmResposta ResponderAoUsuario(string mensagem)
    {
        var normalizada = Texto.Normalizar(mensagem);

        if (Confirmacao.EhConfirmacaoExplicita(mensagem))
        {
            return Chamar(DefinicoesFerramentas.ConfirmarPedido, new { });
        }

        var bairro = ExtrairBairro(normalizada);
        if (bairro is not null)
        {
            return Chamar(DefinicoesFerramentas.CalcularFrete, new { bairro });
        }

        if (normalizada.Contains("carrinho") || normalizada.Contains("resumo") || normalizada.Contains("fechar"))
        {
            return Chamar(DefinicoesFerramentas.VerCarrinho, new { });
        }

        var tokens = normalizada.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Any(t => PalavrasDePolitica.Contains(t)))
        {
            return Chamar(DefinicoesFerramentas.ConsultarPoliticas, new { pergunta = mensagem });
        }

        var semPedido = tokens.Where(t => t is not ("quero" or "me" or "manda" or "queria" or "de")).ToList();
        var indiceQuantidade = semPedido.FindIndex(t => NumerosPorExtenso.ContainsKey(t) || t.All(c => char.IsDigit(c) || c == ','));
        if (indiceQuantidade == 0)
        {
            semPedido.RemoveAt(0);
        }

        var termo = string.Join(' ', semPedido);
        if (termo.Length == 0)
        {
            return Responder("Me diga o que você gostaria de comprar.");
        }

        return Chamar(DefinicoesFerramentas.BuscarProdutos, new { termo });
    }

    private LlmResposta ResponderAFerramenta(LlmMensagem resultado, string ultimaDoUsuario)
    {
        using var documento = JsonDocument.Parse(resultado.Conteudo ?? "{}");
        var raiz = documento.RootElement;

        if (raiz.TryGetProperty("erro", out var erro))
        {
            return Responder(erro.GetString() ?? AgenteFregues.MensagemFalha);
        }

        switch (resultado.NomeFerramenta)
        {
            case DefinicoesFerramentas.BuscarProdutos:
                var resultados = raiz.GetProperty("resultados");
                var disponivel = resultados.EnumerateArray().FirstOrDefault(r => r.GetProperty("disponivel").GetBoolean());
                if (disponivel.ValueKind == JsonValueKind.Undefined)
                {
                    return Responder("Desculpe, não encontrei esse produto disponível na loja. Quer procurar outro?");
                }

                return Chamar(DefinicoesFerramentas.AdicionarItem, new
                {
                    produto_id = disponivel.GetProperty("id").GetInt32(),
                    quantidade = ExtrairQuantidade(ultimaDoUsuario)
                });
            case DefinicoesFerramentas.AdicionarItem:
            case DefinicoesFerramentas.RemoverItem:
            case DefinicoesFerramentas.CalcularFrete:
                return Chamar(DefinicoesFerramentas.VerCarrinho, new { });
            case DefinicoesFerramentas.VerCarrinho:
                return Responder(DescreverCarrinho(raiz));
            case DefinicoesFerramentas.ConfirmarPedido:
                return Responder("Pedido confirmado! Agora preencha seus dados de entrega na tela.");
            case DefinicoesFerramentas.ConsultarPoliticas:
                var trechos = raiz.GetProperty("trechos");
                return trechos.GetArrayLength() == 0
                    ? Responder("Não tenho essa informação. Fale com a loja pelo WhatsApp.")
                    : Responder(trechos[0].GetProperty("texto").GetString() ?? string.Empty);
            default:
                return Responder(AgenteFregues.MensagemFalha);
        }
    }

    private static string DescreverCarrinho(JsonElement carrinho)
    {
        if (!carrinho.TryGetProperty("subtotal", out var subtotal))
        {
            return "Seu carrinho está vazio. O que você gostaria de comprar?";
        }

        var sb = new StringBuilder("Seu pedido até agora:\n");
        foreach (var item in carrinho.GetProperty("itens").EnumerateArray())
        {
            sb.Append("- ")
                .Append(item.GetProperty("quantidade").GetDecimal().ToString("0.##", Moeda.FormatoBrasileiro))
                .Append(" x ")
                .Append(item.GetProperty("nome").GetString())
                .Append(": ")
                .Append(Moeda.Formatar(item.GetProperty("totalItem").GetDecimal()))
                .Append('\n');
        }

        sb.Append("Subtotal: ").Append(Moeda.Formatar(subtotal.GetDecimal())).Append('\n');

        if (carrinho.TryGetProperty("taxaEntrega", out var taxa) && carrinho.TryGetProperty("total", out var total))
        {
            sb.Append("Entrega: ").Append(Moeda.Formatar(taxa.GetDecimal())).Append('\n');
            sb.Append("Total: ").Append(Moeda.Formatar(total.GetDecimal())).Append('\n');
            sb.Append("Posso fechar o pedido?");
        }
        else
        {
            sb.Append("Quer mais alguma coisa? Quando terminar, me diga o seu bairro.");
        }

        return sb.ToString();
    }

    private static decimal ExtrairQuantidade(string mensagem)
    {
        var normalizada = Texto.Normalizar(mensagem);
        if (normalizada.Contains("meia duzia"))
        {
            return 6;
        }

        if (normalizada.Contains("meio quilo") || normalizada.Contains("meio kg"))
        {
            return 0.5m;
        }

        var numero = Numero().Match(normalizada);
        if (numero.Success && decimal.TryParse(numero.Value.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var valor) && valor > 0 && valor <= 30)
        {
            return valor;
        }

        foreach (var token in normalizada.Split(' '))
        {
            if (NumerosPorExtenso.TryGetValue(token, out var porExtenso))
            {
                return porExtenso;
            }
        }

        return 1;
    }

    private static string? ExtrairBairro(string normalizada)
    {
        foreach (var marcador in new[] { "moro em ", "moro no ", "moro na ", "bairro ", "entrega em ", "entrega no ", "entrega na " })
        {
            var indice = normalizada.IndexOf(marcador, StringComparison.Ordinal);
            if (indice >= 0)
            {
                var bairro = normalizada[(indice + marcador.Length)..].Trim();
                return bairro.Length > 0 ? bairro : null;
            }
        }

        return null;
    }

    private LlmResposta Chamar(string ferramenta, object argumentos)
    {
        _contador++;
        var chamada = new ChamadaFerramenta($"sim_{_contador}", ferramenta, JsonSerializer.Serialize(argumentos));
        return new LlmResposta(null, new[] { chamada }, 0, 0);
    }

    private static LlmResposta Responder(string texto) => new(texto, Array.Empty<ChamadaFerramenta>(), 0, 0);
}
