# Single-assembly DX11 initialization

Run the harness against an actual built plugin directory and game Bin64:

```powershell
dotnet run --project Tests/SatelliteRegression.csproj -f net10.0 -- <plugin-bin-directory> <game-Bin64> SpaceEngineersFrameGen sources
```

Use net48 for Legacy outputs and net10.0 for Interim outputs. The assembly name
argument also accepts HdrOutput, Prism.SSGI, and SERT. Run each with both sources
(a generated Pulsar assembly identity) and local (the normal built identity).
The harness lives in SE-FG and can inspect the adjacent projects' output folders.

Each plugin is one assembly, built the same way by MSBuild and by Pulsar from
the hub manifest's source directories. Its DX11 code (SharpDX, VRage.Render11)
is inside that assembly and is reached only by reflection after Anomaly's
operational route says DX11. The assembly declares `[assembly: SEVulkan.DualRenderer]`
so SE-Vulkan does not fall back to DX11 because of those references.

Checks inspect the built access attributes and the DualRenderer opt-in, keep the
DX11 entry unresolved on pending and Vulkan routes, confirm those routes load
neither SharpDX nor VRage.Render11, and exercise safe DX11 callbacks without a GPU
device. FrameGen also checks that an initialization error produces readable
status text and that Vulkan cannot invoke an already resolved entry. SERT
verifies its backend interface and constructor.

The October 14 failure was an empty IgnoresAccessChecksTo assembly name emitted
by Publicizer 2.3. A nonempty, declared game-assembly grant remains necessary
where code accesses internal game members. Directory.Build.targets derives
those grants from Publicize items, including when the input was already publicized.

These tests do not run the game's UI, GPU frame insertion, or Vulkan rendering.
After restarting Pulsar, check FrameGen's Show Status and checkbox from both
Pulsar and Rich HUD on DX11, then check guest status in a Vulkan session.
