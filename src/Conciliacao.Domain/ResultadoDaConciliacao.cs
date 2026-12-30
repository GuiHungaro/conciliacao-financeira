namespace Conciliacao.Domain;

/// <summary>Uma rodada da conciliação, guardada como foi feita.</summary>
public sealed class ResultadoDaConciliacao
{
    private readonly List<ItemConciliado> _itens = [];

    private ResultadoDaConciliacao() { }

    public ResultadoDaConciliacao(DateTime criadaEm, IEnumerable<ItemConciliado> itens)
    {
        Id = Guid.CreateVersion7();
        CriadaEm = criadaEm;
        _itens.AddRange(itens);
    }

    public Guid Id { get; private set; }
    public DateTime CriadaEm { get; private set; }
    public IReadOnlyList<ItemConciliado> Itens => _itens;

    public void HerdarResolucoes(ResultadoDaConciliacao anterior)
    {
        foreach (var item in _itens)
            if (anterior._itens.Find(item.MesmaDivergencia) is { } igual)
                item.HerdarResolucao(igual);
    }
}
