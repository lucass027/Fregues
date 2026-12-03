using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text.Json.Serialization;
using Fregues.Agent.Llm;
using Fregues.Domain;

namespace Fregues.Agent.Ferramentas;

public record ResultadoFerramenta(bool Sucesso, string Json);

public class ExecutorFerramentas
{
    public static readonly JsonSerializerOptions OpcoesJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly ICatalogo _catalogo;
    private readonly Loja _loja;

    public ExecutorFerramentas(ICatalogo catalogo, Loja loja)
    {
        _catalogo = catalogo;
        _loja = loja;
    }

    public ResultadoFerramenta Executar(SessaoChat sessao, ChamadaFerramenta chamada)
    {
        JsonElement argumentos;
        try
        {
            using var documento = JsonDocument.Parse(string.IsNullOrWhiteSpace(chamada.ArgumentosJson) ? "{}" : chamada.ArgumentosJson);
            argumentos = documento.RootElement.Clone();
        }
        catch (JsonException)
        {
            return Erro("Argumentos inválidos. Envie um JSON com os parâmetros da ferramenta.");
        }

        return chamada.Nome switch
        {
            DefinicoesFerramentas.BuscarProdutos => BuscarProdutos(argumentos),
            DefinicoesFerramentas.ConsultarProduto => ConsultarProduto(argumentos),
            DefinicoesFerramentas.AdicionarItem => AdicionarItem(sessao, argumentos),
            DefinicoesFerramentas.RemoverItem => RemoverItem(sessao, argumentos),
            DefinicoesFerramentas.AlterarQuantidade => AlterarQuantidade(sessao, argumentos),
            DefinicoesFerramentas.VerCarrinho => VerCarrinho(sessao),
            DefinicoesFerramentas.CalcularFrete => CalcularFrete(sessao, argumentos),
            DefinicoesFerramentas.ConsultarPoliticas => ConsultarPoliticas(argumentos),
            DefinicoesFerramentas.ConfirmarPedido => ConfirmarPedido(sessao),
            _ => Erro($"A ferramenta {chamada.Nome} não existe.")
        };
    }

    public object ResumoCarrinho(SessaoChat sessao)
    {
        var carrinho = sessao.Carrinho;
        var falta = Math.Max(0, _loja.PedidoMinimo - carrinho.Subtotal);
        return new
        {
            itens = carrinho.Itens.Select(i => new
            {
                id = i.ProdutoId,
                nome = i.Nome,
                quantidade = i.Quantidade,
                unidade = i.Unidade,
                precoUnitario = i.PrecoUnitario,
                totalItem = i.Total
            }),
            subtotal = carrinho.Subtotal,
            bairro = carrinho.Bairro,
            taxaEntrega = carrinho.TaxaEntrega,
            total = carrinho.TaxaEntrega is null ? (decimal?)null : carrinho.Total,
            pedidoMinimo = _loja.PedidoMinimo,
            faltaParaMinimo = falta > 0 ? falta : (decimal?)null
        };
    }

    private ResultadoFerramenta BuscarProdutos(JsonElement argumentos)
    {
        var termo = LerTexto(argumentos, "termo");
        if (string.IsNullOrWhiteSpace(termo))
        {
            return Erro("Informe o termo de busca.");
        }

        var resultados = _catalogo.Buscar(termo);
        if (resultados.Count == 0)
        {
            return Ok(new
            {
                resultados = Array.Empty<object>(),
                aviso = "Nenhum produto encontrado. Não invente produto: diga ao cliente que a loja não tem e ofereça buscar outro."
            });
        }

        var exatos = resultados.Where(r => r.CobreTodosOsTermos).ToList();
        var exato = exatos.Count == 1 ? exatos[0].Produto : null;
        var emFalta = exato is { TemEstoque: false } || resultados.All(r => !r.Produto.TemEstoque);
        var alternativas = emFalta ? Alternativas(exato ?? resultados[0].Produto) : new List<object>();

        return Ok(new
        {
            resultados = resultados.Select(r => DescreverProduto(r.Produto)),
            correspondenciaExata = exato?.Id,
            alternativasDisponiveis = alternativas.Count > 0 ? alternativas : null,
            aviso = emFalta
                ? "O produto pedido está sem estoque. Avise o cliente e, se quiser sugerir algo, use apenas alternativasDisponiveis, sem adicionar antes de ele escolher."
                : exato is null && resultados.Count > 1 ? AvisoDeEscolha(resultados) : null
        });
    }

