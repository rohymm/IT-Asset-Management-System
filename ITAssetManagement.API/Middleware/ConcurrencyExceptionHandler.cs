using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITAssetManagement.API.Middleware
{
    // Turns a concurrency conflict into a clear 409 response
    public class ConcurrencyExceptionHandler : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            if (exception is not DbUpdateConcurrencyException)
            {
                // Not ours, let the next handler deal with it
                return false;
            }

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "The asset was changed by someone else. Please reload it and try again."
            };

            httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
            await httpContext.Response.WriteAsJsonAsync(
                problem, options: null, contentType: "application/problem+json", cancellationToken);

            return true;
        }
    }
}