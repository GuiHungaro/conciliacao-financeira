namespace Conciliacao.Domain;

/// <summary>O que as regras comparam: uma linha do banco ou um registro do sistema.</summary>
public abstract class Movimento
{
    protected Movimento(string idExterno, DateOnly data, string? documento, string descricao, decimal valor)
    {
        if (string.IsNullOrWhiteSpace(idExterno))
            throw new DadoInvalidoException("O identificador externo é obrigatório.");
        if (idExterno.Length > 60 || documento?.Length > 60 || descricao?.Length > 200)
            throw new DadoInvalidoException($"O movimento {idExterno[..Math.Min(60, idExterno.Length)]} tem texto longo demais.");
        if (valor == 0)
            throw new DadoInvalidoException($"O movimento {idExterno} está com valor zero.");
        if (decimal.Round(valor, 2) != valor)
            throw new DadoInvalidoException($"O movimento {idExterno} tem fração de centavo.");

        Id = Guid.CreateVersion7();
        IdExterno = idExterno.Trim();
        Data = data;
        Documento = documento?.Trim().ToUpperInvariant() ?? "";
        Descricao = descricao?.Trim() ?? "";
        Valor = valor;
    }

    public Guid Id { get; private set; }

    /// <summary>Identificador na origem. É ele que permite repetir a importação sem duplicar.</summary>
    public string IdExterno { get; private set; }
    public DateOnly Data { get; private set; }
    public string Documento { get; private set; }
    public string Descricao { get; private set; }

    /// <summary>Positivo é entrada, negativo é saída.</summary>
    public decimal Valor { get; private set; }

    public bool MesmoDocumento(Movimento outro) => Documento != "" && Documento == outro.Documento;
    public bool MesmoValor(Movimento outro) => Valor == outro.Valor;
    public int DiasDeDiferenca(Movimento outro) => Math.Abs(Data.DayNumber - outro.Data.DayNumber);
}

public sealed class LinhaDoExtrato(string idExterno, DateOnly data, string? documento, string descricao, decimal valor)
    : Movimento(idExterno, data, documento, descricao, valor);

public sealed class Lancamento(string idExterno, DateOnly data, string? documento, string descricao, decimal valor)
    : Movimento(idExterno, data, documento, descricao, valor);
