namespace ChatService.Infrastructure.Data;

public sealed class MongoDatabaseOptions
{
    public const string SectionName = "MongoDatabaseOptions";

    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
}
