using System.Xml.Linq;

namespace Taxi.ArchitectureTests;

/// <summary>The project files of the repository and the projects that each one references.</summary>
internal static class ProjectFiles
{
    /// <summary>The folder that holds the solution file.</summary>
    public static DirectoryInfo Root { get; } = FindRoot();

    /// <summary>Name of a project in <c>src</c> or <c>tests</c> to the names that it references.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> In(string folder) =>
        new DirectoryInfo(Path.Combine(Root.FullName, folder))
            .EnumerateFiles("*.csproj", SearchOption.AllDirectories)
            .ToDictionary(file => Path.GetFileNameWithoutExtension(file.Name), References, StringComparer.Ordinal);

    private static IReadOnlyList<string> References(FileInfo project) =>
        [.. XDocument.Load(project.FullName)
            .Descendants()
            .Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element => (string?)element.Attribute("Include") ?? "")
            .Select(path => Path.GetFileNameWithoutExtension(path.Replace('\\', '/')))];

    private static DirectoryInfo FindRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Taxi.slnx")))
        {
            folder = folder.Parent;
        }

        return folder ?? throw new InvalidOperationException("Taxi.slnx is not above " + AppContext.BaseDirectory);
    }
}
