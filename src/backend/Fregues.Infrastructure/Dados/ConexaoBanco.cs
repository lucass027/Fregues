using Npgsql;

namespace Fregues.Infrastructure.Dados;

public static class ConexaoBanco
{
    public static bool EhPostgres(string conexao) =>
        conexao.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
        || conexao.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
        || conexao.Contains("Host=", StringComparison.OrdinalIgnoreCase);

    public static string NormalizarPostgres(string conexao)
    {
        if (!conexao.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !conexao.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return conexao;
        }

        var uri = new Uri(conexao);
        var credenciais = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort || uri.Port <= 0 ? 5432 : uri.Port,
            Database = uri.AbsolutePath.Trim('/'),
            Username = Uri.UnescapeDataString(credenciais[0]),
            Password = credenciais.Length > 1 ? Uri.UnescapeDataString(credenciais[1]) : null,
            SslMode = SslMode.Require
        };

        foreach (var parte in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var chaveValor = parte.Split('=', 2);
            if (chaveValor.Length == 2 && chaveValor[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase)
                && Enum.TryParse<SslMode>(chaveValor[1], true, out var modo))
            {
                builder.SslMode = modo;
            }
        }

        return builder.ConnectionString;
    }
}
