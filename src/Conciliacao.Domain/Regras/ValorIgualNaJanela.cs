namespace Conciliacao.Domain.Regras;

/// <summary>Para quando o banco não traz o documento do sistema: o valor e a data próxima bastam.</summary>
public sealed class ValorIgualNaJanela(JanelaDeDatas janela) : IRegraDeConciliacao
{
    public string Nome => "Valor igual em data próxima";

    public void Aplicar(MesaDeConciliacao mesa) => mesa.Parear(
        (e, l) => e.MesmoValor(l) && janela.Contem(e, l),
        (e, l) => ItemConciliado.Conciliado(e, l, Nome));
}
