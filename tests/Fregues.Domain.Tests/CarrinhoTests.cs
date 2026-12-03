namespace Fregues.Domain.Tests;

public class CarrinhoTests
{
    [Fact]
    public void Soma_quantidade_do_mesmo_produto_e_calcula_subtotal()
    {
        var carrinho = new Carrinho();
        var produto = Dados.Produto(preco: 7.49m, estoque: 20);

        carrinho.Adicionar(produto, 2);
        carrinho.Adicionar(produto, 1);

        var item = Assert.Single(carrinho.Itens);
        Assert.Equal(3, item.Quantidade);
        Assert.Equal(22.47m, carrinho.Subtotal);
    }

    [Fact]
    public void Recusa_quantidade_maior_que_o_estoque()
    {
        var carrinho = new Carrinho();
        var produto = Dados.Produto(estoque: 2);

        var resultado = carrinho.Adicionar(produto, 3);

        Assert.False(resultado.Sucesso);
        Assert.Contains("Só há 2", resultado.Mensagem);
        Assert.True(carrinho.Vazio);
    }

    [Fact]
    public void Recusa_produto_sem_estoque()
    {
        var resultado = new Carrinho().Adicionar(Dados.Produto(estoque: 0), 1);

        Assert.False(resultado.Sucesso);
        Assert.Contains("sem estoque", resultado.Mensagem);
    }

    [Fact]
    public void Respeita_limite_por_item()
    {
        var resultado = new Carrinho().Adicionar(Dados.Produto(estoque: 500), 31);

        Assert.False(resultado.Sucesso);
        Assert.Contains("limite", resultado.Mensagem);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.5)]
    public void Recusa_quantidade_invalida_para_produto_por_unidade(decimal quantidade)
    {
        var resultado = new Carrinho().Adicionar(Dados.Produto(), quantidade);

        Assert.False(resultado.Sucesso);
    }

    [Fact]
    public void Produto_por_quilo_aceita_multiplos_de_250_gramas()
    {
        var carrinho = new Carrinho();
        var banana = Dados.Produto(preco: 6.99m, estoque: 20, unidade: "kg");

        Assert.True(carrinho.Adicionar(banana, 1.5m).Sucesso);
        Assert.False(carrinho.Adicionar(banana, 0.3m).Sucesso);
        Assert.Equal(10.49m, carrinho.Subtotal);
    }

    [Fact]
    public void Total_inclui_taxa_de_entrega()
    {
        var carrinho = new Carrinho();
        carrinho.Adicionar(Dados.Produto(preco: 10m), 2);

        carrinho.DefinirEntrega("Jardim da Penha", 3m);

        Assert.Equal(23m, carrinho.Total);
    }

    [Fact]
    public void Remove_item_e_muda_a_versao()
    {
        var carrinho = new Carrinho();
        carrinho.Adicionar(Dados.Produto(id: 5), 1);
        var versao = carrinho.Versao;

        var resultado = carrinho.Remover(5);

        Assert.True(resultado.Sucesso);
        Assert.True(carrinho.Vazio);
        Assert.True(carrinho.Versao > versao);
        Assert.False(carrinho.Remover(5).Sucesso);
    }

    [Fact]
    public void Preco_do_item_vem_do_produto()
    {
        var carrinho = new Carrinho();
        carrinho.Adicionar(Dados.Produto(preco: 4.99m), 1);

        Assert.Equal(4.99m, carrinho.Itens[0].PrecoUnitario);
    }

    [Fact]
    public void Define_a_quantidade_total_de_um_item()
    {
        var carrinho = new Carrinho();
        var produto = Dados.Produto(preco: 5m, estoque: 20);
        carrinho.Adicionar(produto, 2);

        var resultado = carrinho.DefinirQuantidade(produto, 5);

        Assert.True(resultado.Sucesso);
        Assert.Equal(5, Assert.Single(carrinho.Itens).Quantidade);
    }

    [Fact]
    public void Quantidade_zero_remove_o_item()
    {
        var carrinho = new Carrinho();
        var produto = Dados.Produto(estoque: 20);
        carrinho.Adicionar(produto, 2);

        carrinho.DefinirQuantidade(produto, 0);

        Assert.True(carrinho.Vazio);
    }

    [Fact]
    public void Definir_quantidade_respeita_o_estoque()
    {
        var carrinho = new Carrinho();
        var produto = Dados.Produto(estoque: 3);
        carrinho.Adicionar(produto, 1);

        var resultado = carrinho.DefinirQuantidade(produto, 4);

        Assert.False(resultado.Sucesso);
        Assert.Equal(1, Assert.Single(carrinho.Itens).Quantidade);
    }
}
