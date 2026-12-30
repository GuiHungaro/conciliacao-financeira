using Conciliacao.Application;
using Conciliacao.Domain;
using Microsoft.EntityFrameworkCore;

namespace Conciliacao.Infrastructure;

public sealed class RepositorioDeConciliacao(ConciliacaoDbContext banco) : IRepositorioDeConciliacao
{
    public async Task<int> AdicionarNovosAsync<T>(IReadOnlyCollection<T> movimentos, CancellationToken ct) where T : Movimento
    {
        try
        {
            return await GravarNovosAsync(movimentos, ct);
        }
        catch (DbUpdateException)
        {
            // Outra importação gravou os mesmos registros entre a leitura e a escrita. Na segunda vez eles já aparecem.
            banco.ChangeTracker.Clear();
            return await GravarNovosAsync(movimentos, ct);
        }
    }

    private async Task<int> GravarNovosAsync<T>(IReadOnlyCollection<T> movimentos, CancellationToken ct) where T : Movimento
    {
        var ids = movimentos.Select(m => m.IdExterno).ToList();
        var existentes = await banco.Set<T>().Where(m => ids.Contains(m.IdExterno)).Select(m => m.IdExterno).ToHashSetAsync(ct);
        var novos = movimentos.DistinctBy(m => m.IdExterno).Where(m => !existentes.Contains(m.IdExterno)).ToList();

        banco.Set<T>().AddRange(novos);
        await banco.SaveChangesAsync(ct);
        return novos.Count;
    }

    public async Task<IReadOnlyList<LinhaDoExtrato>> ListarExtratoAsync(CancellationToken ct) => await banco.Extrato.ToListAsync(ct);

    public async Task<IReadOnlyList<Lancamento>> ListarLancamentosAsync(CancellationToken ct) => await banco.Lancamentos.ToListAsync(ct);

    public Task<ResultadoDaConciliacao?> ObterAsync(Guid id, CancellationToken ct) =>
        ComItens().FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<ResultadoDaConciliacao?> ObterUltimaAsync(CancellationToken ct) =>
        ComItens().OrderByDescending(c => c.CriadaEm).FirstOrDefaultAsync(ct);

    public async Task AdicionarAsync(ResultadoDaConciliacao conciliacao, CancellationToken ct)
    {
        banco.Conciliacoes.Add(conciliacao);
        await banco.SaveChangesAsync(ct);
    }

    public async Task SalvarAsync(CancellationToken ct)
    {
        try
        {
            await banco.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AcaoNaoPermitidaException("Outra pessoa acabou de resolver esta divergência.");
        }
    }

    private IQueryable<ResultadoDaConciliacao> ComItens() => banco.Conciliacoes
        .Include(c => c.Itens).ThenInclude(i => i.Extrato)
        .Include(c => c.Itens).ThenInclude(i => i.Lancamento);
}
