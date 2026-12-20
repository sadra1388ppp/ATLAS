using Xunit;

namespace ATLAS.ArchitectureTests;

public sealed class EfCorePersistenceRulesTests
{
    private static readonly string[] ForbiddenPersistenceMarkers =
    [
        "CommandText",
        "CreateCommand(",
        "GetDbConnection(",
        "DbCommand",
        "DbConnection",
        "DbTransaction",
        "ExecuteReaderAsync(",
        "ExecuteNonQueryAsync(",
        "ExecuteScalarAsync(",
        "FromSqlRaw(",
        "FromSqlInterpolated(",
        "ExecuteSqlRaw(",
        "ExecuteSqlInterpolated(",
        "SqlQueryRaw(",
        "ExecuteSql(",
        "FromSql(",
        "SqlQuery(",
        "SELECT ",
        "INSERT INTO ",
        "UPDATE ",
        "DELETE FROM ",
        "REPLACE INTO "
    ];

    [Fact]
    public void Runtime_source_uses_EF_Core_instead_of_raw_database_commands()
    {
        var sourceRoot = Path.Combine(
            FindRepositoryRoot(),
            "Backend",
            "src");

        var offenders = Directory
            .GetFiles(sourceRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains(
                $"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}",
                StringComparison.OrdinalIgnoreCase))
            .Where(path => !path.Contains(
                $"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}",
                StringComparison.OrdinalIgnoreCase))
            .Where(path => !path.Contains(
                $"{Path.DirectorySeparatorChar}ScaffoldPreview{Path.DirectorySeparatorChar}",
                StringComparison.OrdinalIgnoreCase))
            .SelectMany(path => File.ReadLines(path)
                .Select((line, index) => new
                {
                    Path = Path.GetRelativePath(sourceRoot, path),
                    Line = index + 1,
                    Content = line.Trim()
                }))
            .Where(item => ForbiddenPersistenceMarkers.Any(marker =>
                item.Content.Contains(marker, StringComparison.Ordinal)))
            .Select(item => $"{item.Path}:{item.Line}: {item.Content}")
            .ToArray();

        Assert.True(
            offenders.Length == 0,
            "Runtime source must use EF Core instead of raw SQL or ADO.NET commands:" +
            Environment.NewLine +
            string.Join(Environment.NewLine, offenders));
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, ".gitignore")) &&
                Directory.Exists(Path.Combine(current.FullName, "Backend")) &&
                Directory.Exists(Path.Combine(current.FullName, "Frontend")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not locate the ATLAS repository root.");
    }
}
