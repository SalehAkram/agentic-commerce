namespace AgenticCommerce.Core.Exceptions;

public sealed class ConcurrencyConflictException(Exception innerException)
    : Exception("The data changed while this operation was being processed. Reload the latest state before trying again.", innerException)
{
}
