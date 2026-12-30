namespace Conciliacao.Domain.Tests;

public class ItemConciliadoTests
{
    private static readonly DateTime Agora = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly LinhaDoExtrato Linha = new("B1", new(2026, 11, 10), "NF-1", "Banco", 90m);
    private static readonly Lancamento Registro = new("S1", new(2026, 11, 10), "NF-1", "Sistema", 100m);

    [Fact]
    public void Divergencia_com_justificativa_fica_resolvida()
    {
        var item = Divergencia();

        item.Resolver("  Desconto combinado  ", Agora);

        Assert.True(item.Resolvida);
        Assert.Equal("Desconto combinado", item.Justificativa);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Sem_justificativa_nao_resolve(string? justificativa) =>
        Assert.Throws<DadoInvalidoException>(() => Divergencia().Resolver(justificativa, Agora));

    [Fact]
    public void Nao_resolve_duas_vezes()
    {
        var item = Divergencia();
        item.Resolver("Desconto", Agora);

        Assert.Throws<AcaoNaoPermitidaException>(() => item.Resolver("Outra", Agora));
    }

    [Fact]
    public void Item_conciliado_nao_se_resolve() =>
        Assert.Throws<AcaoNaoPermitidaException>(() => ItemConciliado.Conciliado(Linha, Registro, "regra").Resolver("x", Agora));

    [Fact]
    public void Fracao_de_centavo_e_recusada() =>
        Assert.Throws<DadoInvalidoException>(() => new LinhaDoExtrato("B2", new(2026, 11, 10), null, "Banco", 10.001m));

    private static ItemConciliado Divergencia() => ItemConciliado.Divergente(Linha, Registro, Motivo.ValorDiferente, "regra");
}
