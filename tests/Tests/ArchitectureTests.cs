using System.Reflection;

namespace Application.Tests;

public sealed class ArchitectureTests
{
    private static string[] ReferencedNames(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

    [Fact]
    public void Application_Does_Not_Reference_Infrastructure_Or_Api()
    {
        var refs = ReferencedNames(typeof(Domain.Operation).Assembly);
        Assert.DoesNotContain("Infrastructure", refs);
        Assert.DoesNotContain("Api", refs);
    }

    [Fact]
    public void Infrastructure_References_Application_Not_Api()
    {
        var refs = ReferencedNames(typeof(Infrastructure.Persistence.OperationDbContext).Assembly);
        Assert.Contains("Application", refs);
        Assert.DoesNotContain("Api", refs);
    }

    [Fact]
    public void Consumer_References_No_Server_Projects()
    {
        var refs = ReferencedNames(typeof(global::Consumer.OperationApiClient).Assembly);
        Assert.DoesNotContain("Application", refs);
        Assert.DoesNotContain("Infrastructure", refs);
        Assert.DoesNotContain("Api", refs);
    }

    [Fact]
    public void No_SyncOverAsync_Blocking_Calls()
    {
        var srcRoot = FindSourceRoot();
        var offenders = new List<string>();

        foreach (var file in Directory.EnumerateFiles(srcRoot, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}Migrations{Path.DirectorySeparatorChar}")
                || file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                || file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            if (text.Contains(".Wait()") || text.Contains(".GetAwaiter().GetResult()"))
            {
                offenders.Add(file);
            }
        }

        Assert.True(offenders.Count == 0,
            "Sync-over-async blocking calls found in: " + string.Join(", ", offenders));
    }

    private static string FindSourceRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var src = Path.Combine(dir.FullName, "src");
            if (Directory.Exists(src))
            {
                return src;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate the 'src' directory.");
    }
}
