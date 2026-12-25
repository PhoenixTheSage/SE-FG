using System;

namespace ClientPlugin.FrameGen;

/// <summary>The corner line. Says plainly when no frame is generated, and why.</summary>
internal static class OverlayLine
{
    internal static string Format(string path, float gameFps, float displayFps, int refreshHz)
    {
        var game = gameFps.ToString("0") + " game";
        switch (path)
        {
            case "vsync":
                return "FG  idle · " + game + " · VSync on";
            case "refresh-cap":
            case "refresh-uncap":
                return "FG  idle · " + game + " · display " + refreshHz + " Hz";
            case "no-immediate":
            case "no-pacing":
                return "FG  off · " + game + " · unsupported present mode";
        }
        // Single skipped frames (camera cuts, no free image) must not make the line flicker.
        if (gameFps > 0 && displayFps < gameFps * 1.05f && path?.StartsWith("interpolated", StringComparison.Ordinal) != true)
            return "FG  waiting · " + game;
        return "FG  " + game + " · " + displayFps.ToString("0") + " disp";
    }
}
