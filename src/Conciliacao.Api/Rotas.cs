using Conciliacao.Application;
using Conciliacao.Domain;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Conciliacao.Api;

public static class Rotas
{
    public static void MapConciliacao(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").ProducesProblem(400);

        api.MapPost("/extrato/importacoes", (PedidoDeImportacao pedido, Importar importar, CancellationToken ct) =>
                importar.ExtratoAsync(new(pedido.De, pedido.Ate), ct))
            .WithSummary("Busca o extrato no banco. Repetir não duplica.").ProducesProblem(503);

        api.MapPost("/lancamentos/importacoes", (List<LancamentoRecebido?> lancamentos, Importar importar, CancellationToken ct) =>
                importar.LancamentosAsync([.. lancamentos.Select(l => l?.ParaDominio() ?? throw new DadoInvalidoException("A lista tem um lançamento vazio."))], ct))
            .WithSummary("Recebe os lançamentos do sistema. Repetir não duplica.");

        api.MapPost("/conciliacoes", async (Conciliar conciliar, CancellationToken ct) =>
            {
                var resposta = ConciliacaoResposta.De(await conciliar.ExecutarAsync(ct));
                return TypedResults.Created($"/api/conciliacoes/{resposta.Id}", resposta);
            })
            .WithSummary("Cruza o extrato com os lançamentos.");

        api.MapGet("/conciliacoes/ultima", async Task<Results<Ok<ConciliacaoResposta>, NoContent>> (IRepositorioDeConciliacao repositorio, CancellationToken ct) =>
                await repositorio.ObterUltimaAsync(ct) is { } ultima
                    ? TypedResults.Ok(ConciliacaoResposta.De(ultima))
                    : TypedResults.NoContent())
            .WithSummary("A conciliação mais recente, ou 204 quando ainda não há nenhuma.");

        api.MapGet("/conciliacoes/{id:guid}", async (Guid id, IRepositorioDeConciliacao repositorio, CancellationToken ct) =>
                Responder(await repositorio.ObterAsync(id, ct)))
            .WithSummary("Uma conciliação com o resumo e os itens.").ProducesProblem(404);

        api.MapPost("/conciliacoes/{id:guid}/itens/{itemId:guid}/resolucao",
                async (Guid id, Guid itemId, PedidoDeResolucao pedido, ResolverDivergencia resolver, CancellationToken ct) =>
                    ItemResposta.De(await resolver.ExecutarAsync(id, itemId, pedido.Justificativa, ct)))
            .WithSummary("Resolve uma divergência com justificativa.").ProducesProblem(404).ProducesProblem(409);
    }

    private static Ok<ConciliacaoResposta> Responder(ResultadoDaConciliacao? conciliacao) => conciliacao is null
        ? throw new NaoEncontradoException("Conciliação não encontrada.")
        : TypedResults.Ok(ConciliacaoResposta.De(conciliacao));
}
