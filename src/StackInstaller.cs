using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace MeaFreeVr
{
    public sealed class RemoveResult
    {
        public bool Removed;
        public int DeletedFiles;
        public int RestoredFiles;
        public string GameDirectory = "";
    }

    public static class StackInstaller
    {
        public const string ModVersion = "1.0.0";
        public const string Geo11Version = "0.6.56";
        public const string FixVersion = "1.21";
        public const string OsirisVersion = "1.57";

        public const string Geo11FileName = "geo-11-v0.6.56-katanga-vr.zip";
        public const string FixFileName = "MassEffectAndromeda_ver.1.21.rar";
        public const string OsirisFileName = "Osiris.Vr.Viewer.1.57.zip";

        public const string Geo11Url = "https://github.com/ThreeDeeJay/geo-11/releases/download/v0.6.56/geo-11_v0.6.56_-_VirtualReality_-_VRScreenCap-OpenXR.zip";
        public const string FixUrl = "https://3dsurroundgaming.com/3DVision/MassEffectAndromeda_ver.1.21.rar";
        public const string OsirisUrl = "https://github.com/BerZerker96/Osiris-Vr-Viewer/releases/download/v1.57/Osiris.Vr.Viewer.1.57.zip";

        public const string Geo11Sha256 = "1014c0463ad861818347aac2bbe811f9b250bdc49d039c65ec626422c67be725";
        public const string FixSha256 = "90038dbb4efcd2805ed30b18c51308bba0ed6dda32e5228cee1da5236768e3c3";
        public const string OsirisSha256 = "cdeb9eacb54a53ba834f5f35532abcabb54b1d15e98fdc682d5ca6b4f5d20be5";

        private static readonly string[] GeoRequiredFiles = new string[]
        {
            "d3d11.dll",
            "d3dcompiler_47.dll",
            "nvapi64.dll",
            "d3dxdm.ini"
        };

        static StackInstaller()
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            }
            catch
            {
            }
        }

        // ---------------------------------------------------------------
        // Public high-level actions
        // ---------------------------------------------------------------

        public static string EnsureStackInstalled(string gameDir, string viewerDir, string dataDir, Action<int, string> report)
        {
            if (report == null)
            {
                report = delegate(int pct, string message) { };
            }
            GameInstall game = Core.GameFromDirectory(gameDir);
            if (game == null)
            {
                throw new InvalidOperationException("MassEffectAndromeda.exe was not found in the selected game folder.");
            }
            if (string.IsNullOrEmpty(Core.CleanPath(viewerDir)))
            {
                viewerDir = Core.DefaultViewerDirectory;
            }
            viewerDir = Core.CleanPath(viewerDir);

            string cacheDir = Path.Combine(dataDir, "cache");
            string backupDir = Path.Combine(dataDir, "backup");
            string statePath = Path.Combine(dataDir, "mod-state.ini");
            string stageDir = Path.Combine(cacheDir, "stage");
            Directory.CreateDirectory(cacheDir);

            report(0, "Checking cached downloads...");
            string geoArchive = DownloadFile(Geo11Url, GetCachePath(cacheDir, Geo11FileName), Geo11Sha256, MakeDownloadReporter(0, 20, report, "Geo-11 Katanga VR (v" + Geo11Version + ")"));
            string fixArchive = DownloadFile(FixUrl, GetCachePath(cacheDir, FixFileName), FixSha256, MakeDownloadReporter(20, 27, report, "Andromeda 3D fix (v" + FixVersion + ")"));

            ModStateRecord old = Core.LoadModState(statePath);
            if (old != null && !Core.PathsEqual(old.GamePath, game.GameDirectory))
            {
                report(27, "Moving the mod from the previous game folder...");
                RemoveModInstall(statePath, backupDir);
            }

            InstallModFromArchives(game.GameDirectory, geoArchive, fixArchive, stageDir, backupDir, statePath, MakeReporter(27, 64, report));

            if (Core.FindOsirisInFolder(viewerDir) != null)
            {
                report(94, "Osiris viewer is already installed.");
                report(100, "Free VR mod and viewer are ready.");
                return viewerDir;
            }

            string osirisArchive = DownloadFile(OsirisUrl, GetCachePath(cacheDir, OsirisFileName), OsirisSha256, MakeDownloadReporter(64, 86, report, "Osiris VR Viewer (v" + OsirisVersion + ")"));
            InstallViewerFromArchive(osirisArchive, Path.Combine(stageDir, "osiris"), viewerDir, MakeReporter(86, 99, report));
            report(100, "Free VR mod and viewer are ready.");
            return viewerDir;
        }

        public static void InstallViewerOnly(string viewerDir, string dataDir, Action<int, string> report)
        {
            if (report == null)
            {
                report = delegate(int pct, string message) { };
            }
            if (string.IsNullOrEmpty(Core.CleanPath(viewerDir)))
            {
                viewerDir = Core.DefaultViewerDirectory;
            }
            viewerDir = Core.CleanPath(viewerDir);
            string cacheDir = Path.Combine(dataDir, "cache");
            string stageDir = Path.Combine(cacheDir, "stage");
            Directory.CreateDirectory(cacheDir);
            report(0, "Checking cached downloads...");
            string archive = DownloadFile(OsirisUrl, GetCachePath(cacheDir, OsirisFileName), OsirisSha256, MakeDownloadReporter(0, 60, report, "Osiris VR Viewer (v" + OsirisVersion + ")"));
            InstallViewerFromArchive(archive, Path.Combine(stageDir, "osiris"), viewerDir, MakeReporter(60, 99, report));
            report(100, "Osiris viewer is ready.");
        }

        public static RemoveResult RemoveModInstall(string statePath, string backupDir)
        {
            RemoveResult result = new RemoveResult();
            ModStateRecord state = Core.LoadModState(statePath);
            if (state == null || state.Removed || (state.InstalledFiles.Count == 0 && state.BackupFiles.Count == 0))
            {
                result.Removed = false;
                return result;
            }

            result.Removed = true;
            result.GameDirectory = Core.CleanPath(state.GamePath);
            bool gameExists = result.GameDirectory.Length > 0 && Directory.Exists(result.GameDirectory);

            foreach (string rel in state.InstalledFiles)
            {
                if (result.GameDirectory.Length == 0)
                {
                    continue;
                }
                string target = Core.CombineUnderRoot(result.GameDirectory, rel);
                if (File.Exists(target))
                {
                    File.Delete(target);
                    result.DeletedFiles++;
                }
            }

            foreach (string rel in state.BackupFiles)
            {
                string backup = Core.CombineUnderRoot(backupDir, rel);
                if (!File.Exists(backup))
                {
                    continue;
                }
                if (gameExists)
                {
                    string target = Core.CombineUnderRoot(result.GameDirectory, rel);
                    string parent = Path.GetDirectoryName(target);
                    if (!string.IsNullOrEmpty(parent))
                    {
                        Directory.CreateDirectory(parent);
                    }
                    File.Copy(backup, target, true);
                    result.RestoredFiles++;
                }
                File.Delete(backup);
            }

            // Keep a small tombstone so the UI can still show "Not installed" when the
            // game folder contained unrelated files with the same names (for example
            // a d3d11.dll from another wrapper) that were restored above.
            ModStateRecord tombstone = new ModStateRecord();
            tombstone.Version = ModVersion;
            tombstone.GamePath = result.GameDirectory;
            tombstone.Removed = true;
            Core.SaveModState(statePath, tombstone);
            DeleteIfExists(statePath + ".tmp");
            if (Directory.Exists(backupDir))
            {
                try
                {
                    Directory.Delete(backupDir, true);
                }
                catch
                {
                }
            }

            if (gameExists)
            {
                RemoveEmptyDirectories(Path.Combine(result.GameDirectory, "ShaderFixes"));
            }
            return result;
        }

        // ---------------------------------------------------------------
        // Mod installation from local archives
        // ---------------------------------------------------------------

        public static void InstallModFromArchives(string gameDir, string geoArchive, string fixArchive, string stageDir, string backupDir, string statePath, Action<int, string> report)
        {
            if (report == null)
            {
                report = delegate(int pct, string message) { };
            }
            GameInstall game = Core.GameFromDirectory(gameDir);
            if (game == null)
            {
                throw new InvalidOperationException("MassEffectAndromeda.exe was not found in the selected game folder.");
            }
            string gameRoot = game.GameDirectory;

            report(2, "Reading the downloaded archives...");
            if (Directory.Exists(stageDir))
            {
                Directory.Delete(stageDir, true);
            }
            Directory.CreateDirectory(stageDir);
            string geoExtract = Path.Combine(stageDir, "geo11");
            string fixExtract = Path.Combine(stageDir, "fix");
            string patchedDir = Path.Combine(stageDir, "patched");
            Directory.CreateDirectory(patchedDir);

            ExtractArchive(geoArchive, geoExtract);
            ExtractArchive(fixArchive, fixExtract);

            string geoRoot = FindGeoRoot(geoExtract);
            string fixRoot = FindFixRoot(fixExtract);

            Dictionary<string, string> files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string required in GeoRequiredFiles)
            {
                string source = Path.Combine(geoRoot, required);
                if (!File.Exists(source))
                {
                    throw new InvalidDataException("The Geo-11 archive did not contain the expected x64 file: " + required);
                }
                files[required] = source;
            }

            string d3dxdmSource = files["d3dxdm.ini"];
            string d3dxdmPatched = Core.PatchD3dxdmIni(File.ReadAllText(d3dxdmSource));
            string d3dxdmTarget = Path.Combine(patchedDir, "d3dxdm.ini");
            File.WriteAllText(d3dxdmTarget, d3dxdmPatched, new UTF8Encoding(false));
            files["d3dxdm.ini"] = d3dxdmTarget;

            string d3dxSource = Path.Combine(fixRoot, "d3dx.ini");
            string d3dxPatched = Core.PatchD3dxIni(File.ReadAllText(d3dxSource));
            string d3dxTarget = Path.Combine(patchedDir, "d3dx.ini");
            File.WriteAllText(d3dxTarget, d3dxPatched, new UTF8Encoding(false));
            files["d3dx.ini"] = d3dxTarget;

            string shaderSourceRoot = Path.Combine(fixRoot, "ShaderFixes");
            if (!Directory.Exists(shaderSourceRoot))
            {
                throw new InvalidDataException("The Andromeda 3D fix did not contain a ShaderFixes folder.");
            }
            int shaderCount = 0;
            foreach (string source in Directory.GetFiles(shaderSourceRoot, "*", SearchOption.AllDirectories))
            {
                string rel = source.Substring(shaderSourceRoot.Length).TrimStart('\\', '/');
                files["ShaderFixes\\" + rel] = source;
                shaderCount++;
            }
            if (shaderCount == 0)
            {
                throw new InvalidDataException("The Andromeda 3D fix did not contain any shader files.");
            }

            report(25, "Checking the existing install...");
            ModStateRecord old = Core.LoadModState(statePath);
            if (old != null && !Core.PathsEqual(old.GamePath, gameRoot))
            {
                RemoveModInstall(statePath, backupDir);
                old = null;
            }
            bool sameGame = old != null && Core.PathsEqual(old.GamePath, gameRoot);
            HashSet<string> oldInstalled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> backups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (sameGame)
            {
                foreach (string rel in old.InstalledFiles)
                {
                    oldInstalled.Add(rel);
                }
                foreach (string rel in old.BackupFiles)
                {
                    backups.Add(rel);
                }
            }

            if (sameGame)
            {
                foreach (string rel in oldInstalled)
                {
                    if (files.ContainsKey(rel))
                    {
                        continue;
                    }
                    string target = Core.CombineUnderRoot(gameRoot, rel);
                    if (File.Exists(target))
                    {
                        File.Delete(target);
                    }
                    if (backups.Contains(rel))
                    {
                        string backup = Core.CombineUnderRoot(backupDir, rel);
                        if (File.Exists(backup))
                        {
                            string parent = Path.GetDirectoryName(target);
                            if (!string.IsNullOrEmpty(parent))
                            {
                                Directory.CreateDirectory(parent);
                            }
                            File.Copy(backup, target, true);
                            File.Delete(backup);
                        }
                        backups.Remove(rel);
                    }
                }
            }

            Directory.CreateDirectory(backupDir);
            List<string> ordered = new List<string>(files.Keys);
            ordered.Sort(StringComparer.OrdinalIgnoreCase);
            int index = 0;
            foreach (string rel in ordered)
            {
                string source = files[rel];
                string target = Core.CombineUnderRoot(gameRoot, rel);
                string parent = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(parent))
                {
                    Directory.CreateDirectory(parent);
                }
                string backup = Core.CombineUnderRoot(backupDir, rel);
                bool wasInstalled = oldInstalled.Contains(rel);
                if (File.Exists(target))
                {
                    if (!wasInstalled && !File.Exists(backup))
                    {
                        string backupParent = Path.GetDirectoryName(backup);
                        if (!string.IsNullOrEmpty(backupParent))
                        {
                            Directory.CreateDirectory(backupParent);
                        }
                        File.Copy(target, backup, true);
                        backups.Add(rel);
                    }
                    else if (File.Exists(backup))
                    {
                        backups.Add(rel);
                    }
                }
                else if (File.Exists(backup))
                {
                    backups.Add(rel);
                }
                File.Copy(source, target, true);
                index++;
                if (index % 8 == 0 || index == ordered.Count)
                {
                    report(25 + (int)Math.Round(70.0 * index / ordered.Count), "Installing Geo-11 stereo files (" + index + " of " + ordered.Count + ")...");
                }
            }

            ModStateRecord state = new ModStateRecord();
            state.Version = ModVersion;
            state.GamePath = gameRoot;
            state.InstalledAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            state.InstalledFiles.AddRange(ordered);
            List<string> backupList = new List<string>(backups);
            backupList.Sort(StringComparer.OrdinalIgnoreCase);
            state.BackupFiles.AddRange(backupList);
            Core.SaveModState(statePath, state);
            report(100, "Geo-11 Katanga VR is installed.");
        }

        // ---------------------------------------------------------------
        // Viewer installation from archive
        // ---------------------------------------------------------------

        public static void InstallViewerFromArchive(string viewerZip, string stageDir, string viewerDir, Action<int, string> report)
        {
            if (report == null)
            {
                report = delegate(int pct, string message) { };
            }
            viewerDir = Core.CleanPath(viewerDir);
            if (viewerDir.Length == 0)
            {
                throw new InvalidOperationException("The Osiris viewer folder is empty.");
            }
            report(5, "Extracting Osiris VR Viewer...");
            if (Directory.Exists(stageDir))
            {
                Directory.Delete(stageDir, true);
            }
            Directory.CreateDirectory(stageDir);
            ExtractArchive(viewerZip, stageDir);

            string sourceRoot = FindOsirisRoot(stageDir);
            if (sourceRoot == null)
            {
                throw new InvalidDataException("The Osiris archive did not contain osiris-gui.exe and osiris-vr-viewer.exe.");
            }

            Directory.CreateDirectory(viewerDir);
            string presetPath = Path.Combine(viewerDir, @"presets\default.json");
            bool presetExistedBefore = File.Exists(presetPath);
            string[] sourceFiles = Directory.GetFiles(sourceRoot, "*", SearchOption.AllDirectories);
            int copied = 0;
            for (int i = 0; i < sourceFiles.Length; i++)
            {
                string source = sourceFiles[i];
                string rel = source.Substring(sourceRoot.Length).TrimStart('\\', '/');
                string target = Core.CombineUnderRoot(viewerDir, rel);
                bool isDefaultPreset = string.Equals(rel.Replace('/', '\\'), @"presets\default.json", StringComparison.OrdinalIgnoreCase);
                if (isDefaultPreset && File.Exists(target))
                {
                    continue;
                }
                string parent = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(parent))
                {
                    Directory.CreateDirectory(parent);
                }
                File.Copy(source, target, true);
                copied++;
                if (i % 5 == 0 || i == sourceFiles.Length - 1)
                {
                    report(10 + (int)Math.Round(80.0 * (i + 1) / sourceFiles.Length), "Installing Osiris VR Viewer...");
                }
            }

            if (!File.Exists(presetPath))
            {
                throw new InvalidDataException("The Osiris archive did not contain presets\\default.json.");
            }
            if (!presetExistedBefore)
            {
                string preset = File.ReadAllText(presetPath);
                string patched = Core.PatchOsirisPreset(preset);
                if (!string.Equals(preset, patched, StringComparison.Ordinal))
                {
                    File.WriteAllText(presetPath, patched, new UTF8Encoding(false));
                }
            }

            if (Core.FindOsirisInFolder(viewerDir) == null)
            {
                throw new InvalidOperationException("Osiris viewer installation did not complete correctly.");
            }
            report(100, "Osiris VR Viewer is installed (" + copied + " files).");
        }

        // ---------------------------------------------------------------
        // Downloads and hashing
        // ---------------------------------------------------------------

        public static string GetCachePath(string cacheDir, string fileName)
        {
            return Path.Combine(cacheDir, fileName);
        }

        public static bool VerifyFile(string path, string expectedSha256)
        {
            try
            {
                if (!File.Exists(path) || string.IsNullOrEmpty(expectedSha256))
                {
                    return false;
                }
                string actual = ComputeSha256(path);
                return string.Equals(actual, expectedSha256, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        public static string ComputeSha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(stream);
                StringBuilder text = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                {
                    text.Append(b.ToString("x2"));
                }
                return text.ToString();
            }
        }

        public static string DownloadFile(string url, string destination, string expectedSha256, Action<long, long> progress)
        {
            if (progress == null)
            {
                progress = delegate(long read, long total) { };
            }
            if (File.Exists(destination) && VerifyFile(destination, expectedSha256))
            {
                long length = new FileInfo(destination).Length;
                progress(length, length);
                return destination;
            }
            string parent = Path.GetDirectoryName(destination);
            if (!string.IsNullOrEmpty(parent))
            {
                Directory.CreateDirectory(parent);
            }

            string temp = destination + ".part";
            Exception lastError = null;
            for (int attempt = 1; attempt <= 2; attempt++)
            {
                try
                {
                    DeleteIfExists(temp);
                    DownloadOnce(url, temp, progress);
                    string actual = ComputeSha256(temp);
                    if (!string.Equals(actual, expectedSha256, StringComparison.OrdinalIgnoreCase))
                    {
                        DeleteIfExists(temp);
                        throw new InvalidDataException(
                            "The downloaded file did not match the expected checksum. The source may have changed. Expected "
                            + expectedSha256 + ", got " + actual + ". Download it manually from the source page and replace "
                            + destination + ", then try again.");
                    }
                    DeleteIfExists(destination);
                    File.Move(temp, destination);
                    return destination;
                }
                catch (InvalidDataException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    lastError = ex;
                    DeleteIfExists(temp);
                    if (attempt < 2)
                    {
                        Thread.Sleep(900);
                    }
                }
            }
            throw new InvalidOperationException("The download failed: " + (lastError != null ? lastError.Message : "unknown error"), lastError);
        }

        private static void DownloadOnce(string url, string destination, Action<long, long> progress)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "MEAFreeVR/1.0 (+https://github.com/)";
            request.Timeout = 30000;
            request.ReadWriteTimeout = 60000;
            request.AllowAutoRedirect = true;
            using (WebResponse response = request.GetResponse())
            using (Stream input = response.GetResponseStream())
            using (FileStream output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                long total = response.ContentLength;
                long read = 0;
                byte[] buffer = new byte[65536];
                int count;
                progress(0, total);
                while ((count = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    output.Write(buffer, 0, count);
                    read += count;
                    progress(read, total);
                }
                output.Flush();
                if (total <= 0)
                {
                    progress(read, read);
                }
            }
        }

        // ---------------------------------------------------------------
        // Archive extraction
        // ---------------------------------------------------------------

        public static void ExtractArchive(string archivePath, string destination)
        {
            string extension = Path.GetExtension(archivePath ?? "").ToLowerInvariant();
            if (extension == ".zip")
            {
                ExtractZipSafely(archivePath, destination);
            }
            else if (extension == ".rar")
            {
                ExtractRarWithTar(archivePath, destination);
            }
            else
            {
                throw new InvalidDataException("Unsupported archive type: " + extension);
            }
        }

        public static void ExtractZipSafely(string zipPath, string destination)
        {
            Directory.CreateDirectory(destination);
            using (ZipArchive archive = ZipFile.OpenRead(zipPath))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string name = entry.FullName.Replace('/', '\\');
                    if (name.Length == 0)
                    {
                        continue;
                    }
                    if (name.EndsWith("\\", StringComparison.Ordinal) || entry.Name.Length == 0)
                    {
                        string dirRel = name.TrimEnd('\\');
                        if (dirRel.Length > 0)
                        {
                            Core.CombineUnderRoot(destination, dirRel);
                            Directory.CreateDirectory(Core.CombineUnderRoot(destination, dirRel));
                        }
                        continue;
                    }
                    string target = Core.CombineUnderRoot(destination, name);
                    string parent = Path.GetDirectoryName(target);
                    if (!string.IsNullOrEmpty(parent))
                    {
                        Directory.CreateDirectory(parent);
                    }
                    entry.ExtractToFile(target, true);
                }
            }
        }

        public static void ExtractRarWithTar(string rarPath, string destination)
        {
            Directory.CreateDirectory(destination);
            string tarExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "tar.exe");
            if (!File.Exists(tarExe))
            {
                throw new InvalidOperationException("Windows tar.exe was not found. It is required to extract the Andromeda 3D fix .rar file.");
            }
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = tarExe;
            info.Arguments = "-xf \"" + rarPath.TrimEnd('\\') + "\" -C \"" + destination.TrimEnd('\\') + "\"";
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.RedirectStandardError = true;
            info.RedirectStandardOutput = false;
            using (Process process = Process.Start(info))
            {
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    throw new InvalidDataException("Windows tar.exe could not extract the Andromeda 3D fix archive: " + error.Trim());
                }
            }
        }

        // ---------------------------------------------------------------
        // Archive lookup helpers
        // ---------------------------------------------------------------

        private static string FindGeoRoot(string extractDir)
        {
            List<string> dirs = new List<string>(Directory.GetDirectories(extractDir, "*", SearchOption.AllDirectories));
            dirs.Sort(delegate(string a, string b) { return a.Length.CompareTo(b.Length); });
            foreach (string dir in dirs)
            {
                string name = Path.GetFileName(dir);
                if (string.Equals(name, "x64", StringComparison.OrdinalIgnoreCase) && HasGeoFiles(dir))
                {
                    return dir;
                }
            }
            foreach (string dir in dirs)
            {
                if (HasGeoFiles(dir))
                {
                    return dir;
                }
            }
            throw new InvalidDataException("The Geo-11 archive did not contain an x64 folder with d3d11.dll, nvapi64.dll, d3dxdm.ini, and d3dcompiler_47.dll.");
        }

        private static bool HasGeoFiles(string dir)
        {
            foreach (string file in GeoRequiredFiles)
            {
                if (!File.Exists(Path.Combine(dir, file)))
                {
                    return false;
                }
            }
            return true;
        }

        private static string FindFixRoot(string extractDir)
        {
            string[] candidates = Directory.GetFiles(extractDir, "d3dx.ini", SearchOption.AllDirectories);
            List<string> sorted = new List<string>(candidates);
            sorted.Sort(delegate(string a, string b) { return a.Length.CompareTo(b.Length); });
            foreach (string candidate in sorted)
            {
                string dir = Path.GetDirectoryName(candidate);
                if (Directory.Exists(Path.Combine(dir, "ShaderFixes")))
                {
                    return dir;
                }
            }
            throw new InvalidDataException("The Andromeda 3D fix did not contain d3dx.ini and a ShaderFixes folder.");
        }

        private static string FindOsirisRoot(string extractDir)
        {
            if (File.Exists(Path.Combine(extractDir, Core.OsirisGuiExe)) && File.Exists(Path.Combine(extractDir, Core.OsirisViewerExe)))
            {
                return extractDir;
            }
            foreach (string dir in Directory.GetDirectories(extractDir, "*", SearchOption.AllDirectories))
            {
                if (File.Exists(Path.Combine(dir, Core.OsirisGuiExe)) && File.Exists(Path.Combine(dir, Core.OsirisViewerExe)))
                {
                    return dir;
                }
            }
            return null;
        }

        // ---------------------------------------------------------------
        // Misc helpers
        // ---------------------------------------------------------------

        private static Action<long, long> MakeDownloadReporter(int start, int end, Action<int, string> report, string label)
        {
            return delegate(long read, long total)
            {
                int relative = total > 0 ? (int)Math.Min(100, read * 100 / total) : 0;
                int mapped = start + (int)Math.Round((end - start) * relative / 100.0);
                string message = total > 0
                    ? "Downloading " + label + "... " + (read / 1048576.0).ToString("0.0") + " / " + (total / 1048576.0).ToString("0.0") + " MB"
                    : "Downloading " + label + "...";
                report(mapped, message);
            };
        }

        private static Action<int, string> MakeReporter(int start, int end, Action<int, string> report)
        {
            return delegate(int pct, string message)
            {
                int clamped = Math.Max(0, Math.Min(100, pct));
                int mapped = start + (int)Math.Round((end - start) * clamped / 100.0);
                report(mapped, message);
            };
        }

        private static void DeleteIfExists(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }

        private static void RemoveEmptyDirectories(string root)
        {
            try
            {
                if (!Directory.Exists(root))
                {
                    return;
                }
                string[] dirs = Directory.GetDirectories(root, "*", SearchOption.AllDirectories);
                Array.Sort(dirs, delegate(string a, string b) { return b.Length.CompareTo(a.Length); });
                foreach (string dir in dirs)
                {
                    if (Directory.GetFileSystemEntries(dir).Length == 0)
                    {
                        Directory.Delete(dir);
                    }
                }
                if (Directory.GetFileSystemEntries(root).Length == 0)
                {
                    Directory.Delete(root);
                }
            }
            catch
            {
            }
        }
    }
}
