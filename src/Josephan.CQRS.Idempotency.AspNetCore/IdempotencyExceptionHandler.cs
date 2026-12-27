using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace Josephan.CQRS.Idempotency.AspNetCore;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class IdempotencyExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // The exception messages name internal command types, so clients get fixed texts.
        (int Status, string Detail)? problem = exception switch
        {
            IdempotencyInProgressException => (
                StatusCodes.Status409Conflict,
                "A request with this idempotency key is still being processed. Retry later."),
            IdempotencyClaimLostException => (
                StatusCodes.Status409Conflict,
                "The request took too long and was not applied by this attempt. Retry it."),
            IdempotencyKeyMismatchException => (
                StatusCodes.Status422UnprocessableEntity,
                "This idempotency key was already used with a different request."),
            _ => null
        };

        // Not an idempotency error: the next handler decides.
        if (problem is not { } found)
        {
            return false;
        }

        await Results.Problem(found.Detail, statusCode: found.Status).ExecuteAsync(httpContext);
        return true;
    }
}
