using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using ClientPlugin.FrameGen;
using HarmonyLib;
using ParallelTasks;
using VRage.Library.Utils;
using VRage.Render11.GBufferResolve;
using VRage.Render11.Render;
using VRageRender;

namespace ClientPlugin.Patches;

/// <summary>
/// Points of the next frame, in order, at which the held real frame may be flipped. All run on the render thread
/// before that frame writes to the backbuffer.
/// </summary>
[HarmonyPatch]
internal static class HeldPresentHooks
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.DeclaredMethod(typeof(MyRender11), nameof(MyRender11.Draw), new[] { typeof(bool) });
        yield return AccessTools.DeclaredMethod(typeof(MyRender11), nameof(MyRender11.DrawScene));
        yield return AccessTools.DeclaredMethod(typeof(MyRenderScheduler), nameof(MyRenderScheduler.Done));
        yield return AccessTools.DeclaredMethod(typeof(MyGBufferResolver), nameof(MyGBufferResolver.ConsumeWork));
        yield return AccessTools.DeclaredMethod(typeof(MyTransparentRendering), nameof(MyTransparentRendering.ConsumeWork));
    }

    [HarmonyPriority(Priority.First)]
    static void Prefix() => FrameGenRuntime.PresentHeld(false);
}

/// <summary>
/// The scheduler's jobs take a large part of the frame, often including the moment the held frame is due. The hook is
/// on the batch: MyRenderScheduler.Execute is so small that .NET 10 has inlined it before this patch is installed, and
/// a hook on it never runs. LockImmediateRC is set only around the scheduler's own batch.
/// </summary>
[HarmonyPatch(typeof(DependencyBatch), nameof(DependencyBatch.Execute))]
internal static class HeldPresentDuringJobs
{
    [HarmonyPriority(Priority.First)]
    static void Prefix(ref bool __state)
    {
        __state = MyRender11.LockImmediateRC && FrameGenRuntime.OwnsHeldFrame;
        if (!__state)
            return;
        FrameGenRuntime.PresentHeld(false);
        HeldPresentWorker.Arm();
    }

    static void Finalizer(bool __state)
    {
        if (__state)
            HeldPresentWorker.Disarm();
    }
}

/// <summary>Tone mapping precedes the first write to the backbuffer: the held frame cannot wait longer.</summary>
[HarmonyPatch(typeof(MyToneMapping), nameof(MyToneMapping.Run))]
internal static class HeldPresentDeadline
{
    [HarmonyPriority(Priority.First)]
    static void Prefix() => FrameGenRuntime.PresentHeld(true);
}

/// <summary>
/// The frame limiter sleeps before the next frame starts. When the held frame falls due inside that sleep, flip it on
/// time and let the limiter finish; its own target is absolute, so the frame rate does not change.
/// </summary>
[HarmonyPatch(typeof(WaitForTargetFrameRate), nameof(WaitForTargetFrameRate.Wait))]
internal static class HeldPresentLimiter
{
    static readonly AccessTools.FieldRef<WaitForTargetFrameRate, long> Target =
        AccessTools.FieldRefAccess<WaitForTargetFrameRate, long>("m_targetTicks");
    static readonly AccessTools.FieldRef<WaitForTargetFrameRate, MyGameTimer> Timer =
        AccessTools.FieldRefAccess<WaitForTargetFrameRate, MyGameTimer>("m_timer");

    static void Prefix(WaitForTargetFrameRate __instance)
    {
        if (!FrameGenRuntime.OwnsHeldFrame)
            return;
        try
        {
            if (!__instance.EnableMaxSpeed)
            {
                var limiter = Target(__instance) + __instance.TickPerFrame - Timer(__instance).ElapsedTicks;
                var due = FrameGenRuntime.HeldDueIn;
                if (due > 0 && due <= limiter * (Stopwatch.Frequency / (double)MyGameTimer.Frequency))
                    WaitUntilDue();
            }
        }
        catch (Exception e)
        {
            DebugLog.Write("Limiter prefix: " + e.GetType().Name + ": " + e.Message);
        }
        FrameGenRuntime.PresentHeld(false);
    }

    static void WaitUntilDue()
    {
        var sleep = (int)(FrameGenRuntime.HeldDueIn * 1000 / Stopwatch.Frequency) - 1;
        if (sleep > 0)
            Thread.Sleep(sleep);
        while (FrameGenRuntime.HeldDueIn > 0)
            Thread.SpinWait(20);
    }
}
