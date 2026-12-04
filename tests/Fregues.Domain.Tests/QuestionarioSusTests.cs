namespace Fregues.Domain.Tests;

public class QuestionarioSusTests
{
    [Theory]
    [InlineData(new[] { 3, 3, 3, 3, 3, 3, 3, 3, 3, 3 }, 50)]
    [InlineData(new[] { 5, 1, 5, 1, 5, 1, 5, 1, 5, 1 }, 100)]
    [InlineData(new[] { 1, 5, 1, 5, 1, 5, 1, 5, 1, 5 }, 0)]
    [InlineData(new[] { 4, 2, 4, 1, 4, 2, 5, 2, 4, 1 }, 82.5)]
    public void Calcula_a_nota_sus(int[] respostas, decimal esperado)
    {
        Assert.Equal(esperado, QuestionarioSus.Pontuar(respostas));
    }

    [Fact]
    public void Exige_as_dez_respostas()
    {
        Assert.NotEmpty(QuestionarioSus.Validar([3, 3, 3]));
        Assert.NotEmpty(QuestionarioSus.Validar(null));
    }

    [Fact]
    public void Exige_notas_de_1_a_5()
    {
        Assert.NotEmpty(QuestionarioSus.Validar([3, 3, 3, 3, 3, 3, 3, 3, 3, 6]));
        Assert.Empty(QuestionarioSus.Validar([1, 2, 3, 4, 5, 1, 2, 3, 4, 5]));
    }
}
