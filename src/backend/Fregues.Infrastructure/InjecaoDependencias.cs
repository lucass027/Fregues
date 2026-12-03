using Fregues.Agent;
using Fregues.Agent.Ferramentas;
using Fregues.Agent.Llm;
using Fregues.Domain;
using Fregues.Infrastructure.Dados;
using Fregues.Infrastructure.Groq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Fregues.Infrastructure;

public static class InjecaoDependencias
{
    public static IServiceCollection AdicionarFregues(this IServiceCollection services, IConfiguration configuracao)
    {
        var conexao = configuracao.GetConnectionString("Fregues");
        if (string.IsNullOrWhiteSpace(conexao))
        {
            conexao = "Data Source=fregues.db";
        }

        services.AddDbContext<FreguesDbContext>(opcoes =>
        {
            if (ConexaoBanco.EhPostgres(conexao))
            {
                opcoes.UseNpgsql(ConexaoBanco.NormalizarPostgres(conexao));
            }
            else
            {
                opcoes.UseSqlite(conexao);
            }
        });

        services.AddSingleton(_ => DadosIniciais.LerLoja());
        services.AddSingleton<CatalogoBanco>();
        services.AddSingleton<ICatalogo>(sp => sp.GetRequiredService<CatalogoBanco>());
        services.AddSingleton<ExecutorFerramentas>();
        services.AddSingleton(configuracao.GetSection("Agente").Get<OpcoesAgente>() ?? new OpcoesAgente());
        services.AddSingleton(TimeProvider.System);

        var opcoesGroq = configuracao.GetSection("Groq").Get<OpcoesGroq>() ?? new OpcoesGroq();
        if (string.IsNullOrWhiteSpace(opcoesGroq.ApiKey))
        {
            opcoesGroq.ApiKey = configuracao["GROQ_API_KEY"] ?? string.Empty;
        }

        services.AddSingleton(opcoesGroq);

        var modo = configuracao["Llm:Modo"] ?? "groq";
        if (modo.Equals("simulado", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<ILlmClient, LlmSimulado>();
        }
        else
        {
            services.AddHttpClient("groq", c => c.Timeout = TimeSpan.FromSeconds(40));
            services.AddSingleton<ILlmClient>(sp => new GroqLlmClient(
                sp.GetRequiredService<IHttpClientFactory>().CreateClient("groq"),
                sp.GetRequiredService<OpcoesGroq>(),
                sp.GetRequiredService<ILogger<GroqLlmClient>>()));
        }

        services.AddSingleton<AgenteFregues>();
        return services;
    }
}
