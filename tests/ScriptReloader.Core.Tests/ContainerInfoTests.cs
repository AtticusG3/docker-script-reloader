using System.Text.Json;
using ScriptReloader.Models;

namespace ScriptReloader.Core.Tests;

public sealed class ContainerInfoTests
{
    [Fact]
    public void RestartTarget_PrefersIdOverName()
    {
        var row = new ContainerInfo
        {
            Id = "abc123",
            Names = ["/web"],
        };
        Assert.Equal("abc123", row.RestartTarget);
        Assert.Equal("web", row.DisplayName);
        Assert.True(row.CanRunLifecycle);
    }

    [Fact]
    public void CanRunLifecycle_FalseWhenNoIdOrName()
    {
        var row = new ContainerInfo { Image = "nginx" };
        Assert.False(row.CanRunLifecycle);
        Assert.False(row.HasLifecycleTarget);
    }

    [Fact]
    public void Deserialize_DockerPsJsonLine()
    {
        const string line =
            """{"ID":"abc","Names":"/app","Image":"img","State":"running","Status":"Up 1 hour"}""";
        var row = JsonSerializer.Deserialize<ContainerInfo>(line, AppJsonOptions.Read);
        Assert.NotNull(row);
        Assert.Equal("abc", row!.Id);
        Assert.True(row.CanRunLifecycle);
    }
}
