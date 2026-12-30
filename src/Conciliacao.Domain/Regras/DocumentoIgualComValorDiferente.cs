namespace Conciliacao.Domain.Regras;

public sealed class DocumentoIgualComValorDiferente : IRegraDeConciliacao
{
    public string Nome => "Mesmo documento, valor diferente";

    public void Aplicar(MesaDeConciliacao mesa) => mesa.Parear(
        (e, l) => e.MesmoDocumento(l) && !e.MesmoValor(l),
        (e, l) => ItemConciliado.Divergente(e, l, Motivo.ValorDiferente, Nome));
}
