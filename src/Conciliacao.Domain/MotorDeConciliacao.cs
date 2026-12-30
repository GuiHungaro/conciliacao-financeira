using Conciliacao.Domain.Regras;

namespace Conciliacao.Domain;

/// <summary>Aplica as regras na ordem recebida, da mais certa para a mais tolerante. O que sobra fica sem par.</summary>
public sealed class MotorDeConciliacao(IEnumerable<IRegraDeConciliacao> regras)
{
    private readonly IReadOnlyList<IRegraDeConciliacao> _regras = [.. regras];

    public static IReadOnlyList<IRegraDeConciliacao> RegrasPadrao(JanelaDeDatas janela) =>
    [
        new DocumentoEValorIguais(janela),
        new DocumentoEValorForaDaJanela(janela),
        new MovimentoDuplicado(),
        new DocumentoIgualComValorDiferente(),
        new ValorIgualNaJanela(janela),
    ];

    public IReadOnlyList<ItemConciliado> Conciliar(IEnumerable<LinhaDoExtrato> extrato, IEnumerable<Lancamento> lancamentos)
    {
        var mesa = new MesaDeConciliacao(extrato, lancamentos);

        foreach (var regra in _regras)
            regra.Aplicar(mesa);

        foreach (var linha in mesa.Extrato.Where(mesa.Livre).ToList())
            mesa.Registrar(ItemConciliado.SomenteNoBanco(linha));
        foreach (var lancamento in mesa.Lancamentos.Where(mesa.Livre).ToList())
            mesa.Registrar(ItemConciliado.SomenteNoSistema(lancamento));

        return mesa.Itens;
    }
}
