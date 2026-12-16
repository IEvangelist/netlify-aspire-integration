// Copyright (c) David Pine. All rights reserved.
// Licensed under the MIT License.

namespace Aspire.Hosting;

internal static partial class NetlifyDeploymentPipelineSteps
{
    private const string NetlifyCli = "ntl";
    private const string SiteIdStateKey = "siteId";
    private const int MaxErrorDetailLines = 20;

    /// <summary>
    /// Creates the pipeline steps for a single <see cref="NetlifyDeploymentResource"/>. The shared
    /// <c>netlify-cli</c> and <c>netlify-auth</c> steps are only emitted for the first deployment in the model.
    /// </summary>
    internal static IEnumerable<PipelineStep> CreateSteps(PipelineStepFactoryContext factoryContext)
    {
        var deployment = (NetlifyDeploymentResource)factoryContext.Resource;
        var appName = deployment.JavaScriptAppResourceName;
        var buildStep = NetlifyDeployStepNames.Build(appName);

        var isFirstDeployment = ReferenceEquals(
            factoryContext.PipelineContext.Model.Resources.OfType<NetlifyDeploymentResource>().FirstOrDefault(),
            deployment);

        if (isFirstDeployment)
        {
            yield return new PipelineStep
            {
                Name = NetlifyDeployStepNames.Cli,
                Description = "Ensure the Netlify CLI is installed.",
                Action = EnsureNetlifyCliAsync,
                RequiredBySteps = [WellKnownPipelineSteps.Deploy],
            };

            yield return new PipelineStep
            {
                Name = NetlifyDeployStepNames.Auth,
                Description = "Resolve Netlify credentials.",
                Action = AuthenticateAsync,
                DependsOnSteps = [NetlifyDeployStepNames.Cli],
                RequiredBySteps = [WellKnownPipelineSteps.Deploy],
            };
        }

        yield return new PipelineStep
        {
            Name = buildStep,
            Description = $"Install dependencies and build '{appName}'.",
            Action = context => BuildAsync(context, deployment),
            RequiredBySteps = [WellKnownPipelineSteps.Deploy],
            Tags = [WellKnownPipelineTags.BuildCompute],
            Resource = deployment,
        };

        yield return new PipelineStep
        {
            Name = NetlifyDeployStepNames.Deploy(appName),
            Description = $"Deploy '{appName}' to Netlify.",
            Action = context => DeployAsync(context, deployment),
            DependsOnSteps = [buildStep, NetlifyDeployStepNames.Auth],
            RequiredBySteps = [WellKnownPipelineSteps.Deploy],
            Tags = [WellKnownPipelineTags.DeployCompute],
            Resource = deployment,
        };
    }

    /// <summary>
    /// Resolves which auth token to use given the parameter token and env var,
    /// per the documented precedence: parameter &gt; env var &gt; interactive login.
    /// </summary>
    internal static string? ResolveAuthToken(string? parameterToken, string? envToken)
    {
        if (!string.IsNullOrWhiteSpace(parameterToken))
        {
            return parameterToken;
        }

        if (!string.IsNullOrWhiteSpace(envToken))
        {
            return envToken;
        }

        return null;
    }

    // ── netlify-cli ────────────────────────────────────────────────────────────

    internal static async Task EnsureNetlifyCliAsync(PipelineStepContext context)
    {
        var cancellationToken = context.CancellationToken;
        var task = await context.ReportingStep.CreateTaskAsync("Checking for Netlify CLI", cancellationToken);

        var version = await TryGetNetlifyCliVersionAsync(cancellationToken);
        if (version is not null)
        {
            await task.SucceedAsync(version, cancellationToken);
            return;
        }

        await task.UpdateAsync("Installing Netlify CLI (npm install -g netlify-cli)", cancellationToken);

        var result = await RunAsync(
            "npm", ["install", "-g", "netlify-cli"], workingDirectory: null, cancellationToken);

        if (!result.IsSuccess)
        {
            await FailAsync(context, task, "Failed to install the Netlify CLI", result);
        }

        await EnsureNpmGlobalBinOnPathAsync(context, cancellationToken);

        version = await TryGetNetlifyCliVersionAsync(cancellationToken);
        if (version is null)
        {
            await FailAsync(context, task,
                "Netlify CLI installed, but 'ntl' isn't runnable. Add npm's global bin directory to PATH.");
        }

        await task.SucceedAsync($"Installed {version}", cancellationToken);
    }

