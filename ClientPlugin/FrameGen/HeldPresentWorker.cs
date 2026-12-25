using System;
using System.Diagnostics;
using System.Threading;
using SharpDX.Direct3D11;
using VRageRender;

namespace ClientPlugin.FrameGen;

/// <summary>
/// Flips the held real frame while the render thread is blocked in the scheduler's jobs, where no hook can run.
/// Those jobs record deferred contexts and leave the immediate context alone (MyRender11.LockImmediateRC). D3D11's own
/// lock is on for that time as well, in case another plugin's job does use it.
/// </summary>
internal static class HeldPresentWorker
{
    static readonly object Gate = new();
    static readonly AutoResetEvent Go = new(false);
    static readonly ManualResetEventSlim Cancel = new(false);
    static Thread _thread;
    static bool _armed;
    static Multithread _multithread;
    static IntPtr _device;

    /// <summary>Render thread, before the jobs start.</summary>
    internal static void Arm()
    {
        if (!FrameGenRuntime.OwnsHeldFrame || !Protect(true))
            return;
        if (_thread == null)
        {
            _thread = new Thread(Run) { IsBackground = true, Name = "SE-FG held present", Priority = ThreadPriority.Highest };
            _thread.Start();
        }
        Cancel.Reset();
        lock (Gate)
            _armed = true;
        Go.Set();
    }

    /// <summary>Render thread, after the jobs. Returns once the worker no longer touches the device.</summary>
    internal static void Disarm()
    {
        bool wasArmed;
        Cancel.Set();
        lock (Gate)
        {
            wasArmed = _armed;
            _armed = false;
        }
        if (wasArmed || _multithread != null)
            Protect(false);
    }

    internal static void Release()
    {
        Disarm();
        _multithread?.Dispose();
        _multithread = null;
        _device = IntPtr.Zero;
    }

    static void Run()
    {
        while (true)
        {
            Go.WaitOne();
            // Sleep to within 1.5 ms of the flip, then spin: a plain wait is about a millisecond late.
            var sleep = (int)(FrameGenRuntime.HeldDueIn * 1000 / Stopwatch.Frequency - 1.5);
            if (sleep > 0)
                Cancel.Wait(sleep);
            while (!Cancel.IsSet && FrameGenRuntime.HeldDueIn > 0)
                Thread.SpinWait(20);
            lock (Gate)
            {
                if (!_armed || Cancel.IsSet)
                    continue;
                _armed = false;
                FrameGenRuntime.PresentHeldFromWorker();
            }
        }
    }

    static bool Protect(bool on)
    {
        try
        {
            var context = MyRender11.RC?.DeviceContext;
            if (context == null)
                return false;
            if (_multithread == null || _device != context.NativePointer)
            {
                _multithread?.Dispose();
                _multithread = context.QueryInterface<Multithread>();
                _device = context.NativePointer;
            }
            _multithread.SetMultithreadProtected(on);
            return true;
        }
        catch (Exception e)
        {
            DebugLog.Write("Held present worker: " + e.GetType().Name + ": " + e.Message);
            return false;
        }
    }
}
