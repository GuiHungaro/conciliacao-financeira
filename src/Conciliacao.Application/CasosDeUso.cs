using Conciliacao.Domain;

namespace Conciliacao.Application;

public sealed record ResultadoDaImportacao(int Recebidos, int Novos, int JaExistentes);

public sealed class Importar(IFonteDoExtrato fonte, IRepositorioDeConciliacao repositorio)
{
    public async Task<ResultadoDaImportacao> ExtratoAsync(Periodo periodo, CancellationToken ct)
    {
        if (periodo.De > periodo.Ate)
            throw new DadoInvalidoException("A data inicial vem depois da final.");
        return await GravarAsync(await fonte.BuscarAsync(periodo, ct), ct);
    }

    public Task<ResultadoDaImportacao> LancamentosAsync(IReadOnlyCollection<Lancamento> lancamentos, CancellationToken ct) =>
        GravarAsync(lancamentos, ct);

    private async Task<ResultadoDaImportacao> GravarAsync<T>(IReadOnlyCollection<T> movimentos, CancellationToken ct) where T : Movimento
    {
        var novos = await repositorio.AdicionarNovosAsync(movimentos, ct);
        return new(movimentos.Count, novos, movimentos.Count - novos);
    }
}

public sealed class Conciliar(IRepositorioDeConciliacao repositorio, MotorDeConciliacao motor, TimeProvider relogio)
{
    public async Task<ResultadoDaConciliacao> ExecutarAsync(CancellationToken ct)
    {
        var extrato = await repositorio.ListarExtratoAsync(ct);
        var lancamentos = await repositorio.ListarLancamentosAsync(ct);
        var anterior = await repositorio.ObterUltimaAsync(ct);

        var conciliacao = new ResultadoDaConciliacao(relogio.GetUtcNow().UtcDateTime, motor.Conciliar(extrato, lancamentos));
        if (anterior is not null) conciliacao.HerdarResolucoes(anterior);

        await repositorio.AdicionarAsync(conciliacao, ct);
        return conciliacao;
    }
}

public sealed class ResolverDivergencia(IRepositorioDeConciliacao repositorio, TimeProvider relogio)
{
    public async Task<ItemConciliado> ExecutarAsync(Guid conciliacaoId, Guid itemId, string? justificativa, CancellationToken ct)
    {
        var conciliacao = await repositorio.ObterAsync(conciliacaoId, ct)
            ?? throw new NaoEncontradoException("Conciliação não encontrada.");
        var item = conciliacao.Itens.FirstOrDefault(i => i.Id == itemId)
            ?? throw new NaoEncontradoException("Item não encontrado nesta conciliação.");

        item.Resolver(justificativa, relogio.GetUtcNow().UtcDateTime);
        await repositorio.SalvarAsync(ct);
        return item;
    }
}
