namespace Conciliacao.Domain.Regras;

public sealed class DocumentoEValorForaDaJanela(JanelaDeDatas janela) : IRegraDeConciliacao
{
    public string Nome => "Documento e valor iguais, data distante";

    public void Aplicar(MesaDeConciliacao mesa) => mesa.Parear(
        (e, l) => e.MesmoDocumento(l) && e.MesmoValor(l) && !janela.Contem(e, l),
        (e, l) => ItemConciliado.Divergente(e, l, Motivo.DataForaDaJanela, Nome));
}
