using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Exceptions;

// A write broke a unique index. Handlers that can lose a race on one (register, join, invite join) catch it
// and return the matching error; any other failed write stays a 500.
public sealed class UniqueConstraintException : DbUpdateException
{
    public UniqueConstraintException()
    {
    }

    public UniqueConstraintException(string message)
        : base(message)
    {
    }

    public UniqueConstraintException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public UniqueConstraintException(string message, Exception innerException, string? constraintName)
        : base(message, innerException)
    {
        ConstraintName = constraintName;
    }

    public string? ConstraintName { get; }
}
