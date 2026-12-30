namespace Conciliacao.Domain.Regras;

/// <summary>
/// Os movimentos sobre a mesa. Garante que cada um seja usado uma vez só, para nenhuma regra precisar cuidar disso.
/// </summary>
public sealed class MesaDeConciliacao
{
    private readonly HashSet<Movimento> _usados = [];
    private readonly List<ItemConciliado> _itens = [];

    public MesaDeConciliacao(IEnumerable<LinhaDoExtrato> extrato, IEnumerable<Lancamento> lancamentos)
    {
        // A ordem fixa faz a mesma entrada dar sempre o mesmo resultado.
        Extrato = [.. extrato.OrderBy(l => l.Data).ThenBy(l => l.IdExterno, StringComparer.Ordinal)];
        Lancamentos = [.. lancamentos.OrderBy(l => l.Data).ThenBy(l => l.IdExterno, StringComparer.Ordinal)];
    }

    public IReadOnlyList<LinhaDoExtrato> Extrato { get; }
    public IReadOnlyList<Lancamento> Lancamentos { get; }
    public IReadOnlyList<ItemConciliado> Itens => _itens;

    public bool Livre(Movimento movimento) => !_usados.Contains(movimento);

    public void Registrar(ItemConciliado item)
    {
        if (item.Extrato is { } extrato) Usar(extrato);
        if (item.Lancamento is { } lancamento) Usar(lancamento);
        _itens.Add(item);
    }

    /// <summary>Forma os pares que atendem ao critério, dos mais próximos na data para os mais distantes.</summary>
    public void Parear(
        Func<LinhaDoExtrato, Lancamento, bool> criterio,
        Func<LinhaDoExtrato, Lancamento, ItemConciliado> resultado)
    {
        var candidatos =
            from extrato in Extrato.Where(Livre)
            from lancamento in Lancamentos.Where(Livre)
            where criterio(extrato, lancamento)
            orderby extrato.DiasDeDiferenca(lancamento)
            select (extrato, lancamento);

        foreach (var (extrato, lancamento) in candidatos.ToList())
            if (Livre(extrato) && Livre(lancamento))
                Registrar(resultado(extrato, lancamento));
    }

    private void Usar(Movimento movimento)
    {
        if (!_usados.Add(movimento))
            throw new InvalidOperationException($"O movimento {movimento.IdExterno} já tem resultado.");
    }
}
