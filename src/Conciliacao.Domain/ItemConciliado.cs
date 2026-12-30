namespace Conciliacao.Domain;

public enum Situacao { Conciliada, Divergente, SemPar }

public enum Motivo { ValorDiferente, DataForaDaJanela, Duplicada, SomenteNoBanco, SomenteNoSistema }

/// <summary>O resultado para uma linha: o par encontrado, ou a linha sozinha.</summary>
public sealed class ItemConciliado
{
    public const int TamanhoMaximoDaJustificativa = 500;

    private ItemConciliado() { }

    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public LinhaDoExtrato? Extrato { get; private set; }
    public Lancamento? Lancamento { get; private set; }
    public Situacao Situacao { get; private set; }
    public Motivo? Motivo { get; private set; }
    public string Regra { get; private set; } = "";
    public string? Justificativa { get; private set; }
    public DateTime? ResolvidaEm { get; private set; }

    public bool Resolvida => ResolvidaEm is not null;

    /// <summary>Quando os dois lados existem, vale o do banco: é o dinheiro que de fato se moveu.</summary>
    public decimal Valor => Extrato?.Valor ?? Lancamento!.Valor;

    public static ItemConciliado Conciliado(LinhaDoExtrato extrato, Lancamento lancamento, string regra) =>
        new() { Extrato = extrato, Lancamento = lancamento, Situacao = Situacao.Conciliada, Regra = regra };

    public static ItemConciliado Divergente(LinhaDoExtrato? extrato, Lancamento? lancamento, Motivo motivo, string regra) =>
        new() { Extrato = extrato, Lancamento = lancamento, Situacao = Situacao.Divergente, Motivo = motivo, Regra = regra };

    public static ItemConciliado SomenteNoBanco(LinhaDoExtrato extrato) =>
        new() { Extrato = extrato, Situacao = Situacao.SemPar, Motivo = Domain.Motivo.SomenteNoBanco, Regra = "Sem par" };

    public static ItemConciliado SomenteNoSistema(Lancamento lancamento) =>
        new() { Lancamento = lancamento, Situacao = Situacao.SemPar, Motivo = Domain.Motivo.SomenteNoSistema, Regra = "Sem par" };

    public void Resolver(string? justificativa, DateTime agora)
    {
        var texto = justificativa?.Trim() ?? "";
        if (texto == "")
            throw new DadoInvalidoException("A justificativa é obrigatória.");
        if (texto.Contains('\0'))
            throw new DadoInvalidoException("A justificativa tem caractere nulo.");
        if (texto.Length > TamanhoMaximoDaJustificativa)
            throw new DadoInvalidoException($"A justificativa passa de {TamanhoMaximoDaJustificativa} caracteres.");
        if (Situacao != Situacao.Divergente)
            throw new AcaoNaoPermitidaException("Só uma divergência pode ser resolvida.");
        if (Resolvida)
            throw new AcaoNaoPermitidaException("Esta divergência já foi resolvida.");

        Justificativa = texto;
        ResolvidaEm = agora;
    }

    /// <summary>Refazer a conciliação não pode apagar o que uma pessoa já justificou.</summary>
    public void HerdarResolucao(ItemConciliado anterior)
    {
        if (!anterior.Resolvida || !MesmaDivergencia(anterior)) return;
        Justificativa = anterior.Justificativa;
        ResolvidaEm = anterior.ResolvidaEm;
    }

    public bool MesmaDivergencia(ItemConciliado outro) =>
        Situacao == Situacao.Divergente && outro.Situacao == Situacao.Divergente && Motivo == outro.Motivo
        && Extrato?.Id == outro.Extrato?.Id && Lancamento?.Id == outro.Lancamento?.Id;
}
