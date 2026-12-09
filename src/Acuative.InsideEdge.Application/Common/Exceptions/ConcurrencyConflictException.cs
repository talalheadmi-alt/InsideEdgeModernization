namespace Acuative.InsideEdge.Application.Common.Exceptions;

public sealed class ConcurrencyConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException);
