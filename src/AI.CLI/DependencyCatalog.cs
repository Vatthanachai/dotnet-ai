static class DependencyCatalog
{
    /// <summary>
    /// Fixed packages required by command — checked BEFORE generation.
    /// Only list packages that are ALWAYS needed regardless of output (e.g. test runner).
    /// For generate, packages are inferred from the actual generated code instead.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string[]> RequiredPackages =
        new Dictionary<string, string[]>
        {
            ["test"] =
            [
                "xunit",
                "Microsoft.NET.Test.Sdk",
                "xunit.runner.visualstudio",
            ],
        };

    /// <summary>
    /// Maps a namespace prefix (from a using statement) to its NuGet package ID.
    /// BCL namespaces (System.*, Microsoft.Extensions.* in .NET 6+) are intentionally excluded.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> NamespaceToPackage =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Microsoft.EntityFrameworkCore"]         = "Microsoft.EntityFrameworkCore",
            ["MailKit"]                               = "MailKit",
            ["MimeKit"]                               = "MimeKit",
            ["Serilog"]                               = "Serilog",
            ["MediatR"]                               = "MediatR",
            ["AutoMapper"]                            = "AutoMapper",
            ["FluentValidation"]                      = "FluentValidation",
            ["Dapper"]                                = "Dapper",
            ["Newtonsoft.Json"]                       = "Newtonsoft.Json",
            ["Polly"]                                 = "Polly",
            ["StackExchange.Redis"]                   = "StackExchange.Redis",
            ["MongoDB.Driver"]                        = "MongoDB.Driver",
            ["Npgsql"]                                = "Npgsql",
            ["Microsoft.Azure.Cosmos"]                = "Microsoft.Azure.Cosmos",
            ["Azure.Storage.Blobs"]                   = "Azure.Storage.Blobs",
            ["Azure.Messaging.ServiceBus"]            = "Azure.Messaging.ServiceBus",
            ["Bogus"]                                 = "Bogus",
            ["NodaTime"]                              = "NodaTime",
            ["Humanizer"]                             = "Humanizer.Core",
        };

    /// <summary>
    /// Maps an EF Core provider method call pattern to its NuGet package.
    /// Detected from the generated code body (not usings).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> ProviderMethodToPackage =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["UseSqlServer"]        = "Microsoft.EntityFrameworkCore.SqlServer",
            ["UseSqlite"]           = "Microsoft.EntityFrameworkCore.Sqlite",
            ["UseNpgsql"]           = "Npgsql.EntityFrameworkCore.PostgreSQL",
            ["UseMySql"]            = "Pomelo.EntityFrameworkCore.MySql",
            ["UseInMemoryDatabase"] = "Microsoft.EntityFrameworkCore.InMemory",
            ["UseOracle"]           = "Oracle.EntityFrameworkCore",
        };
}
