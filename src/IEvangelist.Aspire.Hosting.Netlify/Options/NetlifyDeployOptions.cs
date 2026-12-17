// Copyright (c) David Pine. All rights reserved.
// Licensed under the MIT License.

namespace Aspire.Hosting;

/// <summary>
/// Options for deploying to Netlify using the Netlify CLI.
/// For more information, see <see href="https://cli.netlify.com/commands/deploy/">Netlify CLI deploy command documentation</see>.
/// </summary>
[AspireDto]
public sealed class NetlifyDeployOptions
{
    /// <summary>
    /// Specifies the alias for deployment, the string at the beginning of the deploy subdomain.
    /// Useful for creating predictable deployment URLs. Avoid setting an alias string to the same value as a deployed branch.
    /// Alias doesn't create a branch deploy and can't be used in conjunction with the branch subdomain feature.
    /// Maximum 37 characters.
    /// </summary>
    public string? Alias { get; set; }

    /// <summary>
    /// Specify a deploy context for environment variables read during the build
    /// ("production", "deploy-preview", "branch-deploy", "dev") or "branch:your-branch" where "your-branch" is the name of a branch.
    /// Default: dev
    /// </summary>
    public string? Context { get; set; }

    /// <summary>
    /// Create a new site and deploy to it. Optionally specify a name, otherwise a random name will be generated.
    /// Requires <see cref="Team"/> flag if you have multiple teams.
    /// </summary>
    public string? CreateSite { get; set; }

    /// <summary>
    /// Specify a folder to deploy.
    /// </summary>
    public string? Dir { get; set; }

    /// <summary>
    /// For monorepos, specify the name of the application to run the command in.
    /// </summary>
    public string? Filter { get; set; }

    /// <summary>
    /// Specify a functions folder to deploy.
    /// </summary>
    public string? Functions { get; set; }

    /// <summary>
    /// Output deployment data as JSON. The deploy pipeline always requests JSON output so it can report
    /// the deploy URL; this property has no additional effect.
    /// </summary>
    public bool Json { get; set; }

    /// <summary>
    /// A short message to include in the deploy log.
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// Skip the app's build script in the <c>netlify-build-{name}</c> pipeline step. Use this when the
    /// output directory is already built. Commands added with <c>WithNpmCommand</c> or <c>WithNpmRunCommand</c>
    /// still run. The Netlify CLI is always invoked with <c>--no-build</c> because Aspire builds the app.
    /// </summary>
    public bool NoBuild { get; set; }

    /// <summary>
    /// Open project after deploy.
    /// </summary>
    public bool Open { get; set; }

    /// <summary>
    /// Deploy to production if unlocked, create a draft otherwise.
    /// </summary>
    public bool ProdIfUnlocked { get; set; }

    /// <summary>
    /// Print debugging information.
    /// </summary>
    public bool Debug { get; set; }

    /// <summary>
    /// Netlify auth token - can be used to run this command without logging in.
    /// </summary>
    public string? Auth { get; set; }

    /// <summary>
    /// Deploy to production.
    /// </summary>
    public bool Prod { get; set; }

    /// <summary>
    /// A project name or ID to deploy to.
    /// </summary>
    public string? Site { get; set; }

    /// <summary>
    /// Ignore any functions created as part of a previous build or deploy commands, forcing them to be bundled again as part of the deployment.
    /// </summary>
    public bool SkipFunctionsCache { get; set; }

    /// <summary>
    /// Specify team slug when creating a site. Only works with <see cref="CreateSite"/> flag.
    /// </summary>
    public string? Team { get; set; }

    /// <summary>
    /// Timeout to wait for deployment to finish.
    /// </summary>
    public string? Timeout { get; set; }

    /// <summary>
    /// Trigger a new build of your project on Netlify without uploading local files.
    /// </summary>
    public bool Trigger { get; set; }

