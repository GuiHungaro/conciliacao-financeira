using System.Data.Common;
using Conciliacao.Application;
using Conciliacao.Domain;
using Microsoft.AspNetCore.Diagnostics;

namespace Conciliacao.Api;

/// <summary>Traduz as exceções conhecidas para ProblemDetails. O resto segue como 500, sem expor detalhe interno.</summary>
public sealed class TratadorDeErros(IProblemDetailsService problemas) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception excecao, CancellationToken ct)
    {
        (int Codigo, string Titulo)? erro = excecao switch
        {
            DadoInvalidoException => (400, "Dado inválido"),
            BadHttpRequestException pedido => (pedido.StatusCode, "Pedido malformado"),
            NaoEncontradoException => (404, "Não encontrado"),
            EscritaConcorrenteException => (409, "Alteração simultânea"),
            AcaoNaoPermitidaException => (409, "Ação não permitida"),
            FonteDoExtratoIndisponivelException => (503, "Banco indisponível"),
            _ when BancoDeDadosForaDoAr(excecao) => (503, "Serviço indisponível"),
            _ => null,
        };
        if (erro is not { } e) return false;

        http.Response.StatusCode = e.Codigo;
        var detalhe = excecao switch
        {
            BadHttpRequestException => "O corpo do pedido não está no formato esperado.",
            _ when BancoDeDadosForaDoAr(excecao) => "O banco de dados não respondeu. Tente de novo em instantes.",
            _ => excecao.Message,
        };
        return await problemas.TryWriteAsync(new()
        {
            HttpContext = http,
            ProblemDetails = { Status = e.Codigo, Title = e.Titulo, Detail = detalhe },
        });
    }

    private static bool BancoDeDadosForaDoAr(Exception? excecao)
    {
        for (; excecao is not null; excecao = excecao.InnerException)
            if (excecao is DbException { IsTransient: true }) return true;
        return false;
    }
}
