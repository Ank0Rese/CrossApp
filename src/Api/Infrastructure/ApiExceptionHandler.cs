using System.Text.Json;
using Core;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Api.Infrastructure;

public sealed class ApiExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ProblemDetails? problem = exception switch
        {
            DomainException ex => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Конфлікт бізнес-правила.",
                Detail = ex.Message
            },
            BadHttpRequestException or JsonException => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Некоректний формат запиту.",
                Detail = "Перевірте структуру JSON та типи переданих полів."
            },
            ArgumentException ex => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Некоректні вхідні дані.",
                Detail = ex.Message
            },
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Внутрішня помилка сервера.",
                Detail = "Під час обробки запиту виникла неочікувана помилка."
            }
        };

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem
        });

        return true;
    }
}