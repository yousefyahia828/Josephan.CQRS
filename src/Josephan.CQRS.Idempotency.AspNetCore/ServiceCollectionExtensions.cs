using Josephan.CQRS.Idempotency.AspNetCore;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Diagnostics;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the idempotency exception handler.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
public static class IdempotencyExceptionHandlerServiceCollectionExtensions
{
    /// <summary>
    /// Maps idempotency exceptions to problem details: <c>409</c> when the command is still in progress
    /// or its claim was lost, and <c>422</c> when the key was reused with a different payload.
    /// Every other exception is left to the next handler.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Order:</b> call this <b>before</b> registering a global (catch-all) <see cref="IExceptionHandler"/>.
    /// Handlers run in registration order and the first one that handles an exception stops the chain.
    /// </para>
    /// <para>The application must also call <c>app.UseExceptionHandler()</c> and <c>AddProblemDetails()</c>.</para>
    /// </remarks>
    /// <example>
    /// <code>
    /// services.AddIdempotencyExceptionHandler();               // first: specific
    /// services.AddExceptionHandler&lt;GlobalExceptionHandler&gt;();  // then: everything else
    /// services.AddProblemDetails();
    /// </code>
    /// </example>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddIdempotencyExceptionHandler(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IExceptionHandler, IdempotencyExceptionHandler>());

        return services;
    }
}
