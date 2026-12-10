using FluentValidation;
using Mediator;

namespace WeatherExplorer.Api.Application.Common.Behaviors;

/// <summary>
/// Centralized validation step in the Mediator pipeline: every command and query passes through here before its handler.
/// All registered FluentValidation validators for the message run (async rules included, e.g. location existence checks);
/// failures are aggregated and thrown as one <see cref="ValidationException"/>, which Presentation maps to HTTP 400
/// with a field-keyed error dictionary. Handlers therefore only ever see valid input.
/// </summary>
/// <typeparam name="TMessage">Command or query type.</typeparam>
/// <typeparam name="TResponse">Handler response type.</typeparam>
/// <param name="validators">Validators registered for <typeparamref name="TMessage"/>; may be empty.</param>
public sealed class ValidationBehavior<TMessage, TResponse>(IEnumerable<IValidator<TMessage>> validators)
    : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    /// <summary>Validates the message, short-circuiting with an exception before the handler runs when invalid.</summary>
    /// <param name="message">Incoming command or query.</param>
    /// <param name="next">Continuation to the next behavior or the handler.</param>
    /// <param name="cancellationToken">Request cancellation token, honoured by async validators.</param>
    /// <returns>The handler response when the message is valid.</returns>
    /// <exception cref="ValidationException">Thrown when any validator reports a failure.</exception>
    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken)
    {
        var failures = new List<FluentValidation.Results.ValidationFailure>();
        foreach (var validator in validators)
        {
            // Sequential on purpose: async rules share scoped services (cache, HttpClient) and lists are tiny.
            var result = await validator.ValidateAsync(new ValidationContext<TMessage>(message), cancellationToken);
            failures.AddRange(result.Errors);
        }

        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        return await next(message, cancellationToken);
    }
}
