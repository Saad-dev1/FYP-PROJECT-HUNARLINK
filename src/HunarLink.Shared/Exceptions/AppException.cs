using System.Net;

namespace HunarLink.Shared.Exceptions;

/// <summary>
/// Base exception for expected, user-facing failures (bad credentials,
/// not found, validation). The API's global exception middleware maps
/// <see cref="StatusCode"/> straight onto the HTTP response so services
/// don't need to know about ASP.NET Core at all.
/// </summary>
public class AppException : Exception
{
    public HttpStatusCode StatusCode { get; }

    public AppException(string message, HttpStatusCode statusCode = HttpStatusCode.BadRequest)
        : base(message)
    {
        StatusCode = statusCode;
    }
}

public class UnauthorizedAppException : AppException
{
    public UnauthorizedAppException(string message = "Invalid email/phone or password.")
        : base(message, HttpStatusCode.Unauthorized) { }
}

public class NotFoundAppException : AppException
{
    public NotFoundAppException(string message = "The requested resource was not found.")
        : base(message, HttpStatusCode.NotFound) { }
}

public class ConflictAppException : AppException
{
    public ConflictAppException(string message)
        : base(message, HttpStatusCode.Conflict) { }
}

public class ForbiddenAppException : AppException
{
    public ForbiddenAppException(string message = "You don't have access to this resource.")
        : base(message, HttpStatusCode.Forbidden) { }
}
