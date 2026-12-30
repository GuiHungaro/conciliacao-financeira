using Conciliacao.Application;
using Conciliacao.Domain;
using Microsoft.EntityFrameworkCore;

namespace Conciliacao.Infrastructure;

public sealed class RepositorioDeConciliacao(ConciliacaoDbContext banco) : IRepositorioDeConciliacao
{
    private const int TentativasDeImportacao = 5;

    public async Task<int> AdicionarNovosAsync<T>(IReadOnlyCollection<T> movimentos, CancellationToken ct) where T : Movimento
    {
        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                return await GravarNovosAsync(movimentos, ct);
            }
            catch (DbUpdateException) when (tentativa < TentativasDeImportacao)
            {
                // Outra importação gravou os mesmos registros entre a leitura e a escrita. Na próxima vez eles já aparecem.
                banco.ChangeTracker.Clear();
            }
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
        ComItens().OrderByDescending(c => c.Numero).FirstOrDefaultAsync(ct);

    public async Task AdicionarAsync(ResultadoDaConciliacao conciliacao, CancellationToken ct)
    {
        banco.Conciliacoes.Add(conciliacao);
        try
        {
            await SalvarAsync(ct);
        }
        catch (DbUpdateException falha)
        {
            banco.ChangeTracker.Clear();
            if (await banco.Conciliacoes.AnyAsync(c => c.Numero == conciliacao.Numero, ct))
                throw new EscritaConcorrenteException(falha);
            throw;
        }
    }

    public async Task SalvarAsync(CancellationToken ct)
    {
        try
        {
            await banco.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException falha)
        {
            banco.ChangeTracker.Clear();
            throw new EscritaConcorrenteException(falha);
        }
    }

    private IQueryable<ResultadoDaConciliacao> ComItens() => banco.Conciliacoes
        .Include(c => c.Itens).ThenInclude(i => i.Extrato)
        .Include(c => c.Itens).ThenInclude(i => i.Lancamento);
}
