# MEA Free VR

Free stereo VR setup for **Mass Effect: Andromeda** on Windows 10/11 (64-bit).

MEA Free VR is a small Windows app and installer. It downloads free community
components from their official public sources, checks their SHA-256 hashes, and
sets up stereo VR for Mass Effect: Andromeda. **It does not use vorpX and needs no
paid VR tool.**

> **Scope:** this is true stereo 3D on a large curved screen in your headset
> (Geo-11 Katanga VR + Osiris VR Viewer). Optional head-look uses Osiris mouse or
> gamepad emulation. It is **not** a native VR conversion and does not add motion
> controllers, room-scale movement, or hand interaction.

## What gets installed

| Component | Version | Source | Where |
| --- | --- | --- | --- |
| Geo-11 VirtualReality / VRScreenCap-OpenXR | v0.6.56 | [ThreeDeeJay/geo-11](https://github.com/ThreeDeeJay/geo-11/releases) | Game folder (x64 DLLs, `d3dxdm.ini`) |
| Mass Effect Andromeda 3D fix | 1.21 | [HelixMod / 3dsurroundgaming](https://3dsurroundgaming.com/3DVision/MassEffectAndromeda_ver.1.21.rar) | Game folder (`d3dx.ini`, `ShaderFixes\`) |
| Osiris VR Viewer | 1.57 | [BerZerker96/Osiris-Vr-Viewer](https://github.com/BerZerker96/Osiris-Vr-Viewer/releases) | `viewer\` in the app folder |

Optional first-person camera mods (Nexus Mods 771, 848, 845; applied with Frosty
Mod Manager) are linked and explained in the app, but are not bundled.

The third-party archives are **not redistributed** in this repository or in the
installer. They are downloaded at runtime from the official URLs above and
verified against pinned hashes before use. See [docs/README.txt](docs/README.txt)
and [docs/FIRST-PERSON-MODS.txt](docs/FIRST-PERSON-MODS.txt).

### Pinned downloads

| File | SHA-256 |
| --- | --- |
| `geo-11_v0.6.56_-_VirtualReality_-_VRScreenCap-OpenXR.zip` | `1014c0463ad861818347aac2bbe811f9b250bdc49d039c65ec626422c67be725` |
| `MassEffectAndromeda_ver.1.21.rar` | `90038dbb4efcd2805ed30b18c51308bba0ed6dda32e5228cee1da5236768e3c3` |
| `Osiris.Vr.Viewer.1.57.zip` | `cdeb9eacb54a53ba834f5f35532abcabb54b1d15e98fdc682d5ca6b4f5d20be5` |

## Requirements

- Mass Effect: Andromeda (Steam or EA app), installed.
- PC VR headset and an active OpenXR runtime (SteamVR, Meta Quest Link, Pimax
  OpenXR, Virtual Desktop, etc.). A wired PCVR link is recommended.
- Windows 10/11 x64. `%SystemRoot%\System32\tar.exe` (bsdtar, included with
  Windows 10 1803+ and Windows 11) is used to unpack the RAR fix.
- .NET Framework 4.x (included with Windows 10/11).
- Internet access during "Install / Repair Mod" (about 30 MB per fresh install;
  later installs reuse the cache in `%LOCALAPPDATA%\MEAFreeVR\cache`).

## Install and use

1. Run `MEAFreeVR-Setup-1.0.0.exe`. It is per-user and needs no administrator
   rights. Default install folder: `%LOCALAPPDATA%\Programs\MEA Free VR`.
2. MEA Free VR opens. Select the game folder if it was not detected.
3. Click **Install / Repair Mod**. The app downloads, verifies, backs up existing
   same-name files, and installs Geo-11 + the 3D fix into the game folder and
   Osiris into the app folder.
4. Start your OpenXR runtime, then click **Launch VR**. Osiris starts first, then
   Andromeda starts through Steam or the EA app.

The app sets Full-SBS (`stereo_mode = 2`) in Osiris `presets\default.json`. If
that preset already exists (for example from an earlier Osiris install), the app
keeps your file unchanged.

**Remove Mod** removes only files that the app installed and restores any backups.
**Uninstall MEA Free VR** runs the same cleanup before removing the app. Saves
and Frosty mods are not touched.

### First-person mods (optional)

The app has a **First-person mods** button with links to Nexus Mods 771, 848, and
845 and the steps for Frosty Mod Manager. See [docs/FIRST-PERSON-MODS.txt](docs/FIRST-PERSON-MODS.txt).
For a Frosty launch, click **Open Osiris** in the app, then launch the game from
Frosty Mod Manager (not with **Launch VR**).

## Build from source

The app uses only the .NET Framework 4.x compiler (`csc.exe`, C# 5, WinForms) and
Inno Setup 6. No NuGet packages and no admin rights are needed.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

The build script:

1. Regenerates `assets\meavr.ico` and `assets\meavr-256.png` with `tools\make-icon.ps1`.
2. Runs the tests in `tests\run-tests.ps1` (16 tests, compiled in memory).
3. Compiles `build\app\MEAFreeVR.exe` with `tools\build-app.ps1` (includes
   `src\AssemblyInfo.cs` version metadata).
4. If a signing identity is configured, signs the app. See [Code signing](#code-signing-smart-app-control-and-application-control). For the free open-source route, use the SignPath workflow instead; see [Free OSS route](#free-oss-route-signpath-foundation).
5. Downloads Inno Setup to `.buildtools\InnoSetup` if needed, with signature
   verification in `tools\fetch-innosetup.ps1`.
6. Compiles `installer\MEAFreeVR.iss` to `dist\MEAFreeVR-Setup-1.0.0.exe`.
   On a signed build, Inno Setup also signs the setup and the generated
   uninstaller with the same certificate.

```powershell
# Unit tests only
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run-tests.ps1

# Manual compile
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" -nologo -target:winexe -platform:anycpu -optimize+ `
  -win32icon:assets\meavr.ico -win32manifest:src\app.manifest -out:build\app\MEAFreeVR.exe `
  -r:System.Windows.Forms.dll -r:System.Drawing.dll -r:System.Core.dll `
  -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll `
  src\AssemblyInfo.cs src\Program.cs src\Core.cs src\StackInstaller.cs src\Ui.cs src\ProgressForm.cs src\FirstPersonForm.cs src\MainForm.cs
```

The tests are compiled in memory by PowerShell `Add-Type` (inside `run-tests.ps1`).
That keeps them runnable on PCs where Windows Smart App Control or an Application
Control policy blocks unsigned executables. To sign the app and installer, see
the next section.

## Code signing (Smart App Control and Application Control)

The build script can Authenticode-sign the app and the setup with one
code-signing certificate:

- `build\app\MEAFreeVR.exe` (the installed app) is signed before Inno Setup
  packages it. The installed copy keeps the signature.
- `dist\MEAFreeVR-Setup-1.0.0.exe` (Setup) is signed by Inno Setup's Sign Tool.
- `unins000.exe` and Setup's temporary self-copies are signed by Inno Setup with
  the same Sign Tool. The signed build sets `SignedUninstaller=yes`.

The signature uses SHA-256 and a timestamp server (DigiCert by default). The
helper is `tools\sign-code.ps1`. It uses Windows PowerShell
`Set-AuthenticodeSignature`, so the Windows SDK is not required.

### What Windows requires

- **Smart App Control:** a valid signature from a certificate issued by a CA in
the Microsoft Trusted Root Program is allowed when Microsoft's app intelligence
has no prediction. Unsigned apps are blocked unless they have a good reputation.
A self-signed certificate does not work for public users.
  See [Sign your app for Smart App Control compliance](https://learn.microsoft.com/en-us/windows/apps/develop/smart-app-control/code-signing-for-smart-app-control).
- **Application Control (AppLocker, App Control for Business, WDAC):** signing is
  necessary, but it is not enough by itself. The policy on each managed PC must
trust your signer. The device administrator must add a publisher rule (AppLocker)
or a signer/certificate rule (App Control for Business) for your certificate.
  See [App Control and AppLocker overview](https://learn.microsoft.com/en-us/windows/security/application-security/application-control/app-control-for-business/appcontrol-and-applocker-overview).
- Use a code-signing certificate from a public CA (OV or EV), Microsoft Azure
  Artifact Signing (formerly Trusted Signing), or a free open-source signing
  service such as SignPath Foundation. A certificate from an organization's
  internal CA works only on PCs that trust that CA and allow it in policy. See
  [Code signing options for Windows app developers](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/code-signing-options).


### Build a signed installer

1. Get a code-signing certificate with a private key and the Code Signing usage.
   Use one of these identities:
   - **Certificate in the Windows store:** import the certificate and private key
     into `CurrentUser\My` (or `LocalMachine\My`). Use its SHA-1 thumbprint:

     ```powershell
     $env:MEAVR_SIGN_THUMBPRINT = "0123456789ABCDEF0123456789ABCDEF01234567"
     powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -RequireSigning
     ```

   - **PFX file:** keep the PFX in a safe folder and put its password in the
     `MEAVR_SIGN_PFX_PASSWORD` environment variable. Do not put the password in
     a file or in a command line. In CI, load it from a secret store.

     ```powershell
     $env:MEAVR_SIGN_PFX = "C:\secure\meavr-codesign.pfx"
     $env:MEAVR_SIGN_PFX_PASSWORD = "your-password"
     powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -RequireSigning
     Remove-Item Env:MEAVR_SIGN_PFX_PASSWORD
     ```

   - **Cloud certificate in the Windows store (Certum SimplySign, SSL.com
     eSigner CKA):** start the cloud signing session, then use its certificate
     thumbprint with `-UseSignTool`. The build calls `signtool.exe` for the app,
     setup, uninstaller, and Setup self-copies. If `signtool.exe` is missing,
     `build.ps1` downloads a Microsoft-signed copy with
     `tools\fetch-signtool.ps1`.

     ```powershell
     # Certum SimplySign (start SimplySign Desktop first)
     $env:MEAVR_SIGN_THUMBPRINT = "0123456789ABCDEF0123456789ABCDEF01234567"
     powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -UseSignTool -TimestampUrl http://time.certum.pl -RequireSigning

     # SSL.com eSigner CKA
     powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Thumbprint 0123456789ABCDEF0123456789ABCDEF01234567 -UseSignTool -TimestampUrl http://ts.ssl.com -RequireSigning
     ```

     Keep the cloud key app active and approve phone or PIN prompts while the
     build signs. Certum SimplySign sessions expire after about two hours;
     reconnect before you build if needed.

   You can also pass `-Thumbprint` or `-PfxPath` to `build.ps1`. The PFX
   password is always read from `MEAVR_SIGN_PFX_PASSWORD`. `-UseSignTool` works
   only with a certificate thumbprint, not a PFX file.
2. **Timestamp:** the default server is `http://timestamp.digicert.com`.
   Change it with `-TimestampUrl` or `MEAVR_SIGN_TIMESTAMP_URL`. A signed build
   fails when no timestamp comes back. Use `-NoTimestamp` only for local tests;
   do not release that build.
3. **Build checks:** `build.ps1` fails when signing configuration is wrong, when
   the app or setup signature or timestamp is missing, or when the setup signer
   does not match the app signer. `-RequireSigning` fails the build when no
   signing identity is configured, so a release cannot be unsigned by mistake.
4. **Verify** on a PC that trusts the certificate chain:

   ```powershell
   Get-AuthenticodeSignature .\build\app\MEAFreeVR.exe | Format-List Status, SignerCertificate, TimeStamperCertificate
   Get-AuthenticodeSignature .\dist\MEAFreeVR-Setup-1.0.0.exe | Format-List Status, SignerCertificate, TimeStamperCertificate
   # After install:
   Get-AuthenticodeSignature "$env:LOCALAPPDATA\Programs\MEA Free VR\MEAFreeVR.exe" | Format-List Status, SignerCertificate, TimeStamperCertificate
   Get-AuthenticodeSignature "$env:LOCALAPPDATA\Programs\MEA Free VR\unins000.exe" | Format-List Status, SignerCertificate, TimeStamperCertificate
   ```

   `Status` should be `Valid`. The build script prints the chain status on the
   build PC. If it is not `Valid`, install the full certificate chain (and the
   trusted root) on the build PC, and test on a target PC before release.
5. **Secrets:** keep private keys and passwords out of the repository.
   `.gitignore` excludes `*.pfx`, `*.p12`, `*.pvk`, and `*.key`.

This helper supports a PFX file or a certificate with a private key in the
Windows certificate store. The store certificate can use Windows PowerShell
`Set-AuthenticodeSignature`, or `signtool.exe` with `-UseSignTool` for cloud or
hardware key providers. Services that use their own signing tool, such as Azure
Artifact Signing with its dlib, are not built into this helper. Use that tool to
sign the same files, or pass its command to Inno Setup's Sign Tool.

Signing covers MEA Free VR's own files: the app, Setup, and the uninstaller.
Geo-11, Osiris VR Viewer, and the game files are third-party binaries with their
own signatures, reputation, and policy requirements. They are not re-signed.

The prebuilt installer in `dist` is unsigned unless a signing certificate was
configured for that build. No certificate or private key is included in this
repository.

### Free OSS route: SignPath Foundation

For an open-source project, [SignPath Foundation](https://signpath.org/) signs
GitHub Actions builds for free. This repository is ready for that route:

- `.github/workflows/release-signpath.yml` builds from source on a GitHub-hosted
  `windows-latest` runner and sends two signing requests to SignPath:
  1. the app and the Inno Setup uninstaller engine;
  2. the final setup, which embeds the signed app and uninstaller.
- `signpath/app-and-uninstaller.xml` and `signpath/setup.xml` are the artifact
  configurations. The metadata restrictions include Inno Setup's padded
  `ProductName` and `ProductVersion`; do not reformat these files.
- `tools/signpath-prepare.ps1`, `tools/signpath-finish.ps1`, and
  `tools/verify-signed-release.ps1` run the two-pass build and verify the signed
  setup, the installed app, and the uninstaller.

SignPath Foundation reviews each project by hand. The repository must be public,
and the project must already have a release before you apply. The signing
certificate and private key stay at SignPath. The workflow runs on a `v*` tag or
on a manual run, and each of its two signing requests needs manual approval.
See [Code signing policy](#code-signing-policy) and
[docs/SIGNPATH.md](docs/SIGNPATH.md) for the full steps: publish, first release,
apply, SignPath project, GitHub settings, and signed release.

### Project layout

```
.github\       GitHub Actions workflow for the free SignPath release build
assets\        generated icon (ico + png)
docs\          user guides, SignPath setup guide, and application template
installer\     Inno Setup script and "before you install" page
signpath\      SignPath artifact configurations
src\           C# WinForms app (detection, installer logic, UI)
tests\         C# test harness and PowerShell runner
tools\         icon generator, app/installer helpers, downloaders, signing helpers
build.ps1      one-step build: icon, tests, app, optional signing, installer
```

### App arguments and files

- `MEAFreeVR.exe` opens the GUI. A single-instance mutex `MEAFreeVR_SingleInstance`
  is used by the app and by the Inno uninstaller check.
- `MEAFreeVR.exe --launch` installs the stack if needed, then starts Osiris and
  Andromeda.
- `MEAFreeVR.exe --uninstall-mod [--quiet]` restores and removes the Geo-11 mod
  (used by the Inno uninstaller).
- Data folder: `%LOCALAPPDATA%\MEAFreeVR` (`cache\`, `backup\`, `mod-state.ini`,
  `settings.ini`, `meafreevr.log`).

## Privacy

MEA Free VR does not collect or send personal data. It has no telemetry and no
automatic update service. It reads local game and registry paths to find the
game and the OpenXR runtime. Settings, logs, cache, and backups stay on your PC
in `%LOCALAPPDATA%\MEAFreeVR`; the uninstaller removes that folder.

The only network contacts happen when you choose them:

- **Install / Repair Mod** downloads Geo-11 and Osiris VR Viewer from GitHub
  (`github.com`) and the Andromeda 3D fix from `3dsurroundgaming.com`. These
  services receive normal web request data, such as your IP address, under
  their own privacy policies. See, for example,
  [GitHub's privacy statement](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement).
- Buttons and links open GitHub, Nexus Mods, HelixMod, and
  `3dsurroundgaming.com` pages in your browser. Those sites have their own
  privacy policies. See, for example,
  [Nexus Mods' privacy policy](https://help.nexusmods.com/article/20-privacy-policy).

## Code signing policy

Free code signing provided by SignPath.io, certificate by SignPath Foundation.

- Authors and reviewers: [esgwarlok-lab](https://github.com/esgwarlok-lab) (solo maintainer)
- Approvers: [esgwarlok-lab](https://github.com/esgwarlok-lab)
- Privacy policy: see [Privacy](#privacy).
- Signed files: the setup `MEAFreeVR-Setup-1.0.0.exe`, the installed app
  `MEAFreeVR.exe`, and the uninstaller `unins000.exe`. Every signing request
  needs manual approval by the approver before SignPath signs it.

See [docs/SIGNPATH.md](docs/SIGNPATH.md) for the signing setup.

## Sources, credits, and license

- Geo-11 by the Geo-11 authors; VirtualReality / VRScreenCap-OpenXR packaging by
  ThreeDeeJay. See its release page for license terms and credits.
- Mass Effect Andromeda 3D fix by DarkStarSword, Helifax, and the HelixMod
  community. See the HelixMod page for credits and terms.
- Osiris VR Viewer by BerZerker96, MIT license.
- Frosty Mod Manager by CadeEvs and contributors; Nexus Mods camera mods by their
  authors.

MEA Free VR's own code, installer, scripts, and docs are MIT licensed; see
[LICENSE.txt](LICENSE.txt). It is not affiliated with BioWare, Electronic Arts,
HelixMod, the Geo-11 authors, or Osiris VR Viewer.
