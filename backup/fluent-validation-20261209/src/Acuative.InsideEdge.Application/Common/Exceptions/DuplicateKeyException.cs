namespace Acuative.InsideEdge.Application.Common.Exceptions;

public sealed class DuplicateKeyException(string message, Exception? innerException = null)
    : Exception(message, innerException);
