using System.Text.Json;
using System.Xml.Linq;
using Xunit;

namespace ATLAS.ArchitectureTests;

public sealed class ProjectReferenceRulesTests
{
    [Fact]
    public void Application_references_Domain_and_Contracts()
    {
        AssertProjectReferences(
            "Backend/src/ATLAS.Application/ATLAS.Application.csproj",
            "..\\ATLAS.Domain\\ATLAS.Domain.csproj",
            "..\\ATLAS.Contracts\\ATLAS.Contracts.csproj");
    }

    [Fact]
    public void Domain_has_no_project_references()
    {
        AssertProjectReferences("Backend/src/ATLAS.Domain/ATLAS.Domain.csproj");
    }

    [Fact]
    public void Infrastructure_references_only_inner_layers_and_Contracts()
    {
        AssertProjectReferences(
            "Backend/src/ATLAS.Infrastructure/ATLAS.Infrastructure.csproj",
            "..\\ATLAS.Application\\ATLAS.Application.csproj",
            "..\\ATLAS.Domain\\ATLAS.Domain.csproj",
            "..\\ATLAS.Contracts\\ATLAS.Contracts.csproj");
    }

    [Fact]
    public void Api_references_only_Application_and_Infrastructure()
    {
        AssertProjectReferences(
            "Backend/src/ATLAS.Api/ATLAS.Api.csproj",
            "..\\ATLAS.Application\\ATLAS.Application.csproj",
            "..\\ATLAS.Infrastructure\\ATLAS.Infrastructure.csproj");
    }

    [Fact]
    public void Worker_references_only_Application_Infrastructure_and_Contracts()
    {
        AssertProjectReferences(
            "Backend/src/ATLAS.Worker/ATLAS.Worker.csproj",
            "..\\ATLAS.Application\\ATLAS.Application.csproj",
            "..\\ATLAS.Infrastructure\\ATLAS.Infrastructure.csproj",
            "..\\ATLAS.Contracts\\ATLAS.Contracts.csproj");
    }

    [Fact]
    public void Contracts_has_no_project_references()
    {
        AssertProjectReferences("Backend/src/ATLAS.Contracts/ATLAS.Contracts.csproj");
    }

    [Fact]
    public void Desktop_has_no_backend_project_references()
    {
        AssertProjectReferences("Frontend/ATLAS.Desktop/ATLAS.Desktop.csproj");
    }

    [Fact]
    public void Backend_solution_does_not_include_desktop()
    {
        var solutionPath = Path.Combine(FindRepositoryRoot(), "Backend", "ATLAS.sln");
        var solutionText = File.ReadAllText(solutionPath);
        Assert.DoesNotContain("ATLAS.Desktop", solutionText);
    }

    [Fact]
    public void Backend_application_source_uses_ef_core_instead_of_raw_sql_or_direct_ado_net()
    {
        var sourceRoot = Path.Combine(FindRepositoryRoot(), "Backend", "src");
        var forbiddenTokens = new[]
        {
            "ExecuteSqlRaw",
            "ExecuteSqlInterpolated",
            "FromSqlRaw",
            "FromSqlInterpolated",
            "SqlQueryRaw",
            "DbCommand",
            "CommandText",
            "MySqlConnection",
            "SqlConnection",
            "NpgsqlConnection"
        };

        foreach (var sourcePath in Directory.EnumerateFiles(sourceRoot, "*.cs", SearchOption.AllDirectories))
        {
            var source = File.ReadAllText(sourcePath);

            foreach (var token in forbiddenTokens)
            {
                Assert.False(
                    source.Contains(token, StringComparison.OrdinalIgnoreCase),
                    $"Direct SQL/ADO.NET API '{token}' found in {Path.GetRelativePath(sourceRoot, sourcePath)}.");
            }
        }
    }

    [Fact]
    public void Backend_does_not_contain_handwritten_sql_migration_files()
    {
        var backendRoot = Path.Combine(FindRepositoryRoot(), "Backend");
        var sqlFiles = Directory.GetFiles(backendRoot, "*.sql", SearchOption.AllDirectories);

        Assert.Empty(sqlFiles);
    }

    [Fact]
    public void Application_settings_do_not_store_database_connection_values()
    {
        var backendRoot = Path.Combine(FindRepositoryRoot(), "Backend");

        foreach (var settingsPath in Directory.EnumerateFiles(
                     backendRoot,
                     "appsettings*.json",
                     SearchOption.AllDirectories))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(settingsPath));
            var hasConnectionStrings = document.RootElement.TryGetProperty(
                "ConnectionStrings",
                out _);

            Assert.False(
                hasConnectionStrings,
                $"Connection settings must come from user-secrets or environment variables, not {Path.GetRelativePath(backendRoot, settingsPath)}.");
        }
    }

    private static void AssertProjectReferences(
        string relativePath,
        params string[] expectedReferences)
    {
        var projectPath = Path.Combine(FindRepositoryRoot(), relativePath);
        var document = XDocument.Load(projectPath);

        var actualReferences = document
            .Descendants()
            .Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element => (string?)element.Attribute("Include"))
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Cast<string>()
            .ToArray();

        Assert.Equal(expectedReferences, actualReferences);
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
