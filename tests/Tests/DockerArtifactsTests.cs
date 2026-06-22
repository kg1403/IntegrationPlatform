namespace Application.Tests;

public sealed class DockerArtifactsTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "docker-compose.yml")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate the repository root.");
    }

    [Fact]
    public void Docker_Artifacts_Exist_And_Define_Both_Services()
    {
        var root = RepoRoot();

        Assert.True(File.Exists(Path.Combine(root, "Dockerfile.api")));
        Assert.True(File.Exists(Path.Combine(root, "Dockerfile.consumer")));

        var compose = File.ReadAllText(Path.Combine(root, "docker-compose.yml"));
        Assert.Contains("api:", compose);
        Assert.Contains("consumer:", compose);
        Assert.Contains("Dockerfile.api", compose);
        Assert.Contains("Dockerfile.consumer", compose);
        Assert.Contains("API_BASE_URL=http://api:8080", compose);
    }
}
