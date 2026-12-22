# Free code signing with SignPath Foundation

This project is ready for the free [SignPath Foundation](https://signpath.org/)
code-signing service. SignPath signs builds from a public GitHub repository on
GitHub-hosted runners. The certificate and private key stay at SignPath.

The signed files are `MEAFreeVR.exe`, the uninstaller (`unins000.exe`), and
`MEAFreeVR-Setup-1.0.0.exe`. A valid signature from a publicly trusted CA is the
part Smart App Control needs. Managed PCs with Application Control policies
must still trust the SignPath Foundation signer in their policy.

SignPath Foundation reviews each project by hand. It can reject a project,
especially a new one with little public reputation. Read the conditions:
<https://signpath.org/terms.html>. Until SignPath approves the project and you
run the workflow, the local `dist` installer is unsigned.

## Cost and storage

No paid services are needed. A public GitHub repository, GitHub-hosted Actions
runners, release assets, and Actions artifacts are free. SignPath Foundation is
free for approved open-source projects. The workflow keeps the temporary
unsigned artifacts for one day and the signed installer artifact for 14 days.
Files attached to a GitHub release stay there until you remove them.

## What is in the repository

| File | Purpose |
| --- | --- |
| `.github/workflows/release-signpath.yml` | Runs tests, builds, sends two SignPath requests, verifies signatures and a silent install, uploads the signed installer, and updates the GitHub release for a `v*` tag. |
| `signpath/app-and-uninstaller.xml` | Request 1: signs `MEAFreeVR.exe` and the Inno Setup uninstaller engine (`uninstaller.exe`). |
| `signpath/setup.xml` | Request 2: signs `MEAFreeVR-Setup-1.0.0.exe`. |
| `tools/check-version.ps1` | Fails early when the version in `AssemblyInfo.cs`, `MEAFreeVR.iss`, the SignPath XML files, the workflow setup paths, or the git tag does not match. |
| `tools/signpath-prepare.ps1` | Builds the unsigned app and creates the unsigned uninstaller engine (Inno Setup pass 1). |
| `tools/signpath-finish.ps1` | Puts the signed app and engine back and builds the setup (Inno Setup pass 2). |
| `tools/verify-signed-release.ps1` | Checks signatures and timestamps, runs a silent install, checks the installed app and uninstaller, and uninstalls. |
| `docs/RELEASE-NOTES.md` | Release text with the required Code signing policy section. Used by the workflow and by the first release. |
| `docs/SIGNPATH-APPLICATION.md` | Fill-in template for the SignPath Foundation application form. |

Inno Setup creates the uninstaller during setup compilation. Pass 1 writes the
uninstaller engine and stops. SignPath signs it. Pass 2 embeds the signed engine
into the setup. SignPath then signs the setup. Each run needs two manual
approvals in SignPath.

The XML files enforce the product name and version. Inno Setup pads `ProductName`
to 60 characters and `ProductVersion` to 50 characters in the setup and
uninstaller. The XML uses `&#32;` (a space) for this padding. Do not remove those
entities. If SignPath reports a metadata mismatch, check the lengths with the
command under "Release a new version".

## Before you apply

Do these steps in order.

1. **Fill in your GitHub name and repository.** Replace `YOUR-GITHUB-USERNAME`
   with your GitHub user name in `README.md` and `docs/RELEASE-NOTES.md`, and
   replace `YOUR-REPO` with your repository name in `docs/RELEASE-NOTES.md`.
   SignPath Foundation requires the Code signing policy section on the home
   page and the release page, with the team roles and member names.
2. **Enable 2FA on GitHub.** SignPath Foundation requires multi-factor
   authentication for the repository and for SignPath.
3. **Protect `main` and release tags (recommended).** Add a repository ruleset
   for `main` and a tag ruleset for `v*`. Block force pushes and tag changes.
   This protects what SignPath later verifies as the build origin.
4. **Publish the public repository.** Create an empty public repository on
   GitHub, then run:

   ```powershell
   git init -b main
   git config user.name "Your Name"
   git config user.email "you@example.com"
   git add .
   git commit -m "MEA Free VR 1.0.0"
   git remote add origin https://github.com/YOUR-GITHUB-USERNAME/YOUR-REPO.git
   git push -u origin main
   ```

   `.gitignore` excludes `.buildtools/`, `build/`, `dist/`, test installs, and
   private key files. Never commit a private key or password.
5. **Create the first release before you apply.** SignPath Foundation requires
   the project to be already released. Build the installer locally with
   `powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1`. It is
   unsigned. On GitHub, create a release with a new tag `v1.0.0`. Attach
   `dist\MEAFreeVR-Setup-1.0.0.exe`. Put this at the top of the description:

   > Initial unsigned build. This asset will be replaced by the signed build
   > after SignPath Foundation approval.

   Then paste the text from `docs/RELEASE-NOTES.md` (after replacing your user
   name and repository name). **Publish** the release; do not leave it as a
   draft. The workflow on the new tag is skipped while
   `SIGNPATH_PROJECT_SLUG` is empty, so no run fails.
6. **Apply.** Fill in the form at <https://signpath.org/apply>. Use the
   fill-in template in [SIGNPATH-APPLICATION.md](SIGNPATH-APPLICATION.md). Give
   the public repository URL, project name (`MEA Free VR`), the MIT license,
   your role as maintainer, and the existing release URL. Accept the Code of
   Conduct and the data storage terms. Wait for the approval email. SignPath
   reviews by hand and can say no.

## Set up SignPath after approval

Sign in at <https://app.signpath.io> and enable MFA. Follow the onboarding
instructions from SignPath, and keep any stricter settings they set.

1. **Project:** open or create the project. Set **Repository URL** to
   `https://github.com/YOUR-GITHUB-USERNAME/YOUR-REPO`. Note the project slug
   (for example `mea-free-vr`).
2. **GitHub connection:** add the predefined **GitHub.com** trusted build
   system to the organization, then link it to the project. Install the SignPath
   GitHub App on the repository <https://github.com/apps/signpath>. SignPath
   uses it for audit log and pipeline policy checks. See
   <https://docs.signpath.io/trusted-build-systems/github>.
3. **Artifact configurations:** create two with these exact slugs and paste the
   XML files from `signpath/`:
   - `app-and-uninstaller`
   - `setup`

   If you edit a file in `signpath/`, paste it into SignPath again.
4. **CI user:** under **Users**, add a CI user (for example
   `meafreevr-github`) and generate an API token. Copy the token now; SignPath
   shows it once.
5. **Signing policy:** use the policy with the SignPath Foundation certificate
   (usually slug `release-signing`).
   - **Submitters:** only the CI user.
   - **Approval process:** on, with **you as the approver** and one required
     approval. Every signing request needs manual approval.
   - **Trusted build system verification:** on.
   - **Verify origin:** on.
   - **Allowed branch names:** add `main` and the release tag pattern. For
     example, `refs/tags/v*` or `v*`. If SignPath rejects the first tag request
     with a branch error, open the request and copy the branch or ref name it
     shows into the allowed list.
6. **GitHub settings:** in the repository, go to **Settings -> Secrets and
   variables -> Actions**.
   - Variables: `SIGNPATH_ORGANIZATION_ID`, `SIGNPATH_PROJECT_SLUG`,
     `SIGNPATH_SIGNING_POLICY_SLUG`.
   - Secret: `SIGNPATH_API_TOKEN`.
   - Set `SIGNPATH_PROJECT_SLUG` last. The workflow is skipped until this
     variable exists.

Keep the API token secret. If it leaks, revoke it in SignPath, create a new
token, and update the GitHub secret.

## Run the signed release

For the existing tag, use **Actions -> Signed release (SignPath) -> Run
workflow**, select the tag `v1.0.0`, and run it. A manual run from `main` only
uploads artifacts and does not touch the release. A manual run from a tag, or a
new tag push, creates or updates the GitHub release.

The workflow does these steps:

1. Checks the release version and tag, then runs the unit tests.
2. Builds the unsigned app and uninstaller and sends signing request 1.
3. After approval, builds the setup and sends signing request 2.
4. After approval, verifies the setup, app, and uninstaller signatures and
   timestamps, runs a silent install and uninstall on the runner, uploads the
   signed installer artifact, and replaces the release asset and description
   with the signed setup and `docs/RELEASE-NOTES.md`.

Approve both requests in SignPath while the workflow waits. Each request waits
up to one hour; the job uses GitHub's default limit of six hours. SignPath
sends an email to approvers for each request; you can also check the SignPath
web UI. If a request times out, start a new workflow run for the tag (use
**Run workflow**, not **Re-run jobs**).

After the run, check the signed setup on your PC:

```powershell
$setup = '.\MEAFreeVR-Setup-1.0.0.exe'
Get-AuthenticodeSignature $setup | Format-List Status, StatusMessage, SignerCertificate, TimeStamperCertificate
(Get-Item $setup).VersionInfo | Format-List ProductName, ProductVersion

# After running the setup:
Get-AuthenticodeSignature "$env:LOCALAPPDATA\Programs\MEA Free VR\MEAFreeVR.exe" | Format-List Status, SignerCertificate, TimeStamperCertificate
Get-AuthenticodeSignature "$env:LOCALAPPDATA\Programs\MEA Free VR\unins000.exe" | Format-List Status, SignerCertificate, TimeStamperCertificate
```

`Status` must be `Valid` and `TimeStamperCertificate` must not be empty. The
setup, installed app, and installed uninstaller must show the same SignPath
signer. The signer name is SignPath Foundation, not `MEA Free VR contributors`.
Test the setup on a clean Windows 11 PC with Smart App Control turned on. On a
managed PC with App Control or AppLocker, the administrator must trust the
SignPath Foundation signer in the policy.

`dist\MEAFreeVR-Setup-1.0.0.exe` on your development PC stays unsigned after a
local `build.ps1` run. Only the workflow artifact and the GitHub release asset
are signed.

## Release a new version

Update the version in all of these places:

1. `src/AssemblyInfo.cs`: `AssemblyVersion`, `AssemblyFileVersion`, and
   `AssemblyInformationalVersion`.
2. `installer/MEAFreeVR.iss`: `#define MyAppVersion`, `VersionInfoVersion`, and
   `VersionInfoProductVersion`.
3. `signpath/app-and-uninstaller.xml`: app `product-version` and the padded
   uninstaller `product-version` (50 characters).
4. `signpath/setup.xml`: the setup file name and the padded `product-version`
   (50 characters). If the product name changes, pad `product-name` to 60
   characters in both XML files.
5. `.github/workflows/release-signpath.yml`: the setup file name in the upload,
   copy, artifact, and release steps, and the artifact names.
6. `README.md` and other docs where the version is shown.

Check the XML lengths with PowerShell:

```powershell
[xml]$x = Get-Content .\signpath\setup.xml -Raw
$x.SelectNodes("//*[local-name()='pe-file']") | ForEach-Object {
  "{0}: name={1}, version={2}" -f $_.path, $_.'product-name'.Length, $_.'product-version'.Length
}
```

The setup and uninstaller values must show `name=60, version=50`. The app value
in `app-and-uninstaller.xml` must show the unpadded lengths (for `1.0.0`:
`name=11, version=5`). SignPath compares the whole string, including the padded
spaces.

Run the same version check locally before you tag:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\check-version.ps1
```

Then commit, push, and push the new tag, for example `v1.0.1`.

## If SignPath does not approve the project

SignPath Foundation is free but discretionary. If it rejects the application,
use another public CA:

- **Certum Open Source in the Cloud** (paid, about EUR 49 per year, requires a
  public open-source project), or
- **Certum Standard Code Signing in the Cloud** or **SSL.com IV + eSigner**
  (paid, individual eligible).

These routes sign locally with `build.ps1` and `tools/sign-code.ps1`; see the
"Code signing" section in `README.md`. `build.ps1` signs the app, setup, and
uninstaller with a certificate or cloud key.

## Security

- Enable MFA on GitHub and SignPath.
- Limit who can push to `main` and who can create `v*` tags. Anyone who can run
  this workflow on a tag can ask SignPath to sign a build.
- Do not add pull-request signing. The workflow signs only on tag pushes and
  manual runs, and each request needs your approval.
- Never put the SignPath API token or a private key in a file or commit.
