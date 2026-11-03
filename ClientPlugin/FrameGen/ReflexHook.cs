using System;
using System.Reflection;

namespace ClientPlugin.FrameGen;

// Optional Anomaly integration; every fallback preserves one Present attempt.
internal static class ReflexHook
{
    static Func<IDisposable> reflexGenerated;
    static Action<Action> reflexPresent;
    static DateTime nextReflexDiscovery;
    static void ResolveReflex()
    {
        if (reflexGenerated != null || DateTime.UtcNow < nextReflexDiscovery) return;
        nextReflexDiscovery = DateTime.UtcNow.AddMilliseconds(250);
        try
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType("ClientPlugin.ShaderFramework.Reflex.ReflexDx11Bridge", false);
                if (type == null) continue;
                var begin = type.GetMethod("BeginGeneratedOutput", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                var present = type.GetMethod("PresentGenerated", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(Action) }, null);
                if (begin?.ReturnType != typeof(IDisposable) || present?.ReturnType != typeof(void)) continue;
                reflexPresent = (Action<Action>)Delegate.CreateDelegate(typeof(Action<Action>), present);
                reflexGenerated = (Func<IDisposable>)Delegate.CreateDelegate(typeof(Func<IDisposable>), begin);
                return;
            }
        }
        catch { reflexGenerated = null;reflexPresent = null; }
    }
    internal static IDisposable BeginReflexGeneratedOutput()
    {
        ResolveReflex();
        try { return reflexGenerated?.Invoke(); }
        catch { return null; }
    }
    internal static void PresentWithReflex(Action present)
    {
        ResolveReflex();
        if (reflexPresent == null) { present();return; }
        bool attempted = false;
        Action once = () =>
        {
            if (attempted) throw new InvalidOperationException("Generated physical Present already attempted");
            attempted = true;present();
        };
        try { reflexPresent(once); }
        catch { if (attempted) throw; }
        // An optional binding may fail before reaching the swapchain or simply
        // return without calling it. Never retry a DXGI call it did attempt.
        if (!attempted) once();
    }

}
