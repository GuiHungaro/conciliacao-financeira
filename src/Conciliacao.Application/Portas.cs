using Conciliacao.Domain;

namespace Conciliacao.Application;

public sealed record Periodo
{
    public const int MaximoDeDias = 366;

    public Periodo(DateOnly de, DateOnly ate)
    {
        if (de == default || ate == default)
            throw new DadoInvalidoException("Informe a data inicial e a final.");
        if (de > ate)
            throw new DadoInvalidoException("A data inicial vem depois da final.");
        if (ate.DayNumber - de.DayNumber >= MaximoDeDias)
            throw new DadoInvalidoException($"O período passa de {MaximoDeDias} dias. Importe em partes.");
        (De, Ate) = (de, ate);
    }

    public DateOnly De { get; }
    public DateOnly Ate { get; }
}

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
    /// <exception cref="EscritaConcorrenteException">Outra operação gravou depois da leitura.</exception>
    Task AdicionarAsync(ResultadoDaConciliacao conciliacao, CancellationToken ct);
    /// <exception cref="EscritaConcorrenteException">Outra operação gravou depois da leitura.</exception>
    Task SalvarAsync(CancellationToken ct);
}

public sealed class FonteDoExtratoIndisponivelException(string mensagem, Exception? causa = null) : Exception(mensagem, causa);

/// <summary>O que foi lido já mudou. Quem chamou precisa ler de novo antes de repetir.</summary>
public sealed class EscritaConcorrenteException(Exception causa)
    : Exception("Outra operação alterou a conciliação ao mesmo tempo. Tente de novo.", causa);

public sealed class NaoEncontradoException(string mensagem) : Exception(mensagem);
