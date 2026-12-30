using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Conciliacao.Api.Tests;

public sealed class BancoDeDadosForaDoArTests
{
    [Fact]
    public async Task Sem_PostgreSQL_a_api_responde_503_sem_expor_a_conexao()
    {
        // A porta 1 recusa a conexão na hora: é o PostgreSQL desligado, com o Npgsql de verdade.
        await using var api = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
            .UseEnvironment("Testing")
            .UseSetting("Banco:Endereco", "http://banco.teste/")
            .UseSetting("ConnectionStrings:Conciliacao", "Host=127.0.0.1;Port=1;Database=x;Username=segredo;Password=x;Timeout=2"));
        var http = api.CreateClient();

        var resposta = await http.GetAsync("/api/conciliacoes/ultima");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, resposta.StatusCode);
        Assert.DoesNotContain("127.0.0.1", await resposta.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await http.GetAsync("/health")).StatusCode);
    }
}
