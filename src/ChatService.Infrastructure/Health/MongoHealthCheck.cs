using ChatService.Infrastructure.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;

namespace ChatService.Infrastructure.Health;

internal sealed class MongoHealthCheck(MongoDbContext mongo) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        // Throws without a working connection; the registration's timeout bounds a server that never answers.
        await mongo.Database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: cancellationToken);

        return HealthCheckResult.Healthy();
    }
}
