namespace Conciliacao.Domain.Regras;

/// <summary>Quantos dias o banco pode levar para compensar o que o sistema já registrou.</summary>
public sealed record JanelaDeDatas(int Dias)
{
    public static readonly JanelaDeDatas Padrao = new(3);

    public bool Contem(Movimento um, Movimento outro) => um.DiasDeDiferenca(outro) <= Dias;
}
