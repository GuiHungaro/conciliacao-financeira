using System.Data.Common;
using System.Net;
using System.Text;
using Conciliacao.Application;
using Conciliacao.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Conciliacao.Api.Tests;

/// <summary>A API inteira, com SQLite em memória no lugar do PostgreSQL e um banco falso atrás do HttpClient de verdade.</summary>
public sealed class ApiDeTeste : WebApplicationFactory<Program>
{
    private readonly DbConnection _conexao = new SqliteConnection("DataSource=:memory:");

    public BancoFalso Banco { get; } = new();

    /// <summary>Liga o comportamento do ambiente de desenvolvimento, que lança exceção no pedido malformado.</summary>
    public bool LancarNoPedidoInvalido { get; set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(servicos =>
        {
            _conexao.Open();
            servicos.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = LancarNoPedidoInvalido);
            servicos.RemoveAll<DbContextOptions<ConciliacaoDbContext>>();
            servicos.RemoveAll<IDbContextOptionsConfiguration<ConciliacaoDbContext>>();
            servicos.AddDbContext<ConciliacaoDbContext>(o => o.UseSqlite(_conexao));

            servicos.Configure<OpcoesDoBanco>(o =>
            {
                o.Endereco = new("http://banco.teste/");
                o.Tentativas = 3;
                o.TempoLimite = TimeSpan.FromMilliseconds(200);
                o.EsperaInicial = TimeSpan.Zero;
            });
            servicos.AddHttpClient<IFonteDoExtrato, FonteDoExtratoHttp>().ConfigurePrimaryHttpMessageHandler(() => Banco);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var escopo = host.Services.CreateScope();
        escopo.ServiceProvider.GetRequiredService<ConciliacaoDbContext>().Database.EnsureCreated();
        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _conexao.Dispose();
    }
}

/// <summary>Responde o que o teste mandar, na ordem; depois da fila, responde o extrato.</summary>
public sealed class BancoFalso : HttpMessageHandler
{
    private readonly Queue<Func<CancellationToken, Task<HttpResponseMessage>>> _antes = new();

    public string Extrato { get; set; } = """
        [
          { "id": "E1", "data": "2026-11-03", "documento": "NF-1", "historico": "PIX", "valor": 100.00 },
          { "id": "E2", "data": "2026-11-04", "documento": "NF-2", "historico": "TED", "valor": 190.00 },
          { "id": "E3", "data": "2026-11-05", "documento": null, "historico": "TARIFA", "valor": -12.50 }
        ]
        """;

    public int Chamadas { get; private set; }

    public void Responder(HttpStatusCode codigo, int vezes = 1)
    {
        for (var i = 0; i < vezes; i++) _antes.Enqueue(_ => Task.FromResult(new HttpResponseMessage(codigo)));
    }

    public void Demorar() => _antes.Enqueue(async ct =>
    {
        await Task.Delay(Timeout.Infinite, ct);
        return new HttpResponseMessage(HttpStatusCode.OK);
    });

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken ct)
    {
        Chamadas++;
        return _antes.TryDequeue(out var resposta)
            ? resposta(ct)
            : Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(Extrato, Encoding.UTF8, "application/json"),
            });
    }
}
