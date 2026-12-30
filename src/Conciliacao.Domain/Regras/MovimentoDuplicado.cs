namespace Conciliacao.Domain.Regras;

/// <summary>Sobrou um movimento com o documento e o valor de outro do mesmo lado: é a mesma operação, repetida.</summary>
public sealed class MovimentoDuplicado : IRegraDeConciliacao
{
    public string Nome => "Repetida no mesmo lado";

    public void Aplicar(MesaDeConciliacao mesa)
    {
        foreach (var linha in Repetidos(mesa.Extrato, mesa))
            mesa.Registrar(ItemConciliado.Divergente(linha, null, Motivo.Duplicada, Nome));
        foreach (var lancamento in Repetidos(mesa.Lancamentos, mesa))
            mesa.Registrar(ItemConciliado.Divergente(null, lancamento, Motivo.Duplicada, Nome));
    }

    private static List<T> Repetidos<T>(IReadOnlyList<T> lado, MesaDeConciliacao mesa) where T : Movimento =>
        lado.Where((movimento, posicao) => mesa.Livre(movimento)
                && lado.Where((outro, i) => i != posicao && (i < posicao || !mesa.Livre(outro)))
                       .Any(outro => outro.MesmoDocumento(movimento) && outro.MesmoValor(movimento)))
            .ToList();
}
