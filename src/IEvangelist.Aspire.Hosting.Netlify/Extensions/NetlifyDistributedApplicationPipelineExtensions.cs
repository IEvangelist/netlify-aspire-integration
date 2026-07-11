// Copyright (c) David Pine. All rights reserved.
// Licensed under the MIT License.

namespace Aspire.Hosting;

public static class NetlifyDistributedApplicationPipelineExtensions
{
    /// <summary>
    /// Adds the Netlify deployment pipeline to the distributed application pipeline.
    /// Pairs with <see cref="JavaScriptHostingExtensions.PublishAsNetlifySite(IResourceBuilder{JavaScript.JavaScriptAppResource}, NetlifyDeployOptions, IResourceBuilder{ApplicationModel.ParameterResource})"/>
    /// to deploy JavaScript apps to Netlify.
    /// </summary>
    /// <param name="pipeline">The distributed application pipeline.</param>
    /// <returns>The updated distributed application pipeline.</returns>
    [AspireExport(MethodName = "addNetlifyDeployPipeline")]
    public static IDistributedApplicationPipeline AddNetlifyDeployPipeline(
        this IDistributedApplicationPipeline pipeline)
    {
        pipeline.AddStep(
            name: NetlifyDeployStepNames.CheckNetlifyCli,
            action: NetlifyDeploymentPipelineSteps.CheckForNetlifyCliAsync,
            requiredBy: WellKnownPipelineSteps.Deploy);

        pipeline.AddStep(
            name: NetlifyDeployStepNames.InstallNetlifyCli,
            action: NetlifyDeploymentPipelineSteps.InstallNetlifyCliAsync,
            dependsOn: NetlifyDeployStepNames.CheckNetlifyCli,
            requiredBy: WellKnownPipelineSteps.Deploy);

        pipeline.AddStep(
            name: NetlifyDeployStepNames.AuthenticateNetlifyCli,
            action: NetlifyDeploymentPipelineSteps.AuthenticateWithNetlifyAsync,
            dependsOn: NetlifyDeployStepNames.InstallNetlifyCli,
            requiredBy: WellKnownPipelineSteps.Deploy);

        pipeline.AddStep(
            name: NetlifyDeployStepNames.RunNpmCommands,
            action: NetlifyDeploymentPipelineSteps.RunNpmCommandsAsync,
            dependsOn: NetlifyDeployStepNames.AuthenticateNetlifyCli,
            requiredBy: WellKnownPipelineSteps.Deploy);

        pipeline.AddStep(
            name: NetlifyDeployStepNames.ResolveNetlifySiteId,
            action: NetlifyDeploymentPipelineSteps.ResolveNetlifySiteIdAsync,
            dependsOn: NetlifyDeployStepNames.RunNpmCommands,
            requiredBy: WellKnownPipelineSteps.Deploy);

        pipeline.AddStep(
            name: NetlifyDeployStepNames.DeployToNetlify,
            action: NetlifyDeploymentPipelineSteps.DeployToNetlifyAsync,
            dependsOn: NetlifyDeployStepNames.ResolveNetlifySiteId,
            requiredBy: WellKnownPipelineSteps.Deploy);

        return pipeline;
    }
}