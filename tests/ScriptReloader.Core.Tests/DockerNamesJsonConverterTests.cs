using System.Text.Json;
using ScriptReloader.Models;

namespace ScriptReloader.Core.Tests;

public sealed class DockerNamesJsonConverterTests
{
    [Fact]
    public void Read_ParsesStringNamesField()
    {
        const string json = """{"Names":"/my-app"}""";
        var row = JsonSerializer.Deserialize<ContainerInfo>(json, AppJsonOptions.Read);
        Assert.NotNull(row);
        Assert.Equal(["/my-app"], row!.Names);
    }

    [Fact]
    public void Read_ParsesArrayNamesField()
    {
        const string json = """{"Names":["/web","/api"]}""";
        var row = JsonSerializer.Deserialize<ContainerInfo>(json, AppJsonOptions.Read);
        Assert.NotNull(row);
        Assert.Equal(["/web", "/api"], row!.Names);
    }
}
