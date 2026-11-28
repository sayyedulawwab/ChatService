using ChatService.Application.Exceptions;
using ChatService.Domain.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace ChatService.API.Extensions;

public static class ErrorMappingExtensions
{
    public static IActionResult ToActionResult(this Error error)
    {
        return error.code switch
        {
            HttpResponseStatusCodes.NotFound => new NotFoundObjectResult(error),
            HttpResponseStatusCodes.BadRequest => new BadRequestObjectResult(error),
            HttpResponseStatusCodes.Unauthorized => new UnauthorizedObjectResult(error),
            HttpResponseStatusCodes.Forbidden => new ObjectResult(error) { StatusCode = StatusCodes.Status403Forbidden },
            HttpResponseStatusCodes.Conflict => new ConflictObjectResult(error),
            HttpResponseStatusCodes.InternalServerError => new ObjectResult(error)
            {
                StatusCode = StatusCodes.Status500InternalServerError
            },
            _ => new ObjectResult(error) { StatusCode = StatusCodes.Status500InternalServerError }
        };
    }

    /// <summary>The text a hub caller sees when an invoke fails.</summary>
    public static string ToHubMessage(this Error error) =>
        error is ValidationError { Errors.Length: > 0 } validationError
            ? string.Join(" ", validationError.Errors.Select(e => e.description))
            : error.description;
}
