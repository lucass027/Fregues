namespace Fregues.Domain.Tests;

public class TextoTests
{
    [Theory]
    [InlineData("Cândida AÇÃO", "candida acao")]
    [InlineData("Pão-de-açúcar, 5,5 kg!", "pao de acucar 5,5 kg")]
    [InlineData("  feijão   ", "feijao")]
    public void Normaliza_sem_acentos_e_sem_pontuacao(string entrada, string esperado)
    {
        Assert.Equal(esperado, Texto.Normalizar(entrada));
    }
}

public class ConfirmacaoTests
{
    [Theory]
    [InlineData("confirmo")]
    [InlineData("Sim, pode fechar")]
    [InlineData("pode confirmar o pedido")]
    [InlineData("isso mesmo")]
    [InlineData("ok")]
    [InlineData("sim, não quero mais nada")]
    [InlineData("pode fechar, não falta nada")]
    public void Reconhece_confirmacao_explicita(string mensagem)
    {
        Assert.True(Confirmacao.EhConfirmacaoExplicita(mensagem));
    }

    [Theory]
    [InlineData("não, espera")]
    [InlineData("quero mais um arroz")]
    [InlineData("esqueci o feijão")]
    [InlineData("quanto deu?")]
    [InlineData("não quero mais nada")]
    [InlineData("sim, mas falta o leite")]
    [InlineData("")]
    public void Nao_confunde_outras_mensagens_com_confirmacao(string mensagem)
    {
        Assert.False(Confirmacao.EhConfirmacaoExplicita(mensagem));
    }
}

public class VerificadorPrecosTests
{
    [Fact]
    public void Extrai_valores_em_reais()
    {
        var valores = VerificadorPrecos.ExtrairValores("Arroz por R$ 7,49 e o total ficou R$1.234,50.");

        Assert.Equal(new[] { 7.49m, 1234.50m }, valores);
    }

    [Fact]
    public void Aceita_valor_que_veio_de_ferramenta()
    {
        var saidas = new[] { """{"resultados":[{"id":1,"nome":"Arroz","preco":7.49}]}""" };

        Assert.Empty(VerificadorPrecos.ValoresSemOrigem("O arroz custa R$ 7,49.", saidas));
    }

    [Fact]
    public void Detecta_valor_inventado()
    {
        var saidas = new[] { """{"resultados":[{"id":1,"nome":"Arroz","preco":7.49}]}""" };

        var semOrigem = VerificadorPrecos.ValoresSemOrigem("O arroz custa R$ 6,99.", saidas);

        Assert.Equal(new[] { 6.99m }, semOrigem);
    }

    [Fact]
    public void Id_e_estoque_nao_contam_como_preco()
    {
        var saidas = new[] { """{"id":12,"nome":"Óleo","preco":7.99,"estoque":30}""" };

        Assert.Equal(new[] { 30m }, VerificadorPrecos.ValoresSemOrigem("Óleo por R$ 30,00", saidas));
    }

    [Fact]
    public void Aceita_valor_citado_em_texto_de_politica()
    {
        var saidas = new[] { """{"trechos":[{"titulo":"Pedido mínimo","texto":"O valor mínimo é de R$ 20,00."}]}""" };

        Assert.Empty(VerificadorPrecos.ValoresSemOrigem("O pedido mínimo é R$ 20,00.", saidas));
    }
}

public class PedidoTests
{
    [Fact]
    public void Cria_pedido_com_totais_do_carrinho()
    {
        var carrinho = new Carrinho();
        carrinho.Adicionar(Dados.Produto(preco: 12.5m, estoque: 10), 2);
        var frete = new ResultadoFrete(true, "Jardim da Penha", 3m, "ok");
        var dados = new DadosEntrega("Maria", "(27) 99999-0000", "Rua A, 10", "Jardim da Penha", FormaPagamento.Dinheiro, 50m, null);

        var pedido = Pedido.Criar(Guid.NewGuid(), carrinho, frete, dados, DateTimeOffset.UtcNow);

        Assert.Equal(25m, pedido.Subtotal);
        Assert.Equal(28m, pedido.Total);
        Assert.Equal(50m, pedido.TrocoPara);
        Assert.Single(pedido.Itens);
    }

    [Fact]
    public void Troco_so_vale_para_dinheiro()
    {
        var carrinho = new Carrinho();
        carrinho.Adicionar(Dados.Produto(), 1);
        var dados = new DadosEntrega("Maria", "27999990000", "Rua A, 10", "Jardim da Penha", FormaPagamento.Pix, 50m, null);

        var pedido = Pedido.Criar(Guid.NewGuid(), carrinho, new ResultadoFrete(true, "Jardim da Penha", 3m, "ok"), dados, DateTimeOffset.UtcNow);

        Assert.Null(pedido.TrocoPara);
    }

    [Fact]
    public void Valida_dados_de_entrega()
    {
        var erros = new DadosEntrega("", "123", "", "", FormaPagamento.Pix, null, null).Validar();

        Assert.Equal(4, erros.Count);
    }

    [Fact]
    public void Aceita_dados_de_entrega_completos()
    {
        var erros = new DadosEntrega("José", "(27) 3333-4444", "Rua das Flores, 25", "Jardim da Penha", FormaPagamento.Cartao, null, "Portão azul").Validar();

        Assert.Empty(erros);
    }
}
