namespace Javshani.Common.Exceptions;

public class BusinessException : Exception
{
    public int StatusCode { get; }

    public BusinessException(string message, int statusCode = 400) : base(message)
    {
        StatusCode = statusCode;
    }
}

public class NotFoundException : BusinessException
{
    public NotFoundException(string entity, int id)
        : base($"{entity} ვერ მოიძებნა (ID: {id})", 404) { }

    public NotFoundException(string message)
        : base(message, 404) { }
}

public class ValidationException : BusinessException
{
    public Dictionary<string, string> Errors { get; }

    public ValidationException(Dictionary<string, string> errors)
        : base("ვალიდაციის შეცდომა", 422)
    {
        Errors = errors;
    }

    public ValidationException(string field, string error)
        : base("ვალიდაციის შეცდომა", 422)
    {
        Errors = new Dictionary<string, string> { { field, error } };
    }
}

public class ConflictException : BusinessException
{
    public ConflictException(string message)
        : base(message, 409) { }
}

public class UnauthorizedException : BusinessException
{
    public UnauthorizedException(string message = "არაავტორიზებული მოთხოვნა")
        : base(message, 401) { }
}

public class ForbiddenException : BusinessException
{
    public ForbiddenException(string message = "წვდომა აკრძალულია")
        : base(message, 403) { }
}
