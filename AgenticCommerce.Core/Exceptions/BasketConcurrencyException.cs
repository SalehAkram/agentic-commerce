namespace AgenticCommerce.Core.Exceptions;

public sealed class BasketConcurrencyException(Exception innerException)
    : Exception("The basket changed while this operation was being processed. Reload the basket before trying again.", innerException)
{
}
