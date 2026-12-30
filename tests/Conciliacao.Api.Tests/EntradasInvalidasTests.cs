using System.Net;
using System.Text;

namespace Conciliacao.Api.Tests;

public sealed class EntradasInvalidasTests : IDisposable
{
    private readonly ApiDeTeste _api = new();

    public void Dispose() => _api.Dispose();

    [Theory]
    [InlineData("{}")]
    [InlineData("""{ "de": "", "ate": "" }""")]
    [InlineData("""{ "de": "2026-11-01" }""")]
    [InlineData("""{ "de": "2026-11-30", "ate": "2026-11-01" }""")]
    [InlineData("""{ "de": "1900-01-01", "ate": "2026-11-30" }""")]
    public async Task Periodo_invalido_responde_400_sem_chamar_o_banco(string corpo)
    {
        await Conferir400Async("/api/extrato/importacoes", corpo);

        Assert.Equal(0, _api.Banco.Chamadas);
    }

    [Theory]
    [InlineData("[null]")]
    [InlineData("""[{ "id": "L1", "descricao": "sem data", "valor": 10 }]""")]
    [InlineData("""[{ "id": "L1", "data": "2026-11-01", "descricao": "zero", "valor": 0 }]""")]
    [InlineData("""[{ "id": "L1", "data": "2026-11-01", "descricao": "não cabe na coluna", "valor": 99999999999999999999 }]""")]
    [InlineData("""[{ "id": "L1", "data": "2026-11-01", "descricao": "nulo\u0000no texto", "valor": 10 }]""")]
    public Task Lancamento_invalido_responde_400(string corpo) => Conferir400Async("/api/lancamentos/importacoes", corpo);

    [Fact]
    public async Task Json_quebrado_responde_400_tambem_em_desenvolvimento()
    {
        _api.LancarNoPedidoInvalido = true;

        await Conferir400Async("/api/extrato/importacoes", "{ quebrado");
    }

    [Fact]
    public async Task Linha_nula_no_extrato_responde_503()
    {
        _api.Banco.Extrato = "[null]";

        var resposta = await EnviarAsync("/api/extrato/importacoes", """{ "de": "2026-11-01", "ate": "2026-11-30" }""");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, resposta.StatusCode);
    }

    private async Task Conferir400Async(string rota, string corpo)
    {
        var resposta = await EnviarAsync(rota, corpo);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
    }

    private Task<HttpResponseMessage> EnviarAsync(string rota, string corpo) =>
        _api.CreateClient().PostAsync(rota, new StringContent(corpo, Encoding.UTF8, "application/json"));
}
