// Copyright (c) David Pine. All rights reserved.
// Licensed under the MIT License.

namespace Aspire.Hosting;

internal static class IInteractionServiceExtensions
{
    [AspireExportIgnore(Reason = "Internal helper used by pipeline steps.")]
    public static bool IsAvailable(
        this IInteractionService interactionService,
        IConfiguration configuration)
    {
        if (interactionService.IsAvailable)
        {
            // We cannot interact when running in CI/CD.
            return CiDetector.IsRunningInCi(configuration) is false;
        }

        return false;
    }
}