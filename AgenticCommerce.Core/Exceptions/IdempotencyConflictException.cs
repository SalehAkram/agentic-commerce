namespace AgenticCommerce.Core.Exceptions;

public sealed class IdempotencyConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException)
{
}
