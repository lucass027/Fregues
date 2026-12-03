using System.Globalization;

namespace Fregues.Domain;

public static class Moeda
{
    public static readonly NumberFormatInfo FormatoBrasileiro = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
        NumberGroupSizes = new[] { 3 }
    };

    public static string Formatar(decimal valor) => $"R$ {valor.ToString("#,0.00", FormatoBrasileiro)}";
}
