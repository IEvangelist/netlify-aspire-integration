// Copyright (c) David Pine. All rights reserved.
// Licensed under the MIT License.

namespace Aspire.Hosting;

/// <summary>
/// Pipeline extensions for the Netlify hosting integration.
/// </summary>
public static class NetlifyDistributedApplicationPipelineExtensions
{
    /// <summary>
    /// No longer required. Netlify deployment steps are now registered automatically by
    /// <see cref="JavaScriptHostingExtensions.PublishAsNetlifySite(IResourceBuilder{JavaScript.JavaScriptAppResource}, NetlifyDeployOptions?, IResourceBuilder{ApplicationModel.ParameterResource}?)"/>.
    /// </summary>
    /// <param name="pipeline">The distributed application pipeline.</param>
    /// <returns>The unchanged distributed application pipeline.</returns>
    [Obsolete("Netlify deployment steps are registered automatically by PublishAsNetlifySite. Remove this call.")]
    [AspireExport(MethodName = "addNetlifyDeployPipeline")]
    public static IDistributedApplicationPipeline AddNetlifyDeployPipeline(
        this IDistributedApplicationPipeline pipeline)
    {
        ArgumentNullException.ThrowIfNull(pipeline);

        return pipeline;
    }
}
