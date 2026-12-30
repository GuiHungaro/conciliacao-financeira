namespace Conciliacao.Domain.Regras;

public sealed class DocumentoEValorIguais(JanelaDeDatas janela) : IRegraDeConciliacao
{
    public string Nome => "Documento e valor iguais";

    public void Aplicar(MesaDeConciliacao mesa) => mesa.Parear(
        (e, l) => e.MesmoDocumento(l) && e.MesmoValor(l) && janela.Contem(e, l),
        (e, l) => ItemConciliado.Conciliado(e, l, Nome));
}
