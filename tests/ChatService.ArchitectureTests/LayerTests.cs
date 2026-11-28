using System.Reflection;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Architecture = ArchUnitNET.Domain.Architecture;

namespace ChatService.ArchitectureTests;

// Project references already stop Domain and Application from using the outer layers.
// These tests cover what references can't: the API project references Infrastructure so
// Program.cs can register it, but controllers and hubs must still go through Application.
public class LayerTests
{
    private static readonly Assembly Domain = typeof(Domain.Abstractions.Result).Assembly;
    private static readonly Assembly Application = typeof(Application.DependencyInjection).Assembly;
    private static readonly Assembly Infrastructure = typeof(Infrastructure.DependencyInjection).Assembly;
    private static readonly Assembly Api = typeof(Program).Assembly;

    private static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(Domain, Application, Infrastructure, Api)
        .Build();

    [Fact]
    public void Domain_Should_NotDependOnOtherLayers()
    {
        Types().That().ResideInAssembly(Domain)
            .Should().NotDependOnAny(Types().That().ResideInAssembly(Application, Infrastructure, Api))
            .Check(Architecture);
    }

    // ArchUnitNET only sees types in the loaded assemblies, so a rule against MongoDB or EF Core types
    // would pass without checking anything. The compiled references show what the Domain really uses.
    [Theory]
    [InlineData("MongoDB")]
    [InlineData("Microsoft.EntityFrameworkCore")]
    public void Domain_Should_NotReferencePersistenceLibraries(string libraryPrefix)
    {
        IEnumerable<string> references = Domain.GetReferencedAssemblies().Select(reference => reference.Name ?? string.Empty);

        Assert.DoesNotContain(references, name => name.StartsWith(libraryPrefix, StringComparison.Ordinal));
    }

    // Application uses EF Core's DbSet and LINQ through IApplicationDbContext, but the database driver,
    // provider SQL and MongoDB stay in Infrastructure.
    [Theory]
    [InlineData("Npgsql")]
    [InlineData("MongoDB")]
    public void Application_Should_NotReferenceDatabaseDrivers(string libraryPrefix)
    {
        IEnumerable<string> references = Application.GetReferencedAssemblies().Select(reference => reference.Name ?? string.Empty);

        Assert.DoesNotContain(references, name => name.StartsWith(libraryPrefix, StringComparison.Ordinal));
    }

    [Fact]
    public void Application_Should_NotDependOnInfrastructureOrApi()
    {
        Types().That().ResideInAssembly(Application)
            .Should().NotDependOnAny(Types().That().ResideInAssembly(Infrastructure, Api))
            .Check(Architecture);
    }

    [Fact]
    public void Infrastructure_Should_NotDependOnApi()
    {
        Types().That().ResideInAssembly(Infrastructure)
            .Should().NotDependOnAny(Types().That().ResideInAssembly(Api))
            .Check(Architecture);
    }

    [Fact]
    public void Controllers_Should_NotDependOnInfrastructure()
    {
        Types().That().HaveFullNameStartingWith("ChatService.API.Controllers.")
            .Should().NotDependOnAny(Types().That().ResideInAssembly(Infrastructure))
            .Check(Architecture);
    }

    [Fact]
    public void Hubs_Should_NotDependOnInfrastructure()
    {
        Types().That().HaveFullNameStartingWith("ChatService.API.Hubs.")
            .Should().NotDependOnAny(Types().That().ResideInAssembly(Infrastructure))
            .Check(Architecture);
    }
}
