// Copyright (c) David Pine. All rights reserved.
// Licensed under the MIT License.

namespace Aspire.Hosting;

/// <summary>
/// The subset of <c>ntl deploy --json</c> output used by the deploy pipeline.
/// </summary>
internal sealed record class NetlifyDeployResult(
    string? SiteId,
    string? SiteName,
    string? DeployId,
    string? DeployUrl,
    string? Url,
    string? Logs);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(NetlifyDeployResult))]
internal sealed partial class NetlifyDeployResultJsonContext : JsonSerializerContext;
