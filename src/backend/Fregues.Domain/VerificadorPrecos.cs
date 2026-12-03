using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Fregues.Domain;

public static partial class VerificadorPrecos
{

    private static readonly string[] CamposMonetarios = { "preco", "total", "subtotal", "taxa", "minimo", "valor", "falta" };

    [GeneratedRegex(@"R\$\s*(\d{1,3}(?:\.\d{3})*(?:,\d{1,2})?|\d+(?:,\d{1,2})?)", RegexOptions.CultureInvariant)]
    private static partial Regex ValorEmReais();

    public static IReadOnlyList<decimal> ExtrairValores(string? texto)
    {
        if (string.IsNullOrEmpty(texto))
        {
            return Array.Empty<decimal>();
        }

        var valores = new List<decimal>();
        foreach (Match match in ValorEmReais().Matches(texto))
        {
            if (decimal.TryParse(match.Groups[1].Value, NumberStyles.Number, Moeda.FormatoBrasileiro, out var valor))
            {
                valores.Add(valor);
            }
        }

        return valores;
    }

    public static HashSet<decimal> ValoresPermitidos(IEnumerable<string> saidasDeFerramentas)
    {
        var permitidos = new HashSet<decimal>();
        foreach (var saida in saidasDeFerramentas)
        {
            try
            {
                using var documento = JsonDocument.Parse(saida);
                Coletar(documento.RootElement, null, permitidos);
            }
            catch (JsonException)
            {
                foreach (var valor in ExtrairValores(saida))
                {
                    permitidos.Add(Math.Round(valor, 2));
                }
            }
        }

        return permitidos;
    }

    public static IReadOnlyList<decimal> ValoresSemOrigem(string? resposta, IEnumerable<string> saidasDeFerramentas)
    {
        var citados = ExtrairValores(resposta);
        if (citados.Count == 0)
        {
            return Array.Empty<decimal>();
        }

        var permitidos = ValoresPermitidos(saidasDeFerramentas);
        return citados.Where(v => !permitidos.Contains(Math.Round(v, 2))).Distinct().ToList();
    }

    private static void Coletar(JsonElement elemento, string? propriedade, HashSet<decimal> permitidos)
    {
        switch (elemento.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var item in elemento.EnumerateObject())
                {
                    Coletar(item.Value, item.Name, permitidos);
                }

                break;
            case JsonValueKind.Array:
                foreach (var item in elemento.EnumerateArray())
                {
                    Coletar(item, propriedade, permitidos);
                }

                break;
            case JsonValueKind.Number:
                if (propriedade is not null
                    && CamposMonetarios.Any(c => propriedade.Contains(c, StringComparison.OrdinalIgnoreCase))
                    && elemento.TryGetDecimal(out var numero))
                {
                    permitidos.Add(Math.Round(numero, 2));
                }

                break;
            case JsonValueKind.String:
                foreach (var valor in ExtrairValores(elemento.GetString()))
                {
                    permitidos.Add(Math.Round(valor, 2));
                }

                break;
        }
    }
}
