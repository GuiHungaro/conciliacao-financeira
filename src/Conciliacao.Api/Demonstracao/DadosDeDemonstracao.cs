using System.Text.Json;
using Conciliacao.Application;
using Conciliacao.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Conciliacao.Api.Demonstracao;

/// <summary>Só no ambiente de desenvolvimento: um banco simulado, atrás de HTTP de verdade, e os lançamentos inventados.</summary>
public static class DadosDeDemonstracao
{
    private sealed record LinhaSimulada(string Id, DateOnly Data, string? Documento, string Historico, decimal Valor);

    public static void MapBancoSimulado(this WebApplication app) =>
        app.MapGet("/banco-simulado/extrato", (DateOnly de, DateOnly ate) =>
            Ler<LinhaSimulada>(app, "extrato.json").Where(l => l.Data >= de && l.Data <= ate)).ExcludeFromDescription();

    public static async Task PrepararAsync(this WebApplication app)
    {
        await using var escopo = app.Services.CreateAsyncScope();
        await escopo.ServiceProvider.GetRequiredService<ConciliacaoDbContext>().Database.MigrateAsync();
        var lancamentos = Ler<LancamentoRecebido>(app, "lancamentos.json").Select(l => l.ParaDominio()).ToList();
        await escopo.ServiceProvider.GetRequiredService<Importar>().LancamentosAsync(lancamentos, CancellationToken.None);
    }

    private static List<T> Ler<T>(WebApplication app, string arquivo) =>
        JsonSerializer.Deserialize<List<T>>(
            File.ReadAllText(Path.Combine(app.Environment.ContentRootPath, "Demonstracao", arquivo)), JsonSerializerOptions.Web)!;
}
