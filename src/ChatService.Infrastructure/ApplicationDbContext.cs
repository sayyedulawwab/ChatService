using ChatService.Application.Abstractions.Data;
using ChatService.Application.Exceptions;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace ChatService.Infrastructure;

public sealed class ApplicationDbContext(DbContextOptions options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Room> Rooms => Set<Room>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);

        if (Database.CurrentTransaction is not null)
        {
            return await operation(cancellationToken);
        }

        // Disposing without a commit rolls back, so an exception from the operation undoes all of it.
        await using IDbContextTransaction transaction = await Database.BeginTransactionAsync(cancellationToken);

        TResult result = await operation(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return result;
    }

    /// <summary>
    /// Translates a lost race into an Application exception, so handlers can return a result without
    /// depending on EF Core's or Npgsql's exception types: a row changed or deleted by another request
    /// becomes <see cref="ConcurrencyException"/>, and a unique index rejecting a concurrent insert
    /// becomes <see cref="UniqueConstraintException"/>.
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyException("The data was changed by another request.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgresException)
        {
            throw new UniqueConstraintException("A unique constraint was violated.", ex, postgresException.ConstraintName);
        }
    }
}