    internal CliArgs ToArguments(string? dir = null, string? auth = null, string? site = null)
    {
        List<string> args = ["deploy"];
        List<string> redactedArgs = ["deploy"];

        var effectiveDir = dir ?? Dir ?? "./dist";
        var effectiveAuth = auth ?? Auth;
        var effectiveSite = site ?? Site;

        args.AddRange(["--dir", effectiveDir]);
        redactedArgs.AddRange(["--dir", effectiveDir]);

        // Aspire builds the app in the netlify-build step, and parses JSON output for the deploy URL.
        args.AddRange(["--no-build", "--json"]);
        redactedArgs.AddRange(["--no-build", "--json"]);

        // Add all option flags
        if (!string.IsNullOrWhiteSpace(Alias))
        {
            args.AddRange(["--alias", Alias]);
            redactedArgs.AddRange(["--alias", Alias]);
        }

        if (!string.IsNullOrWhiteSpace(Context))
        {
            args.AddRange(["--context", Context]);
            redactedArgs.AddRange(["--context", Context]);
        }

        if (!string.IsNullOrWhiteSpace(CreateSite))
        {
            args.AddRange(["--create-site", CreateSite]);
            redactedArgs.AddRange(["--create-site", CreateSite]);
        }

        if (!string.IsNullOrWhiteSpace(Filter))
        {
            args.AddRange(["--filter", Filter]);
            redactedArgs.AddRange(["--filter", Filter]);
        }

        if (!string.IsNullOrWhiteSpace(Functions))
        {
            args.AddRange(["--functions", Functions]);
            redactedArgs.AddRange(["--functions", Functions]);
        }

        var deployMessage = string.IsNullOrWhiteSpace(Message)
            ? $"aspire deploy {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm:ss} UTC"
            : Message;

        args.AddRange(["--message", deployMessage]);
        redactedArgs.AddRange(["--message", deployMessage]);

        if (Open is true)
        {
            args.Add("--open");
            redactedArgs.Add("--open");
        }

        if (ProdIfUnlocked is true)
        {
            args.Add("--prod-if-unlocked");
            redactedArgs.Add("--prod-if-unlocked");
        }

        if (Debug is true)
        {
            args.Add("--debug");
            redactedArgs.Add("--debug");
        }

        if (!string.IsNullOrWhiteSpace(effectiveAuth))
        {
            args.AddRange(["--auth", effectiveAuth]);
            redactedArgs.AddRange(["--auth", Redact(effectiveAuth)]);
        }

        if (Prod is true)
        {
            args.Add("--prod");
            redactedArgs.Add("--prod");
        }

        if (!string.IsNullOrWhiteSpace(effectiveSite))
        {
            args.AddRange(["--site", effectiveSite]);
            redactedArgs.AddRange(["--site", Redact(effectiveSite)]);
        }

        if (SkipFunctionsCache is true)
        {
            args.Add("--skip-functions-cache");
            redactedArgs.Add("--skip-functions-cache");
        }

        if (!string.IsNullOrWhiteSpace(Team))
        {
            args.AddRange(["--team", Team]);
            redactedArgs.AddRange(["--team", Redact(Team)]);
        }

        if (!string.IsNullOrWhiteSpace(Timeout))
        {
            args.AddRange(["--timeout", Timeout]);
            redactedArgs.AddRange(["--timeout", Timeout]);
        }

        if (Trigger is true)
        {
            args.Add("--trigger");
            redactedArgs.Add("--trigger");
        }

        return ([.. args], [.. redactedArgs]);

        static string Redact(string? value, char redactChar = '*', int maxLength = 5)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "";
            }

            // If the value is shorter than the max length, just redact the whole thing
            if (value.Length <= maxLength)
            {
                return new string(redactChar, maxLength);
            }

            // Otherwise, redact the middle of the string
            var start = value[..2];
            var end = value[^2..];

            return $"{start}{new string(redactChar, maxLength)}{end}";
        }
    }

    internal string ToEnvironmentDescription()
    {
        var environmentDescription = Prod is true
            ? "production"
            : ProdIfUnlocked is true
                ? "production-if-unlocked"
                : !string.IsNullOrEmpty(Alias)
                    ? $"alias: {Alias}"
                    : "preview";

        return environmentDescription;
    }
}
