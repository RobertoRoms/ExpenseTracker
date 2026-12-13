using ExpenseTracker.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Http;

/// <summary>Single place where application error types become HTTP status codes (RFC 7807 ProblemDetails).</summary>
public static class OperationResultExtensions
{
    public static ActionResult ToProblem<T>(this ControllerBase controller, OperationResult<T> result)
    {
        var (statusCode, title) = result.ErrorType switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Validation failed"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Resource not found"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error")
        };

        return controller.Problem(detail: result.Error, statusCode: statusCode, title: title);
    }
}
