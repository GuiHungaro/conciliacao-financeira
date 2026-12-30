using Conciliacao.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Conciliacao.Infrastructure;

public static class Registro
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection servicos, IConfiguration configuracao)
    {
        servicos.AddDbContext<ConciliacaoDbContext>(o => o.UseNpgsql(configuracao.GetConnectionString("Conciliacao")));
        servicos.AddScoped<IRepositorioDeConciliacao, RepositorioDeConciliacao>();
        servicos.AddOptions<OpcoesDoBanco>().Bind(configuracao.GetSection("Banco"))
            .Validate(o => o.Endereco is { IsAbsoluteUri: true }, "Configure Banco:Endereco com o endereço da API do banco.")
            .ValidateOnStart();
        servicos.AddHttpClient<IFonteDoExtrato, FonteDoExtratoHttp>((provedor, http) =>
            http.BaseAddress = provedor.GetRequiredService<IOptions<OpcoesDoBanco>>().Value.Endereco);
        return servicos;
    }
}
