using AmeSensible.Application.Common;
using AmeSensible.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AmeSensible.Api.Middlewares;

/// <summary>
/// Maps the domain and application exceptions to ProblemDetails responses.
/// The <c>code</c> extension is a stable key the UI translates.
/// </summary>
public sealed class ApplicationExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, code) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "not-found"),
            ForbiddenAccessException e => (StatusCodes.Status403Forbidden, e.Code),
            DomainForbiddenException e => (StatusCodes.Status403Forbidden, e.Code),
            ConflictException e => (StatusCodes.Status409Conflict, e.Code),
            DomainException e => (StatusCodes.Status422UnprocessableEntity, e.Code),
            _ => (0, null),
        };
        if (status == 0)
            return false;

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = exception.Message,
                Extensions = { ["code"] = code },
            },
            Exception = exception,
        });
    }
}
