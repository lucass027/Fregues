using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Fregues.Api.Painel;

public class AutenticacaoPainel
{
    private static readonly TimeSpan Validade = TimeSpan.FromHours(12);

    private readonly ConcurrentDictionary<string, DateTimeOffset> _tokens = new();
    private readonly string _senha;
    private readonly TimeProvider _relogio;

    public AutenticacaoPainel(IConfiguration configuracao, IHostEnvironment ambiente, TimeProvider relogio)
    {
        _relogio = relogio;
        _senha = configuracao["Painel:Senha"] ?? configuracao["PAINEL_SENHA"] ?? string.Empty;
        if (string.IsNullOrWhiteSpace(_senha) && !ambiente.IsProduction())
        {
            _senha = "fregues";
        }
    }

    public string? Entrar(string senha)
    {
        if (string.IsNullOrEmpty(_senha) || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(senha), Encoding.UTF8.GetBytes(_senha)))
        {
            return null;
        }

        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        _tokens[token] = _relogio.GetUtcNow() + Validade;
        return token;
    }

    public bool Valido(string? token) =>
        token is not null
        && _tokens.TryGetValue(token, out var expiraEm)
        && expiraEm > _relogio.GetUtcNow();
}

public class FiltroPainel : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var autenticacao = context.HttpContext.RequestServices.GetRequiredService<AutenticacaoPainel>();
        var cabecalho = context.HttpContext.Request.Headers.Authorization.ToString();
        var token = cabecalho.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? cabecalho[7..].Trim() : null;

        if (!autenticacao.Valido(token))
        {
            return Results.Json(new ErroDto("Acesso ao painel não autorizado."), statusCode: StatusCodes.Status401Unauthorized);
        }

        return await next(context);
    }
}
