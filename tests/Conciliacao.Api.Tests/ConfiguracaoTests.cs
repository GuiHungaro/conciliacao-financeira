using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace Conciliacao.Api.Tests;

public sealed class ConfiguracaoTests
{
    [Fact]
    public async Task Em_producao_o_banco_simulado_nao_existe()
    {
        await using var api = EmProducao().WithWebHostBuilder(b => b.UseSetting("Banco:Endereco", "http://banco.teste/"));

        var resposta = await api.CreateClient().GetAsync("/banco-simulado/extrato?de=2026-11-01&ate=2026-11-30");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public void Sem_o_endereco_do_banco_a_api_nao_sobe() =>
        Assert.Throws<OptionsValidationException>(() => EmProducao().CreateClient());

    private static WebApplicationFactory<Program> EmProducao() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseEnvironment("Production"));
}
