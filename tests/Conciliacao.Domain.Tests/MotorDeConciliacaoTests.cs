using Conciliacao.Domain.Regras;

namespace Conciliacao.Domain.Tests;

public class MotorDeConciliacaoTests
{
    private static readonly DateOnly Dia10 = new(2026, 11, 10);
    private int _sequencia;

    [Fact]
    public void Documento_e_valor_iguais_conciliam()
    {
        var item = Assert.Single(Conciliar([Banco("NF-1", 100m)], [Sistema("NF-1", 100m)]));

        Assert.Equal(Situacao.Conciliada, item.Situacao);
        Assert.Null(item.Motivo);
    }

    [Theory]
    [InlineData(3, Situacao.Conciliada, null)]
    [InlineData(-3, Situacao.Conciliada, null)]
    [InlineData(4, Situacao.Divergente, Motivo.DataForaDaJanela)]
    [InlineData(-4, Situacao.Divergente, Motivo.DataForaDaJanela)]
    public void Mesmo_documento_e_valor_dependem_da_janela(int dias, Situacao situacao, Motivo? motivo)
    {
        var item = Assert.Single(Conciliar([Banco("NF-1", 100m, dias)], [Sistema("NF-1", 100m)]));

        Assert.Equal((situacao, motivo), (item.Situacao, item.Motivo));
    }

    [Fact]
    public void Sem_documento_no_banco_o_valor_na_janela_concilia()
    {
        var item = Assert.Single(Conciliar([Banco(null, 250.90m, 3)], [Sistema("NF-2", 250.90m)]));

        Assert.Equal(Situacao.Conciliada, item.Situacao);
    }

    [Fact]
    public void Sem_documento_e_fora_da_janela_cada_um_fica_sem_par()
    {
        var itens = Conciliar([Banco(null, 250.90m, 4)], [Sistema("NF-2", 250.90m)]);

        Assert.Equal([Motivo.SomenteNoBanco, Motivo.SomenteNoSistema], itens.Select(i => i.Motivo!.Value));
        Assert.All(itens, i => Assert.Equal(Situacao.SemPar, i.Situacao));
    }

    [Fact]
    public void Um_centavo_de_diferenca_no_mesmo_documento_diverge()
    {
        var item = Assert.Single(Conciliar([Banco("NF-3", 99.99m)], [Sistema("NF-3", 100m)]));

        Assert.Equal((Situacao.Divergente, Motivo.ValorDiferente), (item.Situacao, item.Motivo!.Value));
    }

    [Fact]
    public void Entrada_e_saida_de_mesmo_valor_nao_conciliam()
    {
        var itens = Conciliar([Banco(null, 100m)], [Sistema(null, -100m)]);

        Assert.All(itens, i => Assert.Equal(Situacao.SemPar, i.Situacao));
    }

    [Fact]
    public void Linha_repetida_no_banco_e_duplicada_e_nao_toma_o_par_de_outro_lancamento()
    {
        var itens = Conciliar(
            [Banco("NF-4", 80m), Banco("NF-4", 80m)],
            [Sistema("NF-4", 80m), Sistema("NF-5", 80m)]);

        Assert.Equal(1, itens.Count(i => i.Situacao == Situacao.Conciliada));
        Assert.Equal(1, itens.Count(i => i.Motivo == Motivo.Duplicada && i.Extrato is not null));
        Assert.Equal("NF-5", Assert.Single(itens, i => i.Motivo == Motivo.SomenteNoSistema).Lancamento!.Documento);
    }

    [Fact]
    public void Lancamento_repetido_no_sistema_e_duplicado()
    {
        var itens = Conciliar([Banco("NF-4", 80m)], [Sistema("NF-4", 80m), Sistema("NF-4", 80m)]);

        Assert.NotNull(Assert.Single(itens, i => i.Motivo == Motivo.Duplicada).Lancamento);
    }

    [Fact]
    public void Parcelas_com_o_mesmo_documento_e_valor_conciliam_uma_a_uma()
    {
        var itens = Conciliar(
            [Banco("CT-1", 500m), Banco("CT-1", 500m, 1)],
            [Sistema("CT-1", 500m), Sistema("CT-1", 500m, 1)]);

        Assert.Equal(2, itens.Count);
        Assert.All(itens, i => Assert.Equal(i.Extrato!.Data, i.Lancamento!.Data));
    }

    [Fact]
    public void Entre_dois_candidatos_vence_a_data_mais_proxima()
    {
        var itens = Conciliar([Banco(null, 70m, 2)], [Sistema("A", 70m), Sistema("B", 70m, 2)]);

        Assert.Equal("B", Assert.Single(itens, i => i.Situacao == Situacao.Conciliada).Lancamento!.Documento);
    }

    [Fact]
    public void Sem_movimentos_nao_ha_itens() => Assert.Empty(Conciliar([], []));

    [Fact]
    public void Cada_movimento_aparece_uma_unica_vez()
    {
        LinhaDoExtrato[] extrato = [Banco("A", 10m), Banco("A", 10m), Banco("A", 11m), Banco(null, 10m), Banco("B", 5m, 9)];
        Lancamento[] lancamentos = [Sistema("A", 10m), Sistema("A", 12m), Sistema("B", 5m), Sistema(null, 10m), Sistema("C", 1m)];

        var itens = Conciliar(extrato, lancamentos);

        Assert.Equal(extrato.Select(e => e.Id).Order(), itens.Where(i => i.Extrato is not null).Select(i => i.Extrato!.Id).Order());
        Assert.Equal(lancamentos.Select(l => l.Id).Order(), itens.Where(i => i.Lancamento is not null).Select(i => i.Lancamento!.Id).Order());
    }

    [Fact]
    public void Regra_nova_entra_sem_mudar_o_motor()
    {
        var motor = new MotorDeConciliacao([new TarifaDoBanco(), .. MotorDeConciliacao.RegrasPadrao(JanelaDeDatas.Padrao)]);

        var item = Assert.Single(motor.Conciliar([Banco("TARIFA", -12m)], []));

        Assert.Equal("Tarifa do banco", item.Regra);
    }

    private sealed class TarifaDoBanco : IRegraDeConciliacao
    {
        public string Nome => "Tarifa do banco";

        public void Aplicar(MesaDeConciliacao mesa)
        {
            foreach (var linha in mesa.Extrato.Where(l => mesa.Livre(l) && l.Documento == "TARIFA").ToList())
                mesa.Registrar(ItemConciliado.Divergente(linha, null, Motivo.SomenteNoBanco, Nome));
        }
    }

    private static IReadOnlyList<ItemConciliado> Conciliar(LinhaDoExtrato[] extrato, Lancamento[] lancamentos) =>
        new MotorDeConciliacao(MotorDeConciliacao.RegrasPadrao(JanelaDeDatas.Padrao)).Conciliar(extrato, lancamentos);

    private LinhaDoExtrato Banco(string? documento, decimal valor, int dias = 0) =>
        new($"B{++_sequencia}", Dia10.AddDays(dias), documento, "Banco", valor);

    private Lancamento Sistema(string? documento, decimal valor, int dias = 0) =>
        new($"S{++_sequencia}", Dia10.AddDays(dias), documento, "Sistema", valor);
}
