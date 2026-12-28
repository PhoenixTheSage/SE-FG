# SE-FG changelog

## 1.7.0 — 2026-12-28

- Show the interpolated frame before the real frame it leads to. It was shown after it, so motion stepped forward, back and forward again and generation was hard to see. The real frame now follows half a frame interval later.
- DX11: the game's own Present shows the interpolant. The finished real frame is kept and shown during the next frame's work, or during the frame limiter's sleep, without blocking the render thread. A helper thread shows it while the render thread waits for the scheduler's jobs. If composing the interpolant fails, the real frame is shown as usual.
- Vulkan: needs the SE-Vulkan build that paces both presents from its own thread; older builds keep the old order.
- Decide "the game already fills the display" from the smoothed frame interval and at most once a second, so single frames no longer switch generation off and on. Skip the scene and HUD copies while generation is idle on DX11.
- The overlay says when no frame is generated and why ("FG  idle · 236 game · display 240 Hz").
- The DX11 status page reports the measured spacing of the two presents.
- The held real frame on DX11 carries no Reflex generated-output markers: Anomaly's Reflex bridge only accepts a generated frame after the real one.

## 1.6.2 — 2026-12-12

- Build the DX11 code into the plugin assembly instead of a separate `*.Dx11.dll`. Pulsar compiles one assembly per hub entry, so PluginHub installs never received the satellite; DX11 hub users now get the full DX11 path. The DX11 code is reached only by reflection after Anomaly commits DX11, so Vulkan sessions never load SharpDX or `VRage.Render11`.
- Declare `[assembly: SEVulkan.DualRenderer]` so SE-Vulkan accepts the plugin's DX11 references. Deploy removes a satellite left by an older build.
- Align the source (PluginHub) and MSBuild assembly versions with the release version.

## 1.6.1 — 2026-12-09

- Declare Anomaly owned-product demand (velocity, depth, Hi-Z, history, reactive mask) while enabled and release it on disposal, so Anomaly can skip producers nobody needs; older Anomaly hosts keep their existing behavior.

## 1.6.0 — 2026-11-03

- Expose versioned device-free readiness and generation counters for DX11 compute interpolation and Vulkan warp.
- Route DX11 generated output and extra presentation through Anomaly Reflex when available.
- Read the active desktop output refresh rate for windowed DX11 instead of preferring the nominal swapchain mode.

## 1.5.2 — 2026-10-23

- Retry Vulkan status discovery when the native module has not loaded yet instead of permanently latching it missing.
- Release the extra-present request on disposal.
- Remove the stale blanket reactive-mask absence line; renderer evidence already reports current volume-reactive availability.

## 1.5.1 — 2026-10-14

- Bind the DX11 companion to the live Pulsar core and release its assembly resolver on disposal.
- Guard device invocation by renderer route and preserve readable companion failures in the shared status report.
- Build/deploy matched companions with separate NuGet/intermediate state and valid game access grants; remove unnecessary shared Publicizer use.
- Move diagnostics to a dedicated Status page and add local/source companion regression coverage for FrameGen, HDR, SSGI, and SE-RT.

## 1.5.0 — previous release

Release 1.5.0 Vulkan frame generation

Version: 1.4.2 -> 1.5.0 (minor).

Changelog:
- Move the DX11 interpolant into SpaceEngineersFrameGen.Dx11.dll.
- On Vulkan, request the same bidirectional warp and its extra immediate present through Anomaly display services.
- Sample catalog velocity when history is valid, and seed when InvalidateHistory clears it.

Co-authored-by: Cursor <cursoragent@cursor.com>
