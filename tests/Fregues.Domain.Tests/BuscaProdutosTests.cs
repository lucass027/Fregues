namespace Fregues.Domain.Tests;

public class BuscaProdutosTests
{
    private readonly CatalogoEmMemoria _catalogo = new(Dados.Produtos());

    [Theory]
    [InlineData("arroz", "Arroz")]
    [InlineData("arros", "Arroz")]
    [InlineData("fejão", "Feijão")]
    [InlineData("macarao", "Macarrão")]
    [InlineData("pó de café", "Café")]
    [InlineData("cândida", "Água Sanitária")]
    [InlineData("agua sanitaria", "Água Sanitária")]
    [InlineData("bolacha de agua e sal", "Cream Cracker")]
    [InlineData("miojo", "Macarrão Instantâneo")]
    [InlineData("leite de caixinha", "Leite Integral")]
    [InlineData("bananas", "Banana")]
    [InlineData("sacos de arroz", "Arroz")]
    [InlineData("saco de lixo", "Saco de Lixo")]
    public void Encontra_produto_por_nome_apelido_ou_com_erro_de_digitacao(string termo, string esperado)
    {
        var resultados = _catalogo.Buscar(termo);

        Assert.NotEmpty(resultados);
        Assert.Contains(esperado, resultados[0].Produto.Nome);
    }

    [Fact]
    public void Prioriza_o_tamanho_pedido()
    {
        var resultados = _catalogo.Buscar("arroz 5 kg");

        Assert.All(resultados.Take(3), r => Assert.EndsWith("5 kg", r.Produto.Nome));
    }

    [Fact]
    public void Aceita_litros_por_extenso()
    {
        var resultados = _catalogo.Buscar("coca 2 litros");

        Assert.Equal("Refrigerante Cola Coca-Cola 2 L", resultados[0].Produto.Nome);
    }

    [Fact]
    public void Marca_especifica_nao_traz_concorrente()
    {
        var resultados = _catalogo.Buscar("nescau");

        Assert.Single(resultados);
        Assert.Equal("Nescau", resultados[0].Produto.Marca);
    }

    [Theory]
    [InlineData("picanha")]
    [InlineData("iphone")]
    [InlineData("")]
    public void Nao_inventa_produto_que_a_loja_nao_tem(string termo)
    {
        Assert.Empty(_catalogo.Buscar(termo));
    }

    [Fact]
    public void Ignora_produto_inativo()
    {
        var produtos = Dados.Produtos();
        foreach (var produto in produtos.Where(p => p.Nome.Contains("Banana")))
        {
            produto.Ativo = false;
        }

        Assert.Empty(new CatalogoEmMemoria(produtos).Buscar("banana"));
    }

    [Fact]
    public void Retorna_no_maximo_cinco_resultados()
    {
        Assert.True(_catalogo.Buscar("refri").Count <= 5);
    }

    [Theory]
    [InlineData("arroz branco camil 5 kg", "Arroz Branco Tipo 1 Camil 5 kg")]
    [InlineData("óleo de soja soya", "Óleo de Soja Soya 900 ml")]
    [InlineData("coca 2 litros", "Refrigerante Cola Coca-Cola 2 L")]
    [InlineData("cândida ypê", "Água Sanitária Ypê 1 L")]
    [InlineData("macarao espaguete renata", "Macarrão Espaguete Renata 500 g")]
    [InlineData("papel igienico neve", "Papel Higiênico Folha Dupla Neve 12 rolos")]
    [InlineData("leite condensado moça", "Leite Condensado Moça 395 g")]
    [InlineData("café 3 corações 500g", "Café Torrado e Moído 3 Corações 500 g")]
    [InlineData("açúcar cristal caravelas", "Açúcar Cristal Caravelas 2 kg")]
    public void Marca_o_unico_produto_que_cobre_todos_os_termos(string termo, string esperado)
    {
        var exatos = _catalogo.Buscar(termo).Where(r => r.CobreTodosOsTermos).ToList();

        Assert.Equal(esperado, Assert.Single(exatos).Produto.Nome);
    }

    [Fact]
    public void Termo_generico_cobre_varios_produtos()
    {
        Assert.True(_catalogo.Buscar("arroz").Count(r => r.CobreTodosOsTermos) > 1);
        Assert.True(_catalogo.Buscar("arroz camil").Count(r => r.CobreTodosOsTermos) > 1);
    }
}