    private static async Task<string?> TryGetNetlifyCliVersionAsync(CancellationToken cancellationToken)
    {
        try
        {
            var result = await RunAsync(NetlifyCli, ["--version"], workingDirectory: null, cancellationToken);
            if (!result.IsSuccess)
            {
                return null;
            }

            // e.g. "netlify-cli/24.0.0 win32-x64 node-v26.13.0" → "netlify-cli/24.0.0"
            var output = result.StandardOutput.Trim();
            var firstToken = output.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

            return string.IsNullOrEmpty(firstToken) ? "netlify-cli" : firstToken;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return null;
        }
    }

    /// <summary>
    /// Prepends npm's global bin directory to this process' <c>PATH</c> so a freshly installed
    /// <c>ntl</c> resolves in the same pipeline run.
    /// </summary>
    private static async Task EnsureNpmGlobalBinOnPathAsync(PipelineStepContext context, CancellationToken cancellationToken)
    {
        try
        {
            var result = await RunAsync("npm", ["config", "get", "prefix"], workingDirectory: null, cancellationToken);
            var prefix = result.StandardOutput.Trim();

            if (!result.IsSuccess || string.IsNullOrWhiteSpace(prefix))
            {
                return;
            }

            // On Windows, npm installs scripts directly under prefix; on Unix, under prefix/bin.
            var binDir = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? prefix
                : Path.Combine(prefix, "bin");

            var currentPath = Environment.GetEnvironmentVariable("PATH") ?? "";
            var alreadyOnPath = currentPath
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                .Any(p => string.Equals(
                    Path.TrimEndingDirectorySeparator(p),
                    Path.TrimEndingDirectorySeparator(binDir),
                    StringComparison.OrdinalIgnoreCase));

            if (!alreadyOnPath)
            {
                Environment.SetEnvironmentVariable("PATH", $"{binDir}{Path.PathSeparator}{currentPath}");
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            context.Logger.LogDebug(ex, "Failed to add npm's global bin directory to PATH.");
        }
    }

    // ── netlify-auth ───────────────────────────────────────────────────────────

    internal static async Task AuthenticateAsync(PipelineStepContext context)
    {
        var cancellationToken = context.CancellationToken;
        var configuration = context.Services.GetRequiredService<IConfiguration>();
        var envToken = configuration["NETLIFY_AUTH_TOKEN"];

        var task = await context.ReportingStep.CreateTaskAsync("Resolving Netlify credentials", cancellationToken);

        var sources = new List<string>();
        var sitesWithoutToken = new List<string>();

        foreach (var deployment in context.GetNetlifyDeploymentResources())
        {
            var parameterToken = deployment.AuthToken is not null
                ? await deployment.AuthToken.Resource.GetValueAsync(cancellationToken)
                : null;

            if (!string.IsNullOrWhiteSpace(parameterToken)
                && !string.IsNullOrWhiteSpace(envToken)
                && !string.Equals(parameterToken, envToken, StringComparison.Ordinal))
            {
                context.ReportingStep.Log(LogLevel.Warning,
                    $"'{deployment.JavaScriptAppResourceName}': both the authToken parameter and NETLIFY_AUTH_TOKEN are set; using the parameter.");
            }

            var token = ResolveAuthToken(parameterToken, envToken) ?? deployment.Options.Auth;
            deployment.ResolvedAuthToken = string.IsNullOrWhiteSpace(token) ? null : token;

            if (deployment.ResolvedAuthToken is null)
            {
                sitesWithoutToken.Add(deployment.JavaScriptAppResourceName);
            }
            else
            {
                sources.Add(!string.IsNullOrWhiteSpace(parameterToken)
                    ? "authToken parameter"
                    : !string.IsNullOrWhiteSpace(envToken) ? "NETLIFY_AUTH_TOKEN" : "deploy options");
            }
        }

        if (sitesWithoutToken.Count is 0)
        {
            await task.SucceedAsync($"Using {string.Join(", ", sources.Distinct())}", cancellationToken);
            return;
        }

        // Some sites have no token: reuse an existing CLI login, or log in interactively.
        var status = await RunAsync(NetlifyCli, ["status"], workingDirectory: null, cancellationToken);
        if (status.IsSuccess)
        {
            await task.SucceedAsync("Using existing Netlify CLI login", cancellationToken);
            return;
        }

        if (CiDetector.IsRunningInCi(configuration))
        {
            await FailAsync(context, task,
                $"No Netlify auth token for {string.Join(", ", sitesWithoutToken)}. " +
                "Set NETLIFY_AUTH_TOKEN or pass authToken to PublishAsNetlifySite.");
        }

        await task.UpdateAsync("Waiting for browser login (ntl login)", cancellationToken);

        var login = await RunAsync(NetlifyCli, ["login"], workingDirectory: null, cancellationToken);
        if (!login.IsSuccess)
        {
            await FailAsync(context, task, "Netlify login failed", login);
        }

        await task.SucceedAsync("Logged in with Netlify CLI", cancellationToken);
    }

    // ── netlify-build-{name} ───────────────────────────────────────────────────

    internal static async Task BuildAsync(PipelineStepContext context, NetlifyDeploymentResource deployment)
    {
        var cancellationToken = context.CancellationToken;
        var commands = await GetBuildCommandsAsync(deployment, context.Logger, cancellationToken);

        if (commands.Count is 0)
        {
            var skipped = await context.ReportingStep.CreateTaskAsync("Build skipped", cancellationToken);
            await skipped.SucceedAsync($"NoBuild is set; deploying existing '{deployment.BuildDirectory}'", cancellationToken);
            return;
        }

        var workingDirectory = ResolveFullPath(deployment.WorkingDirectory);

        foreach (var (executable, args) in commands)
        {
            var commandText = $"{executable} {string.Join(' ', args)}";
            var task = await context.ReportingStep.CreateTaskAsync(commandText, cancellationToken);

            var result = await RunAsync(executable, args, workingDirectory, cancellationToken);
            if (!result.IsSuccess)
            {
                await FailAsync(context, task, $"'{commandText}' failed (exit code {result.ExitCode})", result);
            }

            await task.SucceedAsync("Done", cancellationToken);
        }
    }

    /// <summary>
    /// Computes the commands to run for a site: install (using the app's package manager), any
    /// <c>WithNpmCommand</c>/<c>WithNpmRunCommand</c> commands, then the app's build script.
    /// </summary>
    internal static async Task<List<(string Executable, string[] Args)>> GetBuildCommandsAsync(
        NetlifyDeploymentResource deployment, ILogger logger, CancellationToken cancellationToken)
    {
        var app = deployment.JavaScriptAppResource;
        var packageManager = app.Annotations.OfType<JavaScriptPackageManagerAnnotation>().LastOrDefault();
        var executable = packageManager?.ExecutableName ?? "npm";

        List<(string Executable, string[] Args)> commands = [];

        foreach (var runner in app.Annotations.OfType<NpmCommandAnnotation>().Select(a => a.Resource))
        {
            var configuration = await ExecutionConfigurationBuilder.Create(runner)
                .WithArgumentsConfig()
                .BuildAsync(new(DistributedApplicationOperation.Publish), logger, cancellationToken)
                .ConfigureAwait(false);

            commands.Add(("npm", [.. configuration.Arguments.Select(a => a.Value)]));
        }

        var buildScript = app.Annotations.OfType<JavaScriptBuildScriptAnnotation>().LastOrDefault();
        if (!deployment.Options.NoBuild && buildScript is not null)
        {
            string[] buildArgs = [packageManager?.ScriptCommand ?? "run", buildScript.ScriptName];
            if (buildScript.Args.Length > 0)
            {
                buildArgs = string.IsNullOrEmpty(packageManager?.CommandSeparator)
                    ? [.. buildArgs, .. buildScript.Args]
                    : [.. buildArgs, packageManager.CommandSeparator, .. buildScript.Args];
            }

            // Skip if the user already added the same command with WithNpmRunCommand.
            if (!commands.Any(c => c.Executable == executable && c.Args.SequenceEqual(buildArgs)))
            {
                commands.Add((executable, buildArgs));
            }
        }

        if (commands.Count is 0)
        {
            return commands;
        }

        // Skip install if the user already added one with WithNpmCommand("install" | "i" | "ci").
        var hasInstall = commands.Any(c => c.Args.FirstOrDefault() is "install" or "i" or "ci");
        if (!hasInstall)
        {
            var installArgs = app.Annotations.OfType<JavaScriptInstallCommandAnnotation>().LastOrDefault()?.Args;
            commands.Insert(0, (executable, installArgs is { Length: > 0 } ? installArgs : ["install"]));
        }

        return commands;
    }

    // ── netlify-deploy-{name} ──────────────────────────────────────────────────

    internal static async Task DeployAsync(PipelineStepContext context, NetlifyDeploymentResource deployment)
    {
        var cancellationToken = context.CancellationToken;
        var appName = deployment.JavaScriptAppResourceName;
        var options = deployment.Options;
        var workingDirectory = ResolveFullPath(deployment.WorkingDirectory);
        var buildDirectory = deployment.BuildDirectory;

        var siteTask = await context.ReportingStep.CreateTaskAsync("Resolving Netlify site", cancellationToken);
        var (siteId, siteSource) = await ResolveSiteIdAsync(context, deployment);

        if (siteId is null && string.IsNullOrWhiteSpace(options.CreateSite))
        {
            await FailAsync(context, siteTask,
                $"No Netlify site for '{appName}'. Set Site or CreateSite in NetlifyDeployOptions, " +
                "set NETLIFY_SITE_ID, or run 'ntl link' in the app directory.");
        }

        await siteTask.SucceedAsync(siteId is not null
            ? $"Site {Redact(siteId)} ({siteSource})"
            : $"Creating site '{options.CreateSite}'", cancellationToken);

        if (!Directory.Exists(Path.Combine(workingDirectory, buildDirectory)))
        {
            var missing = await context.ReportingStep.CreateTaskAsync("Checking build output", cancellationToken);
            await FailAsync(context, missing,
                $"Build output '{buildDirectory}' not found in {workingDirectory}. Set Dir in NetlifyDeployOptions.");
        }

        var (args, redactedArgs) = options.ToArguments(
            dir: buildDirectory, auth: deployment.ResolvedAuthToken, site: siteId);

        if (siteId is not null)
        {
            (args, redactedArgs) = (RemoveOption(args, "--create-site"), RemoveOption(redactedArgs, "--create-site"));
        }

        var uploadTask = await context.ReportingStep.CreateTaskAsync(
            $"Uploading '{buildDirectory}' ({options.ToEnvironmentDescription()})", cancellationToken);

        context.Logger.LogDebug("Running: ntl {Args}", string.Join(' ', redactedArgs));

        var result = await RunAsync(NetlifyCli, args, workingDirectory, cancellationToken);
        if (!result.IsSuccess)
        {
            await FailAsync(context, uploadTask, $"Netlify deploy failed (exit code {result.ExitCode})", result);
        }

        var deployResult = ParseDeployResult(result.StandardOutput);
        var url = deployResult?.Url ?? deployResult?.DeployUrl;

        if (deployResult?.SiteId is { Length: > 0 } deployedSiteId && deployedSiteId != siteId)
        {
            await SaveSiteIdAsync(context, deployment, deployedSiteId);
        }

        await uploadTask.SucceedAsync(url is not null ? $"Live at {url}" : "Deployed", cancellationToken);

        if (url is not null)
        {
            context.Summary.Add($"🌐 {appName}", url);
        }

        if (deployResult?.Logs is { Length: > 0 } logs)
        {
            context.ReportingStep.Log(LogLevel.Information, $"Deploy logs: {logs}");
        }
    }

    /// <summary>
    /// Site resolution order: <see cref="NetlifyDeployOptions.Site"/>, saved deployment state,
    /// <c>.netlify/state.json</c> (from <c>ntl link</c>), <c>NETLIFY_SITE_ID</c>, then an interactive prompt.
    /// Returns <see langword="null"/> when <see cref="NetlifyDeployOptions.CreateSite"/> should create one.
    /// </summary>
    private static async Task<(string? SiteId, string? Source)> ResolveSiteIdAsync(
        PipelineStepContext context, NetlifyDeploymentResource deployment)
    {
        var cancellationToken = context.CancellationToken;
        var options = deployment.Options;

        if (!string.IsNullOrWhiteSpace(options.Site))
        {
            return (options.Site, "deploy options");
        }

        var stateManager = context.Services.GetRequiredService<IDeploymentStateManager>();
        var section = await stateManager.AcquireSectionAsync(StateSectionName(deployment), cancellationToken);
        if (section.Data is not null
            && section.Data.TryGetPropertyValue(SiteIdStateKey, out var stateSiteId)
            && stateSiteId?.ToString() is { Length: > 0 } savedSiteId)
        {
            return (savedSiteId, "saved state");
        }

        var linkState = await ReadNetlifyStateAsync(deployment.WorkingDirectory, context.Logger, cancellationToken);
        if (!string.IsNullOrWhiteSpace(linkState?.SiteId))
        {
            await SaveSiteIdAsync(context, deployment, linkState.SiteId);
            return (linkState.SiteId, ".netlify/state.json");
        }

        if (!string.IsNullOrWhiteSpace(options.CreateSite))
        {
            return (null, null);
        }

        var configuration = context.Services.GetRequiredService<IConfiguration>();
        if (configuration["NETLIFY_SITE_ID"] is { Length: > 0 } envSiteId)
        {
            return (envSiteId, "NETLIFY_SITE_ID");
        }

        var interaction = context.Services.GetRequiredService<IInteractionService>();
        if (interaction.IsAvailable(configuration))
        {
            var prompt = await PromptForSiteIdAsync(interaction, deployment.JavaScriptAppResourceName, cancellationToken);
            if (prompt.Data?.Value is { Length: > 0 } promptedSiteId)
            {
                await SaveSiteIdAsync(context, deployment, promptedSiteId);
                return (promptedSiteId, "prompt");
            }
        }

        return (null, null);
    }

    private static async Task SaveSiteIdAsync(
        PipelineStepContext context, NetlifyDeploymentResource deployment, string siteId)
    {
        var stateManager = context.Services.GetRequiredService<IDeploymentStateManager>();
        var section = await stateManager.AcquireSectionAsync(StateSectionName(deployment), context.CancellationToken);

        if (section.Data is null)
        {
            return;
        }

        section.Data[SiteIdStateKey] = siteId;
        await stateManager.SaveSectionAsync(section, context.CancellationToken);
    }

    private static string StateSectionName(NetlifyDeploymentResource deployment) => $"netlify-{deployment.Name}";

    private static async Task<InteractionResult<InteractionInput>> PromptForSiteIdAsync(
        IInteractionService interaction,
        string appName,
        CancellationToken cancellationToken)
    {
        return await interaction.PromptInputAsync(
            title: $"Netlify site for '{appName}'",
            message: """
                Enter the Netlify Project ID to deploy to.

                Find it in the Netlify UI under **Project configuration** → **Project information** → **Project ID**.
                """,
            inputLabel: "Netlify Project ID",
            placeHolder: Guid.Empty.ToString(),
            options: new InputsDialogInteractionOptions()
            {
                EnableMessageMarkdown = true,
                ValidationCallback = static context =>
                {
                    var projectIdInput = context.Inputs.FirstOrDefault(i => i.Label is "Netlify Project ID");

                    if (projectIdInput is not null && !Guid.TryParse(projectIdInput.Value, out _))
                    {
                        context.AddValidationError(projectIdInput, "The project ID must be a GUID.");
                    }

                    return Task.CompletedTask;
                }
            },
            cancellationToken: cancellationToken);
    }

    internal static NetlifyDeployResult? ParseDeployResult(string standardOutput)
    {
        var start = standardOutput.IndexOf('{');
        var end = standardOutput.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(
                standardOutput[start..(end + 1)],
                NetlifyDeployResultJsonContext.Default.NetlifyDeployResult);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string[] RemoveOption(string[] args, string option)
    {
        var index = Array.IndexOf(args, option);
        return index < 0 ? args : [.. args[..index], .. args[(index + 2)..]];
    }

    private static string Redact(string value) =>
        value.Length <= 8 ? new string('*', value.Length) : $"{value[..4]}…{value[^4..]}";

    // ── process + error helpers ────────────────────────────────────────────────

    private static Task<BufferedCommandResult> RunAsync(
        string executable, string[] args, string? workingDirectory, CancellationToken cancellationToken)
    {
        var command = CliWrapper.Wrap(ResolveFullPathFromEnvironment(executable))
            .WithArguments(args)
            .WithValidation(CommandResultValidation.None);

        if (workingDirectory is not null)
        {
            command = command.WithWorkingDirectory(workingDirectory);
        }

        return command.ExecuteBufferedAsync(cancellationToken);
    }

    /// <summary>
    /// Fails the task with a one-line summary, logs the relevant tail of the command output once,
    /// and throws so the pipeline step fails.
    /// </summary>
    private static async Task FailAsync(
        PipelineStepContext context, IReportingTask task, string summary, BufferedCommandResult? result = null)
    {
        if (result is not null)
        {
            var detail = GetErrorDetail(result.StandardOutput, result.StandardError);
            var reason = GetErrorReason(detail);

            if (reason is not null)
            {
                summary = $"{summary}: {reason}";
            }

            // Only log the output when it adds more than the one-line reason.
            if (detail.Length > 0 && (reason is null || detail.Contains('\n')))
            {
                context.ReportingStep.Log(LogLevel.Error, detail);
            }
        }

        await task.FailAsync(summary, context.CancellationToken);

        throw new InvalidOperationException(summary);
    }

    /// <summary>
    /// Extracts a one-line reason from CLI output, e.g. <c>" »   Error: Unauthorized"</c> → <c>"Unauthorized"</c>.
    /// </summary>
    internal static string? GetErrorReason(string detail)
    {
        var line = detail
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .LastOrDefault(l => l.Contains("Error:", StringComparison.Ordinal));

        if (line is null)
        {
            return null;
        }

        var reason = line[(line.IndexOf("Error:", StringComparison.Ordinal) + "Error:".Length)..].Trim();

        return reason.Length > 0 ? reason : null;
    }

    /// <summary>
    /// Returns the last <see cref="MaxErrorDetailLines"/> meaningful lines of output, without npm warnings.
    /// </summary>
    internal static string GetErrorDetail(string standardOutput, string standardError)
    {
        var output = string.IsNullOrWhiteSpace(standardError) ? standardOutput : standardError;

        var lines = output
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Where(line => !line.TrimStart().StartsWith("npm warn", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        return string.Join(Environment.NewLine, lines.TakeLast(MaxErrorDetailLines));
    }
}
