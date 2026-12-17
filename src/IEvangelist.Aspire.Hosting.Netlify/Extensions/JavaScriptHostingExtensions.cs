// Copyright (c) David Pine. All rights reserved.
// Licensed under the MIT License.

namespace Aspire.Hosting;

public static partial class JavaScriptHostingExtensions
{
    /// <summary>
    /// Configures the JavaScript app to run an arbitrary npm command before starting.
    /// </summary>
    /// <param name="builder">The JavaScript app resource builder.</param>
    /// <param name="args">The npm command arguments (e.g., "i", "run build:production", "ci --legacy-peer-deps").</param>
    /// <returns>A reference to the <see cref="IResourceBuilder{T}"/>.</returns>
    /// <remarks>
    /// This method allows you to run any npm command before the app starts. For example:
    /// <code>
    /// builder.AddJavaScriptApp("myapp", "../myapp")
    ///     .WithNpmCommand("i")  // npm i
    ///     .WithNpmCommand("run build:production");  // npm run build:production
    /// </code>
    /// </remarks>
    [AspireExport(MethodName = "withNpmCommand")]
    public static IResourceBuilder<JavaScriptAppResource> WithNpmCommand(
        this IResourceBuilder<JavaScriptAppResource> builder,
        string args)
        => WithNpmCommandCore(builder, args, configureRunner: null);

    /// <summary>
    /// Configures the JavaScript app to run an arbitrary npm command before starting,
    /// with a callback to further configure the resulting <see cref="NpmCommandResource"/>.
    /// </summary>
    /// <param name="builder">The JavaScript app resource builder.</param>
    /// <param name="args">The npm command arguments (e.g., "i", "run build:production", "ci --legacy-peer-deps").</param>
    /// <param name="configureRunner">Configure the npm runner resource.</param>
    /// <returns>A reference to the <see cref="IResourceBuilder{T}"/>.</returns>
    /// <remarks>
    /// This overload accepts a synchronous <see cref="Action{T}"/> callback that runs inline at AppHost
    /// build time, which is not modeled by the Aspire Type System and therefore not exported to
    /// non-C# AppHosts. From a TypeScript AppHost, use the no-callback overload of <c>withNpmCommand</c>
    /// and configure additional runner state via the underlying <c>npmCommandResource</c> APIs.
    /// </remarks>
    [AspireExportIgnore]
    public static IResourceBuilder<JavaScriptAppResource> WithNpmCommand(
        this IResourceBuilder<JavaScriptAppResource> builder,
        string args,
        Action<IResourceBuilder<NpmCommandResource>>? configureRunner)
        => WithNpmCommandCore(builder, args, configureRunner);

    private static IResourceBuilder<JavaScriptAppResource> WithNpmCommandCore(
        IResourceBuilder<JavaScriptAppResource> builder,
        string args,
        Action<IResourceBuilder<NpmCommandResource>>? configureRunner)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(args);

        // Sanitize args for use in resource name (replace spaces and special chars)
        var sanitizedArgs = args.Replace(" ", "-").Replace(":", "-");
        var runnerName = $"{builder.Resource.Name}-npm-{sanitizedArgs}";
        var runner = new NpmCommandResource(runnerName, builder.Resource.WorkingDirectory, args);

        var argsArray = args.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var runnerBuilder = builder.ApplicationBuilder.AddResource(runner)
            .WithArgs(argsArray)
            .WithParentRelationship(builder.Resource)
            .ExcludeFromManifest();

        // Make the parent resource wait for the runner to complete
        builder.WaitForCompletion(runnerBuilder);

        configureRunner?.Invoke(runnerBuilder);

        builder.WithAnnotation(new NpmCommandAnnotation(runner));

