using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Conciliacao.Application;
using Conciliacao.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Conciliacao.Infrastructure;

public sealed class OpcoesDoBanco
{
    public Uri Endereco { get; set; } = new("http://localhost:5080/banco-simulado/");
    public TimeSpan TempoLimite { get; set; } = TimeSpan.FromSeconds(3);
    public int Tentativas { get; set; } = 3;
    public TimeSpan EsperaInicial { get; set; } = TimeSpan.FromMilliseconds(300);
}

/// <summary>
/// Busca o extrato na API do banco. Repete só a falha passageira (rede, demora, 5xx, 408 e 429), com limite e espera crescente.
/// É seguro repetir porque a busca só lê.
/// </summary>
public sealed class FonteDoExtratoHttp(HttpClient http, IOptions<OpcoesDoBanco> opcoes, ILogger<FonteDoExtratoHttp> log) : IFonteDoExtrato
{
    private readonly OpcoesDoBanco _opcoes = opcoes.Value;

    public async Task<IReadOnlyList<LinhaDoExtrato>> BuscarAsync(Periodo periodo, CancellationToken ct)
    {
        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                return await TentarAsync(periodo, ct);
            }
            catch (Exception falha) when (Passageira(falha, ct))
            {
                log.LogWarning(falha, "Extrato: tentativa {Tentativa} de {Total} falhou", tentativa, _opcoes.Tentativas);
                if (tentativa >= _opcoes.Tentativas)
                    throw new FonteDoExtratoIndisponivelException(
                        $"O banco não respondeu depois de {tentativa} tentativas. Nada foi importado; tente de novo em alguns minutos.", falha);
                await Task.Delay(_opcoes.EsperaInicial * Math.Pow(2, tentativa - 1), ct);
            }
            catch (Exception falha) when (falha is HttpRequestException or JsonException or DadoInvalidoException)
            {
                throw new FonteDoExtratoIndisponivelException(
                    "O banco respondeu algo que não dá para usar. Nada foi importado.", falha);
            }
        }
    }

    private async Task<IReadOnlyList<LinhaDoExtrato>> TentarAsync(Periodo periodo, CancellationToken ct)
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limite.CancelAfter(_opcoes.TempoLimite);

        using var resposta = await http.GetAsync($"extrato?de={periodo.De:yyyy-MM-dd}&ate={periodo.Ate:yyyy-MM-dd}", limite.Token);
        resposta.EnsureSuccessStatusCode();
        var linhas = await resposta.Content.ReadFromJsonAsync<List<LinhaDoBanco?>>(limite.Token)
            ?? throw new JsonException("Corpo vazio.");
        return [.. linhas.Select(l => l ?? throw new JsonException("Linha nula.")).Select(l => new LinhaDoExtrato(l.Id, l.Data, l.Documento, l.Historico, l.Valor))];
    }

    private static bool Passageira(Exception falha, CancellationToken pedido) => falha switch
    {
        // Se quem chamou desistiu, não é falha do banco e não se repete.
        OperationCanceledException => !pedido.IsCancellationRequested,
        HttpRequestException { StatusCode: null } => true,
        HttpRequestException { StatusCode: HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests } => true,
        HttpRequestException { StatusCode: { } codigo } => (int)codigo >= 500,
        _ => false,
    };

    private sealed record LinhaDoBanco(string Id, DateOnly Data, string? Documento, string Historico, decimal Valor);
}
