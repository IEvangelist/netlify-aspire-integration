// Copyright (c) David Pine. All rights reserved.
// Licensed under the MIT License.

using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.JavaScript;
using Aspire.Hosting.Pipelines;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Aspire.Hosting.Netlify.Tests;

public class NetlifyDeploymentPipelineStepsTests
{
    private static IDistributedApplicationBuilder CreatePublishBuilder() =>
        DistributedApplication.CreateBuilder([
            "Publishing:Publisher=manifest",
            "Publishing:OutputPath=./publish"
        ]);

    private static NetlifyDeploymentResource GetDeployment(IDistributedApplicationBuilder builder)
    {
        using var app = builder.Build();
        var model = app.Services.GetRequiredService<DistributedApplicationModel>();

        return Assert.Single(model.Resources.OfType<NetlifyDeploymentResource>());
    }

    private static Task<List<(string Executable, string[] Args)>> GetCommandsAsync(NetlifyDeploymentResource deployment) =>
        NetlifyDeploymentPipelineSteps.GetBuildCommandsAsync(deployment, NullLogger.Instance, CancellationToken.None);

    [Fact]
    public void PublishAsNetlifySite_WithoutOptions_RegistersPipelineSteps()
    {
        var builder = CreatePublishBuilder();
        builder.AddJavaScriptApp("web", "./web").PublishAsNetlifySite();

        var deployment = GetDeployment(builder);

        Assert.Single(deployment.Annotations.OfType<PipelineStepAnnotation>());
    }

    [Fact]
    public void BuildDirectory_InfersJavaScriptAppOutput_WhenDirUnset()
    {
        var builder = CreatePublishBuilder();
        builder.AddViteApp("web", "./web").PublishAsNetlifySite();

        Assert.Equal("dist", GetDeployment(builder).BuildDirectory);
    }

    [Fact]
    public void BuildDirectory_PrefersExplicitDir()
    {
        var builder = CreatePublishBuilder();
        builder.AddViteApp("web", "./web").PublishAsNetlifySite("dist/web/browser");

        Assert.Equal("dist/web/browser", GetDeployment(builder).BuildDirectory);
    }

    [Fact]
    public async Task GetBuildCommands_InstallsThenRunsBuildScript_ByDefault()
    {
        var builder = CreatePublishBuilder();
        builder.AddJavaScriptApp("web", "./web").PublishAsNetlifySite();

        var commands = await GetCommandsAsync(GetDeployment(builder));

        Assert.Collection(commands,
            c => Assert.Equal(("npm", "install"), (c.Executable, string.Join(' ', c.Args))),
            c => Assert.Equal(("npm", "run build"), (c.Executable, string.Join(' ', c.Args))));
    }

    [Fact]
    public async Task GetBuildCommands_UsesAppPackageManager()
    {
        var builder = CreatePublishBuilder();
        builder.AddViteApp("web", "./web").WithPnpm().PublishAsNetlifySite();

        var commands = await GetCommandsAsync(GetDeployment(builder));

        Assert.All(commands, c => Assert.Equal("pnpm", c.Executable));
        Assert.Equal(["install"], commands[0].Args);
        Assert.Equal(["run", "build"], commands[1].Args);
    }

    [Fact]
    public async Task GetBuildCommands_DoesNotDuplicateBuild_WhenWithNpmRunCommandBuild()
    {
        var builder = CreatePublishBuilder();
        builder.AddJavaScriptApp("web", "./web")
            .WithNpmRunCommand("build")
            .PublishAsNetlifySite();

        var commands = await GetCommandsAsync(GetDeployment(builder));

        Assert.Equal(["npm install", "npm run build"], commands.Select(c => $"{c.Executable} {string.Join(' ', c.Args)}"));
    }

    [Fact]
    public async Task GetBuildCommands_IsEmpty_WhenNoBuildAndNoNpmCommands()
    {
        var builder = CreatePublishBuilder();
        builder.AddJavaScriptApp("web", "./web").PublishAsNetlifySite(new NetlifyDeployOptions { NoBuild = true });

        Assert.Empty(await GetCommandsAsync(GetDeployment(builder)));
    }

    [Fact]
    public void ParseDeployResult_PrefersProductionUrl_AndIgnoresLeadingNoise()
    {
        const string output = """
            Deploying to main site URL...
            {"site_id":"abc","deploy_url":"https://123--site.netlify.app","url":"https://site.netlify.app","logs":"https://app.netlify.com/x/deploys/123"}
            """;

        var result = NetlifyDeploymentPipelineSteps.ParseDeployResult(output);

        Assert.NotNull(result);
        Assert.Equal("abc", result.SiteId);
        Assert.Equal("https://site.netlify.app", result.Url);
        Assert.Equal("https://123--site.netlify.app", result.DeployUrl);
    }

    [Fact]
    public void ParseDeployResult_ReturnsNull_ForNonJsonOutput()
    {
        Assert.Null(NetlifyDeploymentPipelineSteps.ParseDeployResult("Error: something went wrong"));
    }

    [Fact]
    public void GetErrorReason_ExtractsNetlifyCliError()
    {
        Assert.Equal("Unauthorized: could not retrieve project",
            NetlifyDeploymentPipelineSteps.GetErrorReason(" »   Error: Unauthorized: could not retrieve project"));
        Assert.Null(NetlifyDeploymentPipelineSteps.GetErrorReason("something else"));
    }

    [Fact]
    public void GetErrorDetail_DropsNpmWarnings_AndPrefersStandardError()
    {
        var detail = NetlifyDeploymentPipelineSteps.GetErrorDetail(
            standardOutput: "ignored",
            standardError: "npm warn Unknown user config\nError: Cannot find module 'astro'\n");

        Assert.Equal("Error: Cannot find module 'astro'", detail);
    }
}
