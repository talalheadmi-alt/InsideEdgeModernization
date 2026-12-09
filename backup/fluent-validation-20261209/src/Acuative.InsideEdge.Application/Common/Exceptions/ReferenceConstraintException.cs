namespace Acuative.InsideEdge.Application.Common.Exceptions;

public sealed class ReferenceConstraintException(string message, Exception? innerException = null)
    : Exception(message, innerException);
