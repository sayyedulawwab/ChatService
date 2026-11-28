namespace ChatService.Domain.Abstractions;

public record Error(string name, string description, HttpResponseStatusCodes code)
{
    public static readonly Error None = new(string.Empty, string.Empty, HttpResponseStatusCodes.InternalServerError);

    public static readonly Error NullValue = new("Error.NullValue", "Null value was provided", HttpResponseStatusCodes.BadRequest);

    public static Error InternalServerError(string name, string description) =>
       new(name, description, HttpResponseStatusCodes.InternalServerError);

    public static Error NotFound(string name, string description) =>
        new(name, description, HttpResponseStatusCodes.NotFound);

    public static Error BadRequest(string name, string description) =>
        new(name, description, HttpResponseStatusCodes.BadRequest);

    public static Error Conflict(string name, string description) =>
        new(name, description, HttpResponseStatusCodes.Conflict);

    public static Error Unauthorized(string name, string description) =>
        new(name, description, HttpResponseStatusCodes.Unauthorized);

    public static Error Forbidden(string name, string description) =>
        new(name, description, HttpResponseStatusCodes.Forbidden);
}