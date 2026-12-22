# SignPath Foundation application template

Use this template after you publish the public repository and the first release
(see [SIGNPATH.md](SIGNPATH.md), "Before you apply"). Copy the short fields and
the text blocks into the form at <https://signpath.org/apply>.

## Fill in these placeholders

| Placeholder | Replace with |
| --- | --- |
| `YOUR-GITHUB-USERNAME` | Your GitHub user name |
| `YOUR-REPO` | Your GitHub repository name |
| `[YOUR-FIRST-NAME]` | Your real first name |
| `[YOUR-LAST-NAME]` | Your real last name |
| `[YOUR-FULL-NAME]` | Your real first and last name |
| `[YOUR-EMAIL]` | The email address you want SignPath to use |
| `[PUBLISH-DATE]` | Date of the first public release (for example `22 December 2026`) |
| `[APPLICATION-DATE]` | Date you submit the application |
| `[STAR-COUNT]` | Real GitHub star count on the application day |
| `[FORK-COUNT]` | Real GitHub fork count on the application day |
| `[DOWNLOAD-COUNT]` | Real download count for release v1.0.0 |
| `[ISSUE-COUNT]` | Real issue count on the application day |
| `[PR-COUNT]` | Real pull request count on the application day |
| `[COMMUNITY-LINKS]` | Real links to posts or videos, or `No community posts or videos yet.` |
| `[DISCOVERY-CHANNELS]` | Real discovery channels and links, or `No other channels yet.` |

Use real numbers from GitHub on the day you apply. Do not guess or invent them.
SignPath reviews applications by hand.

## Short fields

| Field | Text |
| --- | --- |
| Project Name | MEA Free VR |
| Repository URL | `https://github.com/YOUR-GITHUB-USERNAME/YOUR-REPO` |
| Homepage URL | `https://github.com/YOUR-GITHUB-USERNAME/YOUR-REPO` |
| Download URL | `https://github.com/YOUR-GITHUB-USERNAME/YOUR-REPO/releases/latest` |
| Privacy Policy URL | `https://github.com/YOUR-GITHUB-USERNAME/YOUR-REPO/blob/main/README.md#privacy` |
| Wikipedia URL | Leave empty |
| Tagline | Free stereo 3D VR setup for Mass Effect: Andromeda on Windows 10/11. |
| Category | Choose the closest option to games or multimedia. This is a game tool. |
| Maintainer Type | Individual |
| Build System | GitHub Actions |
| First Name | `[YOUR-FIRST-NAME]` |
| Last Name | `[YOUR-LAST-NAME]` |
| Email | `[YOUR-EMAIL]` |

If the form has a license field, enter `MIT`.

## Description

```text
MEA Free VR is a free, open-source Windows app and installer. It sets up stereo 3D VR for Mass Effect: Andromeda with Geo-11 Katanga VR and Osiris VR Viewer. It is a small app, not a native VR conversion. It gives stereo 3D on a large curved screen in the headset, with optional head-look. It does not add motion controllers or room-scale movement. The app is written in C# for .NET Framework 4.x (WinForms). The installer uses Inno Setup 6. The repository is MIT licensed. It has no proprietary components.

The app finds the game, downloads the three community components from their official public sources, checks their pinned SHA-256 hashes, backs up files with the same name, and installs them. The third-party archives are not in the repository or the installer, and they are not re-signed. The installer is per-user and needs no administrator rights. The app has no telemetry and no automatic update service. It uses the network only when the user clicks "Install / Repair Mod" or opens a link. The README has the privacy statement and links to the third-party privacy policies.

We would like SignPath Foundation code signing because the unsigned setup can trigger the Windows "unknown publisher" warning or the SmartScreen warning, and Windows Smart App Control can block it on Windows 11. Users should not have to turn off security features to run a free game tool. A trusted signature lets users check the publisher and lets Smart App Control allow the installer. Signing will cover our own files: MEAFreeVR.exe, the uninstaller (unins000.exe), and MEAFreeVR-Setup-1.0.0.exe. Geo-11, Osiris VR Viewer, and the 3D fix keep their own signatures and terms.

Releases are built from tagged commits by a GitHub Actions workflow on GitHub-hosted windows-latest runners. The workflow runs the unit tests, builds the app, signs the app and uninstaller engine in request 1, builds the setup, signs the setup in request 2, checks all signatures and timestamps, and runs a silent install and uninstall test. Every signing request needs manual approval. The project has one maintainer, [YOUR-FULL-NAME] (GitHub: YOUR-GITHUB-USERNAME), who is the author, reviewer, and approver. MFA is enabled on GitHub, and I will enable it on SignPath before I use the account. The code signing policy is at https://github.com/YOUR-GITHUB-USERNAME/YOUR-REPO#code-signing-policy. The first public release, v1.0.0, is available now as an initial unsigned build. After approval, the workflow will replace that asset with the signed installer.
```

## Reputation

```text
MEA Free VR was first published on GitHub on [PUBLISH-DATE] under the MIT license. As of [APPLICATION-DATE], the repository has [STAR-COUNT] stars and [FORK-COUNT] forks. Release v1.0.0 has been downloaded [DOWNLOAD-COUNT] times from GitHub. The repository has [ISSUE-COUNT] issues and [PR-COUNT] pull requests. Community posts and videos: [COMMUNITY-LINKS] The project is new and has one maintainer. It has 16 automated unit tests that run in CI, and the release workflow verifies all three signatures before it publishes.
```

If the project is brand new, say so plainly and list any real public activity.
SignPath Foundation asks for verifiable reputation for downloadable programs
and can say no.

## Primary Discovery Channel

```text
GitHub search and the GitHub releases page. [DISCOVERY-CHANNELS]
```

## Before you submit

- Replace every placeholder in this file. Check that no `YOUR-` or `[` remains.
- Check that the repository URL, release URL, privacy URL, and Code signing
  policy link load in a browser without a GitHub login.
- Make sure the README and the release page contain your GitHub user name in
  the Code signing policy section. See `SIGNPATH.md`, "Before you apply".
- Make sure the first release is published, not a draft, and has
  `MEAFreeVR-Setup-1.0.0.exe` attached.
- Use real GitHub numbers from the day you apply. Update `[PUBLISH-DATE]` to the
  real first release date.
