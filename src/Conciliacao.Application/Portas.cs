using Conciliacao.Domain;

namespace Conciliacao.Application;

public sealed record Periodo(DateOnly De, DateOnly Ate);

public interface IFonteDoExtrato
{
    /// <exception cref="FonteDoExtratoIndisponivelException">O banco não respondeu como deveria.</exception>
    Task<IReadOnlyList<LinhaDoExtrato>> BuscarAsync(Periodo periodo, CancellationToken ct);
}

public interface IRepositorioDeConciliacao
{
    /// <summary>Grava só o que ainda não existe, pelo identificador externo, e devolve quantos entraram.</summary>
    Task<int> AdicionarNovosAsync<T>(IReadOnlyCollection<T> movimentos, CancellationToken ct) where T : Movimento;
    Task<IReadOnlyList<LinhaDoExtrato>> ListarExtratoAsync(CancellationToken ct);
    Task<IReadOnlyList<Lancamento>> ListarLancamentosAsync(CancellationToken ct);
    Task<ResultadoDaConciliacao?> ObterAsync(Guid id, CancellationToken ct);
    Task<ResultadoDaConciliacao?> ObterUltimaAsync(CancellationToken ct);
    Task AdicionarAsync(ResultadoDaConciliacao conciliacao, CancellationToken ct);
    Task SalvarAsync(CancellationToken ct);
}

public sealed class FonteDoExtratoIndisponivelException(string mensagem, Exception? causa = null) : Exception(mensagem, causa);

public sealed class NaoEncontradoException(string mensagem) : Exception(mensagem);
