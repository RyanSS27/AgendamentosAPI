using System.Diagnostics;
using AgendamentosAPI.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgendamentosAPI.Adapters.Infrastructure;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        // Loga erros críticos com o traceId para rastreabilidade, mas não expõe ao cliente
        if (exception is not (NotFoundException or DomainException or ConflictException or BadHttpRequestException))
        {
            logger.LogError(exception, "Erro não tratado capturado. TraceId: {TraceId}", traceId);
        }

        var (statusCode, title, detail) = exception switch
        {
            NotFoundException ex => (
                StatusCodes.Status404NotFound,
                "Recurso não encontrado",
                ex.Message
            ),
            DomainException ex => (
                StatusCodes.Status400BadRequest,
                "Regra de negócio violada",
                ex.Message
            ),
            ConflictException ex => (
                StatusCodes.Status409Conflict,
                "Conflito de regra de negócio",
                ex.Message
            ),
            BadHttpRequestException => (
                StatusCodes.Status400BadRequest,
                "Requisição malformada",
                "O corpo da requisição contém JSON inválido ou datas fora do padrão ISO 8601 (ex: 2026-11-13T14:30:00-03:00)."
            ),
            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Conflito de concorrência",
                "O registro foi alterado ou removido por outro processo simultaneamente. Recarregue os dados e tente novamente."
            ),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Erro interno do servidor",
                "Ocorreu um erro inesperado. Informe o código de rastreamento (traceId) ao suporte."
            )
        };

        httpContext.Response.StatusCode = statusCode;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path,
            Extensions =
            {
                ["traceId"] = traceId
            }
        };

        if (exception is ConflictException conflictException)
        {
            foreach (var entry in conflictException.Details)
            {
                problemDetails.Extensions[entry.Key] = entry.Value;
            }
        }

        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}