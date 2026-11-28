using ChatService.Application.Abstractions.Auth;
using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Application.Exceptions;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Users.Register;

internal sealed class RegisterUserCommandHandler(
    IAuthService authService,
    IApplicationDbContext dbContext,
    TimeProvider timeProvider)
    : ICommandHandler<RegisterUserCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        Result<UserName> name = UserName.Create(request.Name);
        Result<Email> email = Email.Create(request.Email);

        if (name.IsFailure || email.IsFailure)
        {
            return Result.Failure<Guid>(ValidationError.Collect(name, email));
        }

        bool emailExists = await dbContext.Users.AnyAsync(user => user.Email == email.Value, cancellationToken);

        if (emailExists)
        {
            return Result.Failure<Guid>(UserErrors.AlreadyExists);
        }

        string hashedPassword = authService.HashPassword(request.Password);

        var user = User.Create(name.Value, email.Value, hashedPassword, timeProvider.GetUtcNow().UtcDateTime);

        dbContext.Users.Add(user);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintException)
        {
            // Another request registered the same email after the check above.
            return Result.Failure<Guid>(UserErrors.AlreadyExists);
        }

        return user.Id.Value;
    }
}
