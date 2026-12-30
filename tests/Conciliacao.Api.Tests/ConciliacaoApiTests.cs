using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Conciliacao.Application;
using Conciliacao.Domain;
using Microsoft.AspNetCore.Mvc;

namespace Conciliacao.Api.Tests;

public sealed class ConciliacaoApiTests : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiDeTeste _api = new();
    private readonly HttpClient _http;

    public ConciliacaoApiTests() => _http = _api.CreateClient();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Importa_concilia_e_devolve_o_resumo()
    {
        var criada = await ImportarEConciliarAsync();

        var lida = await _http.GetFromJsonAsync<ConciliacaoResposta>($"/api/conciliacoes/{criada.Id}", Json);

        Assert.Equal(new Resumo(new(1, 100m), new(1, 190m), new(0, 0m), new(2, 62.50m)), lida!.Resumo);
        Assert.Equal(4, lida.Itens.Count);
    }

    [Fact]
    public async Task Repetir_a_importacao_nao_duplica()
    {
        Assert.Equal(new ResultadoDaImportacao(3, 3, 0), await LerAsync<ResultadoDaImportacao>(await ImportarExtratoAsync()));
        Assert.Equal(new ResultadoDaImportacao(3, 0, 3), await LerAsync<ResultadoDaImportacao>(await ImportarExtratoAsync()));
    }

    [Fact]
    public async Task O_mesmo_lancamento_duas_vezes_no_mesmo_envio_entra_uma_vez()
    {
        LancamentoRecebido repetido = new("L1", new(2026, 11, 3), "NF-1", "Venda", 100m);

        var resposta = await _http.PostAsJsonAsync("/api/lancamentos/importacoes", new[] { repetido, repetido });

        Assert.Equal(new ResultadoDaImportacao(2, 1, 1), await LerAsync<ResultadoDaImportacao>(resposta));
    }

    [Fact]
    public async Task Falha_passageira_do_banco_e_repetida_ate_dar_certo()
    {
        _api.Banco.Responder(HttpStatusCode.BadGateway);
        _api.Banco.Demorar();

        Assert.Equal(HttpStatusCode.OK, (await ImportarExtratoAsync()).StatusCode);
        Assert.Equal(3, _api.Banco.Chamadas);
    }

    [Fact]
    public async Task Banco_fora_do_ar_responde_503_com_explicacao_e_nao_grava_nada()
    {
        _api.Banco.Responder(HttpStatusCode.ServiceUnavailable, vezes: 3);

        await ConferirErroAsync(await ImportarExtratoAsync(), HttpStatusCode.ServiceUnavailable, "3 tentativas");

        Assert.Equal(new ResultadoDaImportacao(3, 3, 0), await LerAsync<ResultadoDaImportacao>(await ImportarExtratoAsync()));
    }

    [Fact]
    public async Task Recusa_do_banco_nao_e_repetida()
    {
        _api.Banco.Responder(HttpStatusCode.Unauthorized);

        await ConferirErroAsync(await ImportarExtratoAsync(), HttpStatusCode.ServiceUnavailable, "não dá para usar");
        Assert.Equal(1, _api.Banco.Chamadas);
    }

    [Fact]
    public async Task Extrato_ilegivel_responde_503()
    {
        _api.Banco.Extrato = "<html>manutenção</html>";

        await ConferirErroAsync(await ImportarExtratoAsync(), HttpStatusCode.ServiceUnavailable, "Nada foi importado");
    }

    [Fact]
    public async Task Resolver_grava_a_justificativa_e_sai_da_conta_de_divergentes()
    {
        var conciliacao = await ImportarEConciliarAsync();

        var resposta = await ResolverAsync(conciliacao, Divergente(conciliacao), "Desconto de 10 reais combinado");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var lida = await _http.GetFromJsonAsync<ConciliacaoResposta>("/api/conciliacoes/ultima", Json);
        Assert.Equal((0, 1), (lida!.Resumo.Divergente.Quantidade, lida.Resumo.Resolvido.Quantidade));
        Assert.Equal("Desconto de 10 reais combinado", Divergente(lida).Justificativa);
    }

    [Fact]
    public async Task Conciliar_de_novo_mantem_a_divergencia_ja_resolvida()
    {
        var primeira = await ImportarEConciliarAsync();
        await ResolverAsync(primeira, Divergente(primeira), "Desconto combinado");

        var segunda = await ConciliarAsync();

        Assert.NotEqual(primeira.Id, segunda.Id);
        Assert.Equal("Desconto combinado", Divergente(segunda).Justificativa);
    }

    [Fact]
    public async Task Resolver_sem_justificativa_responde_400_e_duas_vezes_responde_409()
    {
        var conciliacao = await ImportarEConciliarAsync();
        var item = Divergente(conciliacao);

        await ConferirErroAsync(await ResolverAsync(conciliacao, item, " "), HttpStatusCode.BadRequest, "obrigatória");
        await ResolverAsync(conciliacao, item, "Desconto");
        await ConferirErroAsync(await ResolverAsync(conciliacao, item, "Outra"), HttpStatusCode.Conflict, "já foi resolvida");
    }

    [Fact]
    public async Task Sem_nenhuma_conciliacao_a_ultima_responde_204() =>
        Assert.Equal(HttpStatusCode.NoContent, (await _http.GetAsync("/api/conciliacoes/ultima")).StatusCode);

    [Fact]
    public async Task Conciliacao_inexistente_responde_404() =>
        await ConferirErroAsync(await _http.GetAsync($"/api/conciliacoes/{Guid.NewGuid()}"), HttpStatusCode.NotFound, "não encontrada");

    [Fact]
    public async Task Saude_e_contrato_respondem()
    {
        Assert.Equal("Healthy", await _http.GetStringAsync("/health"));
        Assert.Contains("/api/conciliacoes/{id}", await _http.GetStringAsync("/openapi/v1.json"));
    }

    private async Task<ConciliacaoResposta> ImportarEConciliarAsync()
    {
        (await ImportarExtratoAsync()).EnsureSuccessStatusCode();
        (await _http.PostAsJsonAsync("/api/lancamentos/importacoes", new LancamentoRecebido[]
        {
            new("L1", new(2026, 11, 2), "NF-1", "Venda 1", 100m),
            new("L2", new(2026, 11, 4), "NF-2", "Venda 2", 200m),
            new("L3", new(2026, 11, 6), "NF-3", "Venda 3", 50m),
        })).EnsureSuccessStatusCode();
        return await ConciliarAsync();
    }

    private async Task<ConciliacaoResposta> ConciliarAsync() =>
        await LerAsync<ConciliacaoResposta>(await _http.PostAsync("/api/conciliacoes", null));

    private Task<HttpResponseMessage> ImportarExtratoAsync() =>
        _http.PostAsJsonAsync("/api/extrato/importacoes", new PedidoDeImportacao(new(2026, 11, 1), new(2026, 11, 30)));

    private Task<HttpResponseMessage> ResolverAsync(ConciliacaoResposta conciliacao, ItemResposta item, string justificativa) =>
        _http.PostAsJsonAsync($"/api/conciliacoes/{conciliacao.Id}/itens/{item.Id}/resolucao", new PedidoDeResolucao(justificativa));

    private static ItemResposta Divergente(ConciliacaoResposta c) => c.Itens.Single(i => i.Situacao == Situacao.Divergente);

    private static async Task<T> LerAsync<T>(HttpResponseMessage resposta)
    {
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<T>(Json))!;
    }

    private static async Task ConferirErroAsync(HttpResponseMessage resposta, HttpStatusCode codigo, string trecho)
    {
        Assert.Equal(codigo, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        Assert.Contains(trecho, (await resposta.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail);
    }
}
