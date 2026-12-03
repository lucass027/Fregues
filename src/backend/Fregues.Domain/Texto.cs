using System.Globalization;
using System.Text;

namespace Fregues.Domain;

public static class Texto
{
    private static readonly HashSet<string> PalavrasVazias = new(StringComparer.Ordinal)
    {
        "de", "da", "do", "das", "dos", "e", "o", "a", "os", "as", "um", "uma", "uns", "umas",
        "com", "sem", "para", "pra", "pro", "por", "no", "na", "em", "que", "quero", "queria",
        "me", "ve", "vê", "manda", "mais", "tem", "voces", "vcs", "aquele", "aquela", "daquele",
        "daquela", "tipo", "favor", "pacote", "pacotes", "unidade", "unidades", "un", "lata", "latas",
        "caixa", "caixas", "garrafa", "garrafas"
    };

    private static readonly Dictionary<string, string> Sinonimos = new(StringComparer.Ordinal)
    {
        ["litro"] = "l",
        ["litros"] = "l",
        ["lt"] = "l",
        ["lts"] = "l",
        ["quilo"] = "kg",
        ["quilos"] = "kg",
        ["kilo"] = "kg",
        ["kilos"] = "kg",
        ["kgs"] = "kg",
        ["grama"] = "g",
        ["gramas"] = "g",
        ["gr"] = "g",
        ["grs"] = "g",
        ["mls"] = "ml",
        ["jd"] = "jardim"
    };

    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        var decomposto = texto.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposto.Length);
        var ultimoEspaco = true;

        foreach (var c in decomposto)
        {
            var categoria = CharUnicodeInfo.GetUnicodeCategory(c);
            if (categoria == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(c))
            {
                sb.Append(c);
                ultimoEspaco = false;
            }
            else if (c == ',' && sb.Length > 0 && char.IsDigit(sb[^1]))
            {
                sb.Append(',');
                ultimoEspaco = false;
            }
            else if (!ultimoEspaco)
            {
                sb.Append(' ');
                ultimoEspaco = true;
            }
        }

        return sb.ToString().Trim().TrimEnd(',');
    }

    public static IReadOnlyList<string> Tokens(string? texto, bool removerPalavrasVazias = true)
    {
        var normalizado = Normalizar(texto);
        if (normalizado.Length == 0)
        {
            return Array.Empty<string>();
        }

        var tokens = new List<string>();
        foreach (var parte in normalizado.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            foreach (var bruto in SepararNumeroDeUnidade(parte))
            {
                var token = Sinonimos.TryGetValue(bruto, out var canonico) ? canonico : bruto;
                if (removerPalavrasVazias && PalavrasVazias.Contains(token))
                {
                    continue;
                }

                tokens.Add(token);
            }
        }

        return tokens;
    }

    private static IEnumerable<string> SepararNumeroDeUnidade(string parte)
    {
        var i = 0;
        while (i < parte.Length && (char.IsDigit(parte[i]) || parte[i] == ','))
        {
            i++;
        }

        if (i > 0 && i < parte.Length)
        {
            yield return parte[..i];
            yield return parte[i..];
        }
        else
        {
            yield return parte;
        }
    }

    public static double Similaridade(string a, string b)
    {
        if (a.Length == 0 || b.Length == 0)
        {
            return 0;
        }

        if (a == b)
        {
            return 1;
        }

        var distancia = Levenshtein(a, b);
        return 1.0 - (double)distancia / Math.Max(a.Length, b.Length);
    }

    public static int Levenshtein(string a, string b)
    {
        var anterior = new int[b.Length + 1];
        var atual = new int[b.Length + 1];

        for (var j = 0; j <= b.Length; j++)
        {
            anterior[j] = j;
        }

        for (var i = 1; i <= a.Length; i++)
        {
            atual[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var custo = a[i - 1] == b[j - 1] ? 0 : 1;
                atual[j] = Math.Min(Math.Min(atual[j - 1] + 1, anterior[j] + 1), anterior[j - 1] + custo);
            }

            (anterior, atual) = (atual, anterior);
        }

        return anterior[b.Length];
    }
}