        return builder;
    }

    /// <summary>
    /// Configures the JavaScript app to run an npm script before starting.
    /// </summary>
    /// <param name="builder">The JavaScript app resource builder.</param>
    /// <param name="scriptName">The npm script name to run (e.g., "build", "test", "lint").</param>
    /// <returns>A reference to the <see cref="IResourceBuilder{T}"/>.</returns>
    [AspireExport(MethodName = "withNpmRunCommand")]
    public static IResourceBuilder<JavaScriptAppResource> WithNpmRunCommand(
        this IResourceBuilder<JavaScriptAppResource> builder,
        string scriptName)
        => WithNpmRunCommandCore(builder, scriptName, configureRunner: null);

    /// <summary>
    /// Configures the JavaScript app to run an npm script before starting,
    /// with a callback to further configure the resulting <see cref="NpmCommandResource"/>.
    /// </summary>
    /// <param name="builder">The JavaScript app resource builder.</param>
    /// <param name="scriptName">The npm script name to run (e.g., "build", "test", "lint").</param>
    /// <param name="configureRunner">Configure the npm runner resource.</param>
    /// <returns>A reference to the <see cref="IResourceBuilder{T}"/>.</returns>
    /// <remarks>
    /// This overload accepts a synchronous <see cref="Action{T}"/> callback that runs inline at AppHost
    /// build time, which is not modeled by the Aspire Type System and therefore not exported to
    /// non-C# AppHosts. From a TypeScript AppHost, use the no-callback overload of <c>withNpmRunCommand</c>.
    /// </remarks>
    [AspireExportIgnore]
    public static IResourceBuilder<JavaScriptAppResource> WithNpmRunCommand(
        this IResourceBuilder<JavaScriptAppResource> builder,
        string scriptName,
        Action<IResourceBuilder<NpmCommandResource>>? configureRunner)
        => WithNpmRunCommandCore(builder, scriptName, configureRunner);

    private static IResourceBuilder<JavaScriptAppResource> WithNpmRunCommandCore(
        IResourceBuilder<JavaScriptAppResource> builder,
        string scriptName,
        Action<IResourceBuilder<NpmCommandResource>>? configureRunner)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(scriptName);

        var runnerName = $"{builder.Resource.Name}-npm-run-{scriptName}";
        var runner = new NpmCommandResource(runnerName, builder.Resource.WorkingDirectory, scriptName);

        var runnerBuilder = builder.ApplicationBuilder.AddResource(runner)
            .WithArgs(["run", scriptName])
            .WithParentRelationship(builder.Resource)
            .ExcludeFromManifest();

        // Make the parent resource wait for the runner to complete
        builder.WaitForCompletion(runnerBuilder);

        configureRunner?.Invoke(runnerBuilder);

        builder.WithAnnotation(new NpmCommandAnnotation(runner));

        return builder;
    }

    /// <summary>
    /// Deploys the JavaScript app to Netlify when you run <c>aspire deploy</c>.
    /// </summary>
    /// <param name="builder">The JavaScript app resource builder.</param>
    /// <param name="deployOptions">
    /// Optional Netlify deployment options. When omitted, the app is built with its package manager's
    /// build script and its build output directory is deployed as a draft (preview) deploy.
    /// </param>
    /// <param name="authToken">An optional parameter resource containing the Netlify authentication token.</param>
    /// <returns>A reference to the <see cref="IResourceBuilder{T}"/>.</returns>
    /// <remarks>
    /// <para>
    /// This registers the following pipeline steps, all required by <c>deploy</c>:
    /// </para>
    /// <list type="bullet">
    /// <item><c>netlify-cli</c>: ensures the Netlify CLI is installed (shared by all sites).</item>
    /// <item><c>netlify-auth</c>: resolves the auth token, or runs <c>ntl login</c> once (shared by all sites).</item>
    /// <item><c>netlify-build-{name}</c>: installs dependencies, runs any <c>WithNpmCommand</c>/<c>WithNpmRunCommand</c>
    /// commands, then the app's build script. Skip the build script with <see cref="NetlifyDeployOptions.NoBuild"/>.</item>
    /// <item><c>netlify-deploy-{name}</c>: resolves the site ID and uploads the build output.</item>
    /// </list>
    /// <para>
    /// Run a single site's steps with <c>aspire do netlify-deploy-{name}</c>.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// builder.AddViteApp("web", "../web")
    ///     .PublishAsNetlifySite();
    /// </code>
    /// </example>
    [AspireExport(MethodName = "publishAsNetlifySite")]
    public static IResourceBuilder<JavaScriptAppResource> PublishAsNetlifySite(
        this IResourceBuilder<JavaScriptAppResource> builder,
        NetlifyDeployOptions? deployOptions = null,
        IResourceBuilder<ParameterResource>? authToken = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        if (builder.ApplicationBuilder.ExecutionContext.IsPublishMode)
        {
            var appName = builder.Resource.Name;
            var deployerName = $"{appName}-netlify-deploy";

            var deployment = new NetlifyDeploymentResource(
                deployerName,
                builder.Resource,
                deployOptions ?? new NetlifyDeployOptions(),
                authToken);

            _ = builder.ApplicationBuilder.AddResource(deployment)
                .WithParentRelationship(builder.Resource)
                .ExcludeFromManifest()
                .WithPipelineStepFactory(NetlifyDeploymentPipelineSteps.CreateSteps);

            builder.WithAnnotation(new NetlifyDeploymentAnnotation(deployment));
        }

        return builder;
    }

    /// <summary>
    /// Configures the JavaScript app for deployment to Netlify by publishing a prebuilt directory.
    /// </summary>
    /// <param name="builder">The JavaScript app resource builder.</param>
    /// <param name="dir">
    /// The directory containing the prebuilt site to deploy (e.g., <c>"dist"</c>, <c>"build"</c>, <c>".next"</c>).
    /// Resolved relative to the JavaScript app's working directory.
    /// </param>
    /// <param name="authToken">An optional parameter resource containing the Netlify authentication token.</param>
    /// <returns>A reference to the <see cref="IResourceBuilder{T}"/>.</returns>
    /// <remarks>
    /// <para>
    /// Shorthand for
    /// <see cref="PublishAsNetlifySite(IResourceBuilder{JavaScriptAppResource}, NetlifyDeployOptions?, IResourceBuilder{ParameterResource}?)"/>
    /// with <c>Dir = dir</c>. Use it when the build output isn't the app's default (for example Angular's
    /// <c>dist/app/browser</c>). The app is still built by its build script before deploying.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// builder.AddJavaScriptApp("angular", "../angular", "start")
    ///     .PublishAsNetlifySite("dist/angular/browser");
    /// </code>
    /// </example>
    [AspireExportIgnore]
    public static IResourceBuilder<JavaScriptAppResource> PublishAsNetlifySite(
        this IResourceBuilder<JavaScriptAppResource> builder,
        string dir,
        IResourceBuilder<ParameterResource>? authToken = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(dir);

        return builder.PublishAsNetlifySite(new NetlifyDeployOptions { Dir = dir }, authToken);
    }
}