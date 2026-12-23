namespace CarStop.Domain.Common;

public class DomainException : Exception
{
    public int StatusCode { get; }

    public DomainException(string message, int statusCode = 400)
        : base(message)
    {
        StatusCode = statusCode;
    }

    public DomainException(string message, Exception innerException, int statusCode = 400)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }
}

public sealed class DomainValidationException : DomainException
{
    public DomainValidationException(string message)
        : base(message, 400)
    {
    }
}

public sealed class UnauthorizedDomainException : DomainException
{
    public UnauthorizedDomainException(string message = "Não autorizado.")
        : base(message, 401)
    {
    }
}

public sealed class ForbiddenDomainException : DomainException
{
    public ForbiddenDomainException(string message = "Acesso negado.")
        : base(message, 403)
    {
    }
}

public sealed class NotFoundDomainException : DomainException
{
    public NotFoundDomainException(string message)
        : base(message, 404)
    {
    }
}

public sealed class ConflictDomainException : DomainException
{
    public ConflictDomainException(string message)
        : base(message, 409)
    {
    }
}

public sealed class UnprocessableDomainException : DomainException
{
    public UnprocessableDomainException(string message)
        : base(message, 422)
    {
    }
}
