namespace ClientPlugin.FrameGen;

/// <summary>Device-free, reflection-friendly telemetry. Version 1: version, implementation,
/// renderer, enabled, ready, successful generations, last generation failed.
/// Counts are session-local and do not establish that insertion is active now.</summary>
public static class IntegrationStatus
{
    public static object[] GetSnapshot()
    {
        if (Plugin.Instance == null) return null;
        if (AnomalyRenderer.AllowGuestWork)
        {
            if (!FrameGenVulkan.TryRead(out var status)) return null;
            return new object[] { 1, "SE-FG custom warp", "Vulkan", status.Enabled != 0,
                status.Ready != 0, (long)status.GenerateCount, status.LastFailed != 0 };
        }
        if (AnomalyRenderer.AllowDx11Device)
            return Dx11Bridge.Call<object[]>("IntegrationSnapshot");
        return null;
    }
}
