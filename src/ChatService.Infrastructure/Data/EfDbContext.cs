using ChatService.Application.Exceptions;
using ChatService.Domain.Abstractions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ChatService.Infrastructure.Data;

public sealed class EfDbContext : DbContext, IUnitOfWork
{
    public EfDbContext(DbContextOptions options) : base(options)
    {
    }

    /// <summary>
    /// Translates a lost race (a row changed or deleted by another request, or a unique index
    /// rejecting a concurrent insert) into <see cref="ConcurrencyException"/>, so handlers can
    /// return a result without depending on EF Core or Npgsql.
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
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConcurrencyException("A concurrent request already stored the same data.", ex);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EfDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }
}
