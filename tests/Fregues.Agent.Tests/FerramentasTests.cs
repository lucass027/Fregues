using System.Text.Json;
using Fregues.Agent.Ferramentas;
using Fregues.Agent.Llm;

namespace Fregues.Agent.Tests;

public class FerramentasTests
{
    private readonly CatalogoEmMemoria _catalogo = Apoio.Catalogo();

    private JsonElement Executar(SessaoChat sessao, string nome, object argumentos)
    {
        var executor = new ExecutorFerramentas(_catalogo, Apoio.Loja());
        var resultado = executor.Executar(sessao, new ChamadaFerramenta("c1", nome, JsonSerializer.Serialize(argumentos)));
        return JsonDocument.Parse(resultado.Json).RootElement;
    }

    [Fact]
    public void Busca_com_marca_e_tamanho_devolve_correspondencia_exata()
    {
        var raiz = Executar(Apoio.Sessao(), DefinicoesFerramentas.BuscarProdutos, new { termo = "arroz branco camil 5 kg" });

        var esperado = _catalogo.Buscar("arroz branco camil 5 kg").First(r => r.Produto.Nome == "Arroz Branco Tipo 1 Camil 5 kg").Produto;
        Assert.Equal(esperado.Id, raiz.GetProperty("correspondenciaExata").GetInt32());
    }

    [Fact]
    public void Busca_generica_nao_escolhe_pelo_cliente()
    {
        var raiz = Executar(Apoio.Sessao(), DefinicoesFerramentas.BuscarProdutos, new { termo = "arroz camil" });

        Assert.False(raiz.TryGetProperty("correspondenciaExata", out var exata) && exata.ValueKind != JsonValueKind.Null);
        Assert.True(raiz.GetProperty("resultados").GetArrayLength() > 1);
    }

    [Fact]
    public void Produto_sem_estoque_traz_alternativas_disponiveis_da_mesma_categoria()
    {
        var raiz = Executar(Apoio.Sessao(), DefinicoesFerramentas.BuscarProdutos, new { termo = "óleo de soja liza 900 ml" });

        var alternativas = raiz.GetProperty("alternativasDisponiveis").EnumerateArray().ToList();
        Assert.NotEmpty(alternativas);
        Assert.All(alternativas, a =>
        {
            var produto = _catalogo.ObterPorId(a.GetProperty("id").GetInt32())!;
            Assert.True(produto.TemEstoque);
            Assert.DoesNotContain("Liza", produto.Nome);
        });
        Assert.Contains("sem estoque", raiz.GetProperty("aviso").GetString());
    }

    [Fact]
    public void Alterar_quantidade_define_o_total_do_item()
    {
        var sessao = Apoio.Sessao();
        var arroz = Apoio.PrimeiroComEstoque(_catalogo, "arroz branco camil 5 kg");
        Executar(sessao, DefinicoesFerramentas.AdicionarItem, new { produto_id = arroz.Id, quantidade = 2 });

        var raiz = Executar(sessao, DefinicoesFerramentas.AlterarQuantidade, new { produto_id = arroz.Id, quantidade = 3 });

        Assert.True(raiz.GetProperty("ok").GetBoolean());
        Assert.Equal(3, sessao.Carrinho.Itens.Single().Quantidade);
    }

    [Fact]
    public void Busca_ambigua_lista_as_marcas_e_os_tamanhos_para_o_cliente_escolher()
    {
        var raiz = Executar(Apoio.Sessao(), DefinicoesFerramentas.BuscarProdutos, new { termo = "sacos de arroz" });

        var aviso = raiz.GetProperty("aviso").GetString()!;
        Assert.Contains("1 kg", aviso);
        Assert.Contains("5 kg", aviso);
        Assert.Contains("Camil", aviso);
        Assert.Contains("Tio João", aviso);
    }
}
