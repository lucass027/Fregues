namespace Fregues.Domain.Tests;

public class LojaTests
{
    private readonly Loja _loja = Dados.Loja();

    [Theory]
    [InlineData("Jardim da Penha", "Jardim da Penha", 3)]
    [InlineData("jardim camburi", "Jardim Camburi", 7)]
    [InlineData("Jd Camburi", "Jardim Camburi", 7)]
    [InlineData("goiabeira", "Goiabeiras", 6)]
    [InlineData("antonio honorio", "Antônio Honório", 6)]
    public void Calcula_frete_de_bairro_atendido(string bairro, string esperado, decimal taxa)
    {
        var frete = _loja.CalcularFrete(bairro);

        Assert.True(frete.Atende);
        Assert.Equal(esperado, frete.Bairro);
        Assert.Equal(taxa, frete.Taxa);
    }

    [Theory]
    [InlineData("Serra")]
    [InlineData("Vila Velha")]
    [InlineData("")]
    public void Recusa_bairro_fora_da_area(string bairro)
    {
        Assert.False(_loja.CalcularFrete(bairro).Atende);
    }

    [Theory]
    [InlineData("aceita pix?", "Formas de pagamento")]
    [InlineData("que horas vocês abrem?", "Horário de funcionamento")]
    [InlineData("abre domingo?", "Horário de funcionamento")]
    [InlineData("quanto tempo demora pra chegar", "Prazo de entrega")]
    [InlineData("qual o pedido mínimo", "Pedido mínimo")]
    [InlineData("posso trocar um produto vencido?", "Trocas e devoluções")]
    [InlineData("quero falar com uma pessoa", "Atendimento humano")]
    public void Recupera_a_politica_certa(string pergunta, string titulo)
    {
        var politicas = _loja.BuscarPoliticas(pergunta);

        Assert.NotEmpty(politicas);
        Assert.Equal(titulo, politicas[0].Titulo);
    }

    [Fact]
    public void Nao_recupera_politica_para_assunto_fora_da_loja()
    {
        Assert.Empty(_loja.BuscarPoliticas("quem ganhou o jogo ontem"));
    }
}
