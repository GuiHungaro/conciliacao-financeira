using Conciliacao.Domain;
using Conciliacao.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Conciliacao.Api.Tests;

public sealed class ImportacaoSimultaneaTests
{
    [Fact]
    public async Task Se_outra_importacao_grava_no_meio_do_caminho_so_entra_o_que_falta()
    {
        await using var conexao = new SqliteConnection("DataSource=:memory:");
        await conexao.OpenAsync();
        await using var outra = new ConciliacaoDbContext(Opcoes(conexao).Options);
        await outra.Database.EnsureCreatedAsync();
        var corrida = new GravaAntes(() =>
        {
            outra.Lancamentos.Add(Novo("L1"));
            return outra.SaveChangesAsync();
        });
        await using var banco = new ConciliacaoDbContext(Opcoes(conexao).AddInterceptors(corrida).Options);

        var novos = await new RepositorioDeConciliacao(banco).AdicionarNovosAsync([Novo("L1"), Novo("L2")], default);

        Assert.Equal(1, novos);
        Assert.Equal(["L1", "L2"], await outra.Lancamentos.Select(l => l.IdExterno).Order().ToListAsync());
    }

    private static DbContextOptionsBuilder<ConciliacaoDbContext> Opcoes(SqliteConnection conexao) =>
        new DbContextOptionsBuilder<ConciliacaoDbContext>().UseSqlite(conexao);

    private static Lancamento Novo(string id) => new(id, new(2026, 11, 3), "NF-1", "Venda", 100m);

    /// <summary>Roda a gravação concorrente uma vez, depois da leitura e antes da escrita.</summary>
    private sealed class GravaAntes(Func<Task> gravar) : SaveChangesInterceptor
    {
        private bool _gravou;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData evento, InterceptionResult<int> resultado, CancellationToken ct = default)
        {
            if (!_gravou)
            {
                _gravou = true;
                await gravar();
            }
            return resultado;
        }
    }
}
