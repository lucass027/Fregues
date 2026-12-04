namespace Fregues.Domain;

public static class QuestionarioSus
{
    public const int Perguntas = 10;

    public static IReadOnlyList<string> Validar(IReadOnlyList<int>? respostas)
    {
        if (respostas is null || respostas.Count != Perguntas)
        {
            return [$"Responda as {Perguntas} perguntas."];
        }

        return respostas.Any(r => r is < 1 or > 5) ? ["Cada resposta vai de 1 a 5."] : [];
    }

    public static decimal Pontuar(IReadOnlyList<int> respostas)
    {
        var soma = respostas.Select((nota, indice) => indice % 2 == 0 ? nota - 1 : 5 - nota).Sum();
        return soma * 2.5m;
    }
}
