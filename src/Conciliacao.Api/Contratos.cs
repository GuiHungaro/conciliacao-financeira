using Conciliacao.Domain;

namespace Conciliacao.Api;

public sealed record PedidoDeImportacao(DateOnly De, DateOnly Ate);

public sealed record LancamentoRecebido(string Id, DateOnly Data, string? Documento, string Descricao, decimal Valor)
{
    public Lancamento ParaDominio() => new(Id, Data, Documento, Descricao, Valor);
}

public sealed record PedidoDeResolucao(string? Justificativa);

public sealed record MovimentoResposta(string IdExterno, DateOnly Data, string Documento, string Descricao, decimal Valor)
{
    public static MovimentoResposta? De(Movimento? m) => m is null ? null : new(m.IdExterno, m.Data, m.Documento, m.Descricao, m.Valor);
}

public sealed record ItemResposta(
    Guid Id, Situacao Situacao, Motivo? Motivo, string Regra, MovimentoResposta? Extrato, MovimentoResposta? Lancamento,
    string? Justificativa, DateTime? ResolvidaEm)
{
    public static ItemResposta De(ItemConciliado i) => new(i.Id, i.Situacao, i.Motivo, i.Regra,
        MovimentoResposta.De(i.Extrato), MovimentoResposta.De(i.Lancamento), i.Justificativa, i.ResolvidaEm);
}

/// <summary>Quantidade de itens e soma dos valores, sem sinal.</summary>
public sealed record Total(int Quantidade, decimal Valor)
{
    public static Total De(IEnumerable<ItemConciliado> itens)
    {
        var lista = itens.ToList();
        return new(lista.Count, lista.Sum(i => Math.Abs(i.Valor)));
    }
}

public sealed record Resumo(Total Conciliado, Total Divergente, Total Resolvido, Total SemPar);

public sealed record ConciliacaoResposta(Guid Id, DateTime CriadaEm, Resumo Resumo, IReadOnlyList<ItemResposta> Itens)
{
    public static ConciliacaoResposta De(ResultadoDaConciliacao c) => new(c.Id, c.CriadaEm,
        new(Total.De(c.Itens.Where(i => i.Situacao == Situacao.Conciliada)),
            Total.De(c.Itens.Where(i => i.Situacao == Situacao.Divergente && !i.Resolvida)),
            Total.De(c.Itens.Where(i => i.Resolvida)),
            Total.De(c.Itens.Where(i => i.Situacao == Situacao.SemPar))),
        [.. c.Itens.OrderBy(i => (i.Extrato as Movimento ?? i.Lancamento!).Data)
                   .ThenBy(i => (i.Extrato as Movimento ?? i.Lancamento!).IdExterno, StringComparer.Ordinal)
                   .Select(ItemResposta.De)]);
}