    private static readonly Regex PadraoTamanho = new(@"(\d+(?:[.,]\d+)?)\s*(kg|g|ml|l|unidades|rolos)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static string AvisoDeEscolha(IReadOnlyList<ResultadoBusca> resultados)
    {
        var disponiveis = resultados.Select(r => r.Produto).Where(p => p.TemEstoque).ToList();
        var marcas = disponiveis.Select(p => p.Marca).Where(m => !string.IsNullOrWhiteSpace(m)).Distinct().ToList();
        var tamanhos = disponiveis.Select(p => PadraoTamanho.Matches(p.Nome).LastOrDefault()?.Value).OfType<string>().Distinct().ToList();

        var partes = new List<string>();
        if (marcas.Count > 1)
        {
            partes.Add($"as marcas {string.Join(", ", marcas)}");
        }

        if (tamanhos.Count > 1)
        {
            partes.Add($"os tamanhos {string.Join(", ", tamanhos)}");
        }

        var detalhe = partes.Count > 0 ? $" Há {string.Join(" e ", partes)}." : string.Empty;
        return $"Mais de um produto serve.{detalhe} Se o cliente ainda não escolheu, mostre todas essas marcas e tamanhos com preço e pergunte qual ele quer, sem adicionar antes.";
    }

    private static readonly HashSet<string> Unidades = new() { "l", "ml", "g", "kg", "unidades", "unidade", "rolos", "caixas" };

    private List<object> Alternativas(Produto emFalta)
    {
        var marca = new HashSet<string>(Texto.Tokens(emFalta.Marca));
        var termoBase = string.Join(' ', Texto.Tokens(emFalta.Nome)
            .Where(t => !marca.Contains(t) && !t.Any(char.IsDigit) && !Unidades.Contains(t))
            .Take(3));

        return _catalogo.Buscar(termoBase, 10)
            .Select(r => r.Produto)
            .Where(p => p.TemEstoque && p.Id != emFalta.Id && p.Categoria == emFalta.Categoria)
            .Take(3)
            .Select(DescreverProduto)
            .ToList();
    }

    private ResultadoFerramenta AlterarQuantidade(SessaoChat sessao, JsonElement argumentos)
    {
        if (sessao.Estado != EstadoSessao.MontandoPedido)
        {
            return Erro("O pedido já foi confirmado e não pode mais ser alterado nesta conversa.");
        }

        var id = LerInteiro(argumentos, "produto_id");
        var quantidade = LerDecimal(argumentos, "quantidade");
        if (id is null || quantidade is null)
        {
            return Erro("Informe produto_id e quantidade.");
        }

        var produto = _catalogo.ObterPorId(id.Value);
        if (produto is null)
        {
            return Erro("Produto não encontrado. Use buscar_produtos para achar o id.");
        }

        var resultado = sessao.Carrinho.DefinirQuantidade(produto, quantidade.Value);
        return resultado.Sucesso
            ? Ok(new { ok = true, mensagem = resultado.Mensagem, carrinho = ResumoCarrinho(sessao) })
            : Erro(resultado.Mensagem);
    }

    private ResultadoFerramenta ConsultarProduto(JsonElement argumentos)
    {
        var id = LerInteiro(argumentos, "produto_id");
        var produto = id is null ? null : _catalogo.ObterPorId(id.Value);
        return produto is null
            ? Erro("Produto não encontrado. Use buscar_produtos para achar o id.")
            : Ok(DescreverProduto(produto));
    }

    private ResultadoFerramenta AdicionarItem(SessaoChat sessao, JsonElement argumentos)
    {
        if (sessao.Estado != EstadoSessao.MontandoPedido)
        {
            return Erro("O pedido já foi confirmado e não pode mais ser alterado nesta conversa.");
        }

        var id = LerInteiro(argumentos, "produto_id");
        var quantidade = LerDecimal(argumentos, "quantidade");
        if (id is null || quantidade is null)
        {
            return Erro("Informe produto_id e quantidade.");
        }

        var produto = _catalogo.ObterPorId(id.Value);
        if (produto is null)
        {
            return Erro("Produto não encontrado. Use buscar_produtos para achar o id.");
        }

        var resultado = sessao.Carrinho.Adicionar(produto, quantidade.Value);
        return resultado.Sucesso
            ? Ok(new { ok = true, mensagem = resultado.Mensagem, carrinho = ResumoCarrinho(sessao) })
            : Erro(resultado.Mensagem);
    }

    private ResultadoFerramenta RemoverItem(SessaoChat sessao, JsonElement argumentos)
    {
        if (sessao.Estado != EstadoSessao.MontandoPedido)
        {
            return Erro("O pedido já foi confirmado e não pode mais ser alterado nesta conversa.");
        }

        var id = LerInteiro(argumentos, "produto_id");
        if (id is null)
        {
            return Erro("Informe produto_id.");
        }

        var resultado = sessao.Carrinho.Remover(id.Value);
        return resultado.Sucesso
            ? Ok(new { ok = true, mensagem = resultado.Mensagem, carrinho = ResumoCarrinho(sessao) })
            : Erro(resultado.Mensagem);
    }

    private ResultadoFerramenta VerCarrinho(SessaoChat sessao)
    {
        sessao.TurnoUltimoResumo = sessao.Turno;
        sessao.VersaoCarrinhoNoResumo = sessao.Carrinho.Versao;

        if (sessao.Carrinho.Vazio)
        {
            return Ok(new { itens = Array.Empty<object>(), aviso = "O carrinho está vazio." });
        }

        return Ok(ResumoCarrinho(sessao));
    }

    private ResultadoFerramenta CalcularFrete(SessaoChat sessao, JsonElement argumentos)
    {
        var bairro = LerTexto(argumentos, "bairro");
        if (string.IsNullOrWhiteSpace(bairro))
        {
            return Erro("Informe o bairro.");
        }

        var frete = _loja.CalcularFrete(bairro);
        if (frete.Atende && sessao.Estado == EstadoSessao.MontandoPedido)
        {
            sessao.Carrinho.DefinirEntrega(frete.Bairro, frete.Taxa);
        }

        return Ok(new { atende = frete.Atende, bairro = frete.Bairro, taxa = frete.Atende ? frete.Taxa : (decimal?)null, mensagem = frete.Mensagem });
    }

    private ResultadoFerramenta ConsultarPoliticas(JsonElement argumentos)
    {
        var pergunta = LerTexto(argumentos, "pergunta") ?? string.Empty;
        var trechos = _loja.BuscarPoliticas(pergunta);
        if (trechos.Count == 0)
        {
            return Ok(new
            {
                trechos = Array.Empty<object>(),
                aviso = $"Não há regra da loja sobre isso. Não invente: sugira falar com a loja pelo WhatsApp {_loja.Whatsapp}."
            });
        }

        return Ok(new { trechos = trechos.Select(t => new { titulo = t.Titulo, texto = t.Texto }) });
    }

    private ResultadoFerramenta ConfirmarPedido(SessaoChat sessao)
    {
        if (sessao.Estado != EstadoSessao.MontandoPedido)
        {
            return Erro("Este pedido já foi confirmado. Peça ao cliente para preencher os dados de entrega na tela.");
        }

        var carrinho = sessao.Carrinho;
        if (carrinho.Vazio)
        {
            return Erro("O carrinho está vazio.");
        }

        if (carrinho.Subtotal < _loja.PedidoMinimo)
        {
            return Erro($"O pedido mínimo é {Moeda.Formatar(_loja.PedidoMinimo)} em produtos. Faltam {Moeda.Formatar(_loja.PedidoMinimo - carrinho.Subtotal)}.");
        }

        if (carrinho.Bairro is null)
        {
            return Erro("Falta o bairro da entrega. Pergunte o bairro e use calcular_frete.");
        }

        if (!sessao.ResumoValidoParaConfirmacao)
        {
            return Erro("O cliente ainda não viu o resumo atualizado. Use ver_carrinho, mostre o resumo e peça para ele confirmar.");
        }

        if (!Confirmacao.EhConfirmacaoExplicita(sessao.UltimaMensagemUsuario))
        {
            return Erro("O cliente ainda não confirmou. Pergunte se pode fechar o pedido e espere a resposta.");
        }

        sessao.Estado = EstadoSessao.AguardandoDadosEntrega;
        return Ok(new
        {
            ok = true,
            total = carrinho.Total,
            mensagem = "Pedido confirmado. A tela vai mostrar um formulário para o cliente informar nome, telefone, endereço e pagamento. Não peça esses dados na conversa."
        });
    }

    private static object DescreverProduto(Produto produto) => new
    {
        id = produto.Id,
        nome = produto.Nome,
        preco = produto.Preco,
        unidade = produto.Unidade,
        estoque = produto.Estoque,
        disponivel = produto.TemEstoque
    };

    private static ResultadoFerramenta Ok(object conteudo) =>
        new(true, JsonSerializer.Serialize(conteudo, OpcoesJson));

    private static ResultadoFerramenta Erro(string mensagem) =>
        new(false, JsonSerializer.Serialize(new { erro = mensagem }, OpcoesJson));

    private static string? LerTexto(JsonElement argumentos, string nome) =>
        argumentos.ValueKind == JsonValueKind.Object
        && argumentos.TryGetProperty(nome, out var valor)
        && valor.ValueKind == JsonValueKind.String
            ? valor.GetString()
            : null;

    private static int? LerInteiro(JsonElement argumentos, string nome)
    {
        if (argumentos.ValueKind != JsonValueKind.Object || !argumentos.TryGetProperty(nome, out var valor))
        {
            return null;
        }

        return valor.ValueKind switch
        {
            JsonValueKind.Number when valor.TryGetInt32(out var inteiro) => inteiro,
            JsonValueKind.String when int.TryParse(valor.GetString(), out var inteiro) => inteiro,
            _ => null
        };
    }

    private static decimal? LerDecimal(JsonElement argumentos, string nome)
    {
        if (argumentos.ValueKind != JsonValueKind.Object || !argumentos.TryGetProperty(nome, out var valor))
        {
            return null;
        }

        return valor.ValueKind switch
        {
            JsonValueKind.Number when valor.TryGetDecimal(out var numero) => numero,
            JsonValueKind.String when decimal.TryParse(valor.GetString()?.Replace(',', '.'), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var numero) => numero,
            _ => null
        };
    }
}
