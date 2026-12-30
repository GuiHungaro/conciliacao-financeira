namespace Conciliacao.Domain;

/// <summary>Uma rodada da conciliação, guardada como foi feita.</summary>
public sealed class ResultadoDaConciliacao
{
    private readonly List<ItemConciliado> _itens = [];

    private ResultadoDaConciliacao() { }

    /// <summary>Uma nova rodada sucede a anterior: recebe o número seguinte e herda o que já foi justificado.</summary>
    public ResultadoDaConciliacao(DateTime criadaEm, IEnumerable<ItemConciliado> itens, ResultadoDaConciliacao? anterior = null)
    {
        Id = Guid.CreateVersion7();
        CriadaEm = criadaEm;
        _itens.AddRange(itens);
        Numero = (anterior?.Numero ?? 0) + 1;
        if (anterior is null) return;

        HerdarResolucoes(anterior);
        anterior.Versao++;
    }

    public Guid Id { get; private set; }
    public DateTime CriadaEm { get; private set; }

    /// <summary>A ordem das rodadas. É único: duas rodadas simultâneas não recebem o mesmo.</summary>
    public int Numero { get; private set; }

    /// <summary>Muda a cada resolução e quando a rodada é sucedida, para uma escrita perceber a outra.</summary>
    public int Versao { get; private set; }
    public IReadOnlyList<ItemConciliado> Itens => _itens;

    public void Resolver(ItemConciliado item, string? justificativa, DateTime agora)
    {
        item.Resolver(justificativa, agora);
        Versao++;
    }

    private void HerdarResolucoes(ResultadoDaConciliacao anterior)
    {
        foreach (var item in _itens)
            if (anterior._itens.Find(item.MesmaDivergencia) is { } igual)
                item.HerdarResolucao(igual);
    }
}
