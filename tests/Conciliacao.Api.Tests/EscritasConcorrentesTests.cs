using Conciliacao.Application;
using Conciliacao.Domain;
using Conciliacao.Domain.Regras;
using Conciliacao.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Conciliacao.Api.Tests;

/// <summary>Cada teste encaixa uma segunda operação entre a leitura e a escrita da primeira.</summary>
public sealed class EscritasConcorrentesTests : IAsyncLifetime
{
    private readonly SqliteConnection _conexao = new("DataSource=:memory:");

    public async Task InitializeAsync()
    {
        await _conexao.OpenAsync();
        await using var banco = Contexto();
        await banco.Database.EnsureCreatedAsync();
        banco.Extrato.Add(new("E1", new(2026, 11, 3), "NF-1", "Banco", 90m));
        banco.Extrato.Add(new("E2", new(2026, 11, 3), "NF-2", "Banco", 190m));
        banco.Lancamentos.Add(new("L1", new(2026, 11, 3), "NF-1", "Sistema", 100m));
        banco.Lancamentos.Add(new("L2", new(2026, 11, 3), "NF-2", "Sistema", 200m));
        await banco.SaveChangesAsync();
    }

    public async Task DisposeAsync() => await _conexao.DisposeAsync();

    [Fact]
    public async Task Importar_junto_com_outras_importacoes_so_grava_o_que_falta()
    {
        await using var banco = Contexto(() => ImportarAsync("L3"), () => ImportarAsync("L4"));

        var novos = await new RepositorioDeConciliacao(banco).AdicionarNovosAsync([Novo("L3"), Novo("L4"), Novo("L5")], default);

        Assert.Equal(1, novos);
    }

    [Fact]
    public async Task Justificativa_gravada_durante_uma_nova_conciliacao_nao_se_perde()
    {
        var primeira = await ConciliarAsync();
        var item = primeira.Itens[0];

        await ConciliarAsync(() => ResolverAsync(primeira.Id, item.Id));

        Assert.Single((await UltimaAsync())!.Itens, i => i.Resolvida);
    }

    [Fact]
    public async Task Duas_primeiras_conciliacoes_juntas_nao_perdem_a_justificativa()
    {
        await ConciliarAsync(async () =>
        {
            var outra = await ConciliarAsync();
            await ResolverAsync(outra.Id, outra.Itens[0].Id);
        });

        Assert.Single((await UltimaAsync())!.Itens, i => i.Resolvida);
    }

    [Fact]
    public async Task Duas_pessoas_na_mesma_divergencia_so_a_primeira_grava()
    {
        var conciliacao = await ConciliarAsync();
        var item = conciliacao.Itens[0].Id;

        await Assert.ThrowsAsync<AcaoNaoPermitidaException>(() =>
            ResolverAsync(conciliacao.Id, item, "segunda", () => ResolverAsync(conciliacao.Id, item, "primeira")));

        Assert.Equal("primeira", Assert.Single((await UltimaAsync())!.Itens, i => i.Resolvida).Justificativa);
    }

    [Fact]
    public async Task Duas_pessoas_em_divergencias_diferentes_gravam_as_duas()
    {
        var conciliacao = await ConciliarAsync();

        await ResolverAsync(conciliacao.Id, conciliacao.Itens[0].Id, "uma",
            () => ResolverAsync(conciliacao.Id, conciliacao.Itens[1].Id, "outra"));

        Assert.All((await UltimaAsync())!.Itens, i => Assert.True(i.Resolvida));
    }

    [Fact]
    public async Task Conciliacao_antiga_nao_aceita_resolucao()
    {
        var antiga = await ConciliarAsync();
        await ConciliarAsync();

        await Assert.ThrowsAsync<AcaoNaoPermitidaException>(() => ResolverAsync(antiga.Id, antiga.Itens[0].Id));
    }

    private async Task<ResultadoDaConciliacao> ConciliarAsync(params Func<Task>[] noMeio)
    {
        await using var banco = Contexto(noMeio);
        var motor = new MotorDeConciliacao(MotorDeConciliacao.RegrasPadrao(JanelaDeDatas.Padrao));
        return await new Conciliar(new RepositorioDeConciliacao(banco), motor, TimeProvider.System).ExecutarAsync(default);
    }

    private async Task ResolverAsync(Guid conciliacao, Guid item, string justificativa = "combinado", params Func<Task>[] noMeio)
    {
        await using var banco = Contexto(noMeio);
        await new ResolverDivergencia(new RepositorioDeConciliacao(banco), TimeProvider.System)
            .ExecutarAsync(conciliacao, item, justificativa, default);
    }

    private async Task ImportarAsync(string id)
    {
        await using var banco = Contexto();
        await new RepositorioDeConciliacao(banco).AdicionarNovosAsync([Novo(id)], default);
    }

    private async Task<ResultadoDaConciliacao?> UltimaAsync()
    {
        await using var banco = Contexto();
        return await new RepositorioDeConciliacao(banco).ObterUltimaAsync(default);
    }

    private static Lancamento Novo(string id) => new(id, new(2026, 11, 3), "NF-9", "Venda", 100m);

    private ConciliacaoDbContext Contexto(params Func<Task>[] noMeio) => new(
        new DbContextOptionsBuilder<ConciliacaoDbContext>().UseSqlite(_conexao).AddInterceptors(new AntesDeGravar(noMeio)).Options);

    private sealed class AntesDeGravar(IEnumerable<Func<Task>> acoes) : SaveChangesInterceptor
    {
        private readonly Queue<Func<Task>> _acoes = new(acoes);

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData evento, InterceptionResult<int> resultado, CancellationToken ct = default)
        {
            if (_acoes.TryDequeue(out var acao)) await acao();
            return resultado;
        }
    }
}
