// Copyright (c) David Pine. All rights reserved.
// Licensed under the MIT License.

namespace Aspire.Hosting;

internal static class NetlifyDeployStepNames
{
    /// <summary>Shared step that ensures the Netlify CLI is installed and runnable.</summary>
    public const string Cli = "netlify-cli";

    /// <summary>Shared step that resolves auth tokens (or runs <c>ntl login</c> once).</summary>
    public const string Auth = "netlify-auth";

    /// <summary>Per-site step that installs dependencies and builds the site.</summary>
    public static string Build(string appName) => $"netlify-build-{appName}";

    /// <summary>Per-site step that resolves the site ID and deploys the build output.</summary>
    public static string Deploy(string appName) => $"netlify-deploy-{appName}";
}
