using Conciliacao.Domain;

namespace Conciliacao.Application;

public sealed record ResultadoDaImportacao(int Recebidos, int Novos, int JaExistentes);

public sealed class Importar(IFonteDoExtrato fonte, IRepositorioDeConciliacao repositorio)
{
    public async Task<ResultadoDaImportacao> ExtratoAsync(Periodo periodo, CancellationToken ct) =>
        await GravarAsync(await fonte.BuscarAsync(periodo, ct), ct);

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
    public Task<ResultadoDaConciliacao> ExecutarAsync(CancellationToken ct) => EscritaConcorrente.RepetirAsync(async () =>
    {
        var extrato = await repositorio.ListarExtratoAsync(ct);
        var lancamentos = await repositorio.ListarLancamentosAsync(ct);
        var anterior = await repositorio.ObterUltimaAsync(ct);

        var conciliacao = new ResultadoDaConciliacao(
            relogio.GetUtcNow().UtcDateTime, motor.Conciliar(extrato, lancamentos), anterior);
        await repositorio.AdicionarAsync(conciliacao, ct);
        return conciliacao;
    });
}

public sealed class ResolverDivergencia(IRepositorioDeConciliacao repositorio, TimeProvider relogio)
{
    public Task<ItemConciliado> ExecutarAsync(Guid conciliacaoId, Guid itemId, string? justificativa, CancellationToken ct) =>
        EscritaConcorrente.RepetirAsync(async () =>
        {
            var conciliacao = await repositorio.ObterAsync(conciliacaoId, ct)
                ?? throw new NaoEncontradoException("Conciliação não encontrada.");
            var item = conciliacao.Itens.FirstOrDefault(i => i.Id == itemId)
                ?? throw new NaoEncontradoException("Item não encontrado nesta conciliação.");

            // Resolver numa rodada antiga não chegaria à atual, e a justificativa sumiria da tela.
            if ((await repositorio.ObterUltimaAsync(ct))?.Id != conciliacao.Id)
                throw new AcaoNaoPermitidaException("Há uma conciliação mais nova. Recarregue a página e resolva nela.");

            conciliacao.Resolver(item, justificativa, relogio.GetUtcNow().UtcDateTime);
            await repositorio.SalvarAsync(ct);
            return item;
        });
}

/// <summary>Relê e repete quando outra operação gravou no meio. Depois do limite, o erro sobe.</summary>
internal static class EscritaConcorrente
{
    private const int Tentativas = 5;

    public static async Task<T> RepetirAsync<T>(Func<Task<T>> operacao)
    {
        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                return await operacao();
            }
            catch (EscritaConcorrenteException) when (tentativa < Tentativas)
            {
            }
        }
    }
}
