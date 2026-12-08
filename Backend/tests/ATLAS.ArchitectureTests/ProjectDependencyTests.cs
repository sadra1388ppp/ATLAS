using System.Xml.Linq;
using Xunit;

namespace ATLAS.ArchitectureTests;

public sealed class ProjectDependencyTests
{
    [Fact]
    public void Application_references_only_Domain()
    {
        var references = ReadProjectReferences(
            "Backend/src/ATLAS.Application/ATLAS.Application.csproj");

        Assert.Equal(new[] { "..\\ATLAS.Domain\\ATLAS.Domain.csproj" }, references);
    }

    [Fact]
    public void Domain_has_no_project_references()
    {
        var references = ReadProjectReferences(
            "Backend/src/ATLAS.Domain/ATLAS.Domain.csproj");

        Assert.Empty(references);
    }

    [Fact]
    public void Desktop_has_no_backend_project_references()
    {
        var references = ReadProjectReferences(
            "Frontend/ATLAS.Desktop/ATLAS.Desktop.csproj");

        Assert.Empty(references);
    }

    [Fact]
    public void Backend_solution_does_not_include_desktop()
    {
        var solutionPath = Path.Combine(
            FindRepositoryRoot(),
            "Backend",
            "ATLAS.sln");

        var solutionText = File.ReadAllText(solutionPath);

        Assert.DoesNotContain("ATLAS.Desktop", solutionText);
    }

    private static string[] ReadProjectReferences(string relativePath)
    {
        var projectPath = Path.Combine(FindRepositoryRoot(), relativePath);
        var document = XDocument.Load(projectPath);

        return document
            .Descendants()
            .Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element => (string?)element.Attribute("Include"))
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Cast<string>()
            .ToArray();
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
