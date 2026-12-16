namespace AgenticCommerce.Core.Exceptions;

public sealed class ModelServiceException(bool isTimeout, Exception? innerException = null)
    : Exception(isTimeout ? "The language model took too long to respond." : "The language model service could not provide an answer.", innerException)
{
    public bool IsTimeout { get; } = isTimeout;
}
