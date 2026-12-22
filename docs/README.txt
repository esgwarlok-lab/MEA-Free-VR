MEA FREE VR 1.0.0 - QUICK GUIDE
==============================

MEA Free VR sets up a free stereo VR mod for Mass Effect: Andromeda. It uses
Geo-11 Katanga VR, the Andromeda 3D fix, and Osiris VR Viewer. It does not use
vorpX and does not need a paid tool.

QUICK START
-----------
1. Connect your headset and start its OpenXR runtime (SteamVR, Meta Quest Link,
   Pimax OpenXR, Virtual Desktop, etc.).
2. Open MEA Free VR.
3. Check the "Game folder" field. If it is empty, click Browse and choose the
   folder that contains MassEffectAndromeda.exe.
4. Click "Install / Repair Mod". The app downloads about 30 MB from the official
   public sources and checks each file's SHA-256 hash.
5. Start the game in flat mode once if you have never run it before, then close it.
   (This lets the game create its settings and profile.)
6. Click "Launch VR". Osiris opens first, then Mass Effect: Andromeda starts.
   Osiris switches to the full-resolution geo-11 stream when the game starts.
   If the image looks flat or doubled, open the Osiris panel and choose Full-SBS.

TIPS
----
- Osiris shows the game on a curved screen in your headset. Head-look is optional:
  enable Mouse Emulation or Joystick Emulation in Osiris. For mouse emulation in an
  elevated game, run Osiris as administrator. Joystick emulation needs ViGEmBus.
- If Osiris lags or artifacts appear on a wireless headset, try a USB link cable.
- If the headset image is black, make sure your OpenXR runtime is active, Osiris
  is running, and Osiris is set to Full-SBS. If needed, try borderless windowed
  mode in the game.
- Start with default depth settings. You can tune dm_convergence and dm_separation
  in the game's d3dxdm.ini. Larger dm_separation gives more depth.
- In the game, the fix has keyboard presets for depth and HUD. See the comments in
  d3dxdm.ini and the HelixMod page for details.

FIRST-PERSON CAMERA MODS (OPTIONAL)
-----------------------------------
Open "First-person mods" in the app for the links and steps. You need Frosty Mod
Manager and a mod from Nexus Mods. Apply the mod in Frosty, start Osiris with
"Open Osiris" in MEA Free VR, then launch the game from Frosty Mod Manager.
Frosty works best with the Steam version.

TROUBLESHOOTING
---------------
- "Game not found": click Browse and select the folder with MassEffectAndromeda.exe.
- "Install failed" with a checksum message: the upstream file may have changed.
  Open the source page below, download the named file, put it in the cache folder
  shown in the error, and try again. The cache is:
  %LOCALAPPDATA%\MEAFreeVR\cache
- "Runtime not ready": set an active OpenXR runtime in your headset software.
  In SteamVR: Settings > OpenXR > Set SteamVR as OpenXR Runtime.
- To see what the app did, click "Open log" at the bottom of the window.
- "Remove Mod" deletes the Geo-11 files and restores any original files that were
  backed up. It does not touch saves or Frosty mods. If Geo-11 was installed by
  another tool, MEA Free VR leaves it alone.

SOURCE PAGES
------------
Geo-11:             https://github.com/ThreeDeeJay/geo-11/releases
Andromeda 3D fix:   https://helixmod.blogspot.com/2020/04/mass-effect-andromeda.html
Osiris VR Viewer:   https://github.com/BerZerker96/Osiris-Vr-Viewer
Frosty Mod Manager: https://github.com/CadeEvs/FrostyToolsuite/releases/latest

This guide is for personal use. Respect the licenses and terms of every tool.
