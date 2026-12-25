using System;

namespace ClientPlugin.FrameGen;

/// <summary>
/// Timing of the two flips of one game frame. The interpolant lies between the previous and the current real frame,
/// so it is shown first, and the real frame follows half a frame interval later. Has no game or device references.
/// </summary>
internal sealed class PresentPacer
{
    // Hooks are sparse, so a hook just before the midpoint is better than the next one.
    const double EarlyFraction = 0.05;
    const double CapBelow = 1.12;
    const double UncapAbove = 1.25;

    readonly long _frequency;
    double _interval;
    long _lastFrame;
    long _capChanged;
    long _generatedAt;
    long _realAt;
    double _toReal;
    double _toGenerated;

    internal PresentPacer(long frequency) => _frequency = frequency;

    /// <summary>A real frame waits for its flip.</summary>
    internal bool Held { get; private set; }
    internal bool Capped { get; private set; }
    internal long DueTicks => _generatedAt + (long)(_interval * 0.5);
    internal double IntervalMs => Ms(_interval);
    internal double ToRealMs => Ms(_toReal);
    internal double ToGeneratedMs => Ms(_toGenerated);
    internal int Dropped { get; private set; }

    internal void Reset()
    {
        _interval = _toReal = _toGenerated = 0;
        _lastFrame = _capChanged = _generatedAt = _realAt = 0;
        Held = Capped = false;
        Dropped = 0;
    }

    /// <summary>Called once per game frame, always at the same point of the frame.</summary>
    internal void NoteFrame(long now)
    {
        if (_lastFrame != 0)
        {
            var elapsed = now - _lastFrame;
            // Loading and alt-tab pauses say nothing about the frame rate.
            if (elapsed > 0 && elapsed < _frequency / 4)
                _interval = _interval > 0 ? _interval * 0.95 + elapsed * 0.05 : elapsed;
        }
        _lastFrame = now;
    }

    /// <summary>
    /// When the game alone fills the display, a second flip lands in the same refresh. Uses the smoothed interval and
    /// holds each decision for a second, so one long or short frame does not switch frame generation.
    /// </summary>
    internal bool UpdateCap(long now, int refreshHz)
    {
        if (refreshHz < 30 || _interval <= 0)
            return Capped = false;
        var capped = _interval * refreshHz / _frequency < (Capped ? UncapAbove : CapBelow);
        if (capped != Capped && (_capChanged == 0 || now - _capChanged >= _frequency))
        {
            Capped = capped;
            _capChanged = now;
        }
        return Capped;
    }

    internal void GeneratedPresented(long now)
    {
        if (_realAt != 0 && now - _realAt < _frequency / 4)
            _toGenerated = Smooth(_toGenerated, now - _realAt);
        _generatedAt = now;
        Held = true;
    }

    internal bool Due(long now) => Held && now >= DueTicks - (long)(_interval * EarlyFraction);

    internal void RealPresented(long now)
    {
        if (Held && now - _generatedAt < _frequency / 4)
            _toReal = Smooth(_toReal, now - _generatedAt);
        _realAt = now;
        Held = false;
    }

    internal void Drop()
    {
        if (Held)
            Dropped++;
        Held = false;
    }

    static double Smooth(double average, double value) => average > 0 ? average * 0.95 + value * 0.05 : value;
    double Ms(double ticks) => ticks * 1000.0 / _frequency;
}
