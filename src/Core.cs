using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace MeaFreeVr
{
    public sealed class GameInstall
    {
        public string GameDirectory = "";
        public string ExecutablePath = "";
        public bool IsSteam;
        public string Source = "";
    }

    public sealed class HeadsetRuntimeInfo
    {
        public string Name = "OpenXR runtime";
        public bool Installed;
        public bool Running;
        public string Detail = "";
    }

    public sealed class AppSettings
    {
        public string GamePath = "";
        public string ViewerPath = "";
    }

    public enum ModState
    {
        NotInstalled,
        Partial,
        Detected,
        Managed
    }

    public sealed class ModInspection
    {
        public ModState State = ModState.NotInstalled;
        public string Detail = "";
    }

    public sealed class ModStateRecord
    {
        public string Version = "";
        public string GamePath = "";
        public string InstalledAt = "";
        public bool Removed;
        public List<string> InstalledFiles = new List<string>();
        public List<string> BackupFiles = new List<string>();
    }

    public static class Core
    {
        public const string AppName = "MEA Free VR";
        public const string AppVersion = "1.0.0";
        public const string GameExeName = "MassEffectAndromeda.exe";
        public const string SteamAppId = "1238000";
        public const string OsirisGuiExe = "osiris-gui.exe";
        public const string OsirisViewerExe = "osiris-vr-viewer.exe";
        public const string OsirisReleasesUrl = "https://github.com/BerZerker96/Osiris-Vr-Viewer/releases/latest";
        public const string Geo11ReleasesUrl = "https://github.com/ThreeDeeJay/geo-11/releases";
        public const string HelixModPageUrl = "https://helixmod.blogspot.com/2020/04/mass-effect-andromeda.html";
        public const string FirstPersonToggleUrl = "https://www.nexusmods.com/masseffectandromeda/mods/771";
        public const string FirstPersonExplorationUrl = "https://www.nexusmods.com/masseffectandromeda/mods/848";
        public const string FirstPersonConversationUrl = "https://www.nexusmods.com/masseffectandromeda/mods/845";
        public const string FrostyReleasesUrl = "https://github.com/CadeEvs/FrostyToolsuite/releases/latest";

        private static readonly string[] CoreModFiles = new string[]
        {
            "d3d11.dll",
            "d3dcompiler_47.dll",
            "nvapi64.dll",
            "d3dx.ini",
            "d3dxdm.ini"
        };

        public static string DataDirectory
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MEAFreeVR");
            }
        }

        public static string SettingsPath
        {
            get { return Path.Combine(DataDirectory, "settings.ini"); }
        }

        public static string LogPath
        {
            get { return Path.Combine(DataDirectory, "meafreevr.log"); }
        }

        public static string CacheDirectory
        {
            get { return Path.Combine(DataDirectory, "cache"); }
        }

        public static string BackupDirectory
        {
            get { return Path.Combine(DataDirectory, "backup"); }
        }

        public static string ModStatePath
        {
            get { return Path.Combine(DataDirectory, "mod-state.ini"); }
        }

        public static string DefaultViewerDirectory
        {
            get
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                if (string.IsNullOrEmpty(baseDir))
                {
                    baseDir = Environment.CurrentDirectory;
                }
                return Path.Combine(baseDir, "viewer");
            }
        }

        public static string CleanPath(string value)
        {
            if (value == null)
            {
                return "";
            }
            string path = value.Trim();
            if (path.Length >= 2 && path[0] == '"' && path[path.Length - 1] == '"')
            {
                path = path.Substring(1, path.Length - 2).Trim();
            }
            path = path.Trim('"');
            if (path.Length == 0)
            {
                return "";
            }
            try
            {
                return Path.GetFullPath(path);
            }
            catch
            {
                return path;
            }
        }

        public static string CombineUnderRoot(string root, string relativePath)
        {
            if (string.IsNullOrEmpty(root))
            {
                throw new ArgumentException("The root folder is empty.");
            }
            string rel = (relativePath ?? "").Replace('/', '\\').TrimStart('\\');
            if (rel.Length == 0)
            {
                throw new InvalidDataException("An archive contained an empty file name.");
            }
            if (Path.IsPathRooted(rel))
            {
                throw new InvalidDataException("An archive contained a rooted path: " + relativePath);
            }
            string rootFull = Path.GetFullPath(root).TrimEnd('\\');
            string full = Path.GetFullPath(Path.Combine(rootFull, rel));
            if (!full.StartsWith(rootFull + "\\", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("An archive contained a path outside its folder: " + relativePath);
            }
            return full;
        }

        // ---------------------------------------------------------------
        // Game detection
        // ---------------------------------------------------------------

        public static string FindGameInFolder(string folder)
        {
            string dir = CleanPath(folder);
            if (dir.Length == 0 || !Directory.Exists(dir))
            {
                return null;
            }
            string direct = Path.Combine(dir, GameExeName);
            if (File.Exists(direct))
            {
                return direct;
            }
            try
            {
                string[] subdirs = Directory.GetDirectories(dir);
                foreach (string subdir in subdirs)
                {
                    string candidate = Path.Combine(subdir, GameExeName);
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        public static GameInstall GameFromDirectory(string folder)
        {
            string exe = FindGameInFolder(folder);
            if (exe == null)
            {
                return null;
            }
            string dir = Path.GetDirectoryName(exe);
            bool steam = IsSteamInstall(dir);
            GameInstall game = new GameInstall();
            game.GameDirectory = dir;
            game.ExecutablePath = exe;
            game.IsSteam = steam;
            game.Source = steam ? "Steam" : "EA app / Origin";
            return game;
        }

        public static bool IsSteamInstall(string gameDir)
        {
            string normalized = CleanPath(gameDir).ToLowerInvariant().Replace('/', '\\');
            return normalized.IndexOf("\\steamapps\\common\\", StringComparison.Ordinal) >= 0;
        }

        public static List<string> ParseSteamLibraryFolders(string vdfContent)
        {
            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(vdfContent))
            {
                return result;
            }

            Regex newFormat = new Regex("\"path\"\\s+\"((?:\\\\.|[^\"\\\\])*)\"", RegexOptions.IgnoreCase);
            foreach (Match match in newFormat.Matches(vdfContent))
            {
                AddUniquePath(result, seen, UnescapeVdf(match.Groups[1].Value));
            }

            string[] lines = vdfContent.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
            Regex oldFormat = new Regex("^\\s*\"\\d+\"\\s+\"((?:\\\\.|[^\"\\\\])*)\"");
            foreach (string line in lines)
            {
                Match match = oldFormat.Match(line);
                if (!match.Success)
                {
                    continue;
                }
                string value = UnescapeVdf(match.Groups[1].Value);
                if (value.IndexOf(':') >= 0 || value.StartsWith("/"))
                {
                    AddUniquePath(result, seen, value);
                }
            }
            return result;
        }

        private static string UnescapeVdf(string value)
        {
            return (value ?? "").Replace("\\\\", "\\").Replace("\\/", "/");
        }

        private static void AddUniquePath(List<string> list, HashSet<string> seen, string value)
        {
            string path = CleanPath(value);
            if (path.Length == 0)
            {
                return;
            }
            if (seen.Add(path))
            {
                list.Add(path);
            }
        }

        private static void AddDirectoryIfExists(List<string> list, HashSet<string> seen, string dir)
        {
            string path = CleanPath(dir);
            if (path.Length > 0 && Directory.Exists(path) && seen.Add(path))
            {
                list.Add(path);
            }
        }

        private static List<string> FindSteamRoots()
        {
            List<string> roots = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            string steamPath = ReadRegistryString(RegistryHive.CurrentUser, RegistryView.Default, @"Software\Valve\Steam", "SteamPath");
            if (!string.IsNullOrEmpty(steamPath))
            {
                AddDirectoryIfExists(roots, seen, steamPath.Replace('/', '\\'));
            }
            string steamExe = ReadRegistryString(RegistryHive.CurrentUser, RegistryView.Default, @"Software\Valve\Steam", "SteamExe");
            if (!string.IsNullOrEmpty(steamExe))
            {
                try
                {
                    AddDirectoryIfExists(roots, seen, Path.GetDirectoryName(steamExe.Replace('/', '\\')));
                }
                catch
                {
                }
            }

            RegistryHive[] hives = new RegistryHive[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser };
            RegistryView[] views = Environment.Is64BitOperatingSystem
                ? new RegistryView[] { RegistryView.Registry64, RegistryView.Registry32 }
                : new RegistryView[] { RegistryView.Default };
            foreach (RegistryHive hive in hives)
            {
                foreach (RegistryView view in views)
                {
                    string installPath = ReadRegistryString(hive, view, @"SOFTWARE\Valve\Steam", "InstallPath");
                    if (!string.IsNullOrEmpty(installPath))
                    {
                        AddDirectoryIfExists(roots, seen, installPath.Replace('/', '\\'));
                    }
                    string wowPath = ReadRegistryString(hive, view, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath");
                    if (!string.IsNullOrEmpty(wowPath))
                    {
                        AddDirectoryIfExists(roots, seen, wowPath.Replace('/', '\\'));
                    }
                }
            }

            string[] extra = new string[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam")
            };
            foreach (string dir in extra)
            {
                AddDirectoryIfExists(roots, seen, dir);
            }

            List<string> baseRoots = new List<string>(roots);
            foreach (string root in baseRoots)
            {
                string vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
                try
                {
                    if (File.Exists(vdf))
                    {
                        foreach (string library in ParseSteamLibraryFolders(File.ReadAllText(vdf)))
                        {
                            AddDirectoryIfExists(roots, seen, library);
                        }
                    }
                }
                catch
                {
                }
            }
            return roots;
        }

        public static GameInstall DetectGame()
        {
            foreach (UninstallEntry entry in ReadUninstallEntries())
            {
                if (!IsGameDisplayName(entry.DisplayName))
                {
                    continue;
                }
                foreach (string candidate in CandidateFolders(entry))
                {
                    GameInstall game = GameFromDirectory(candidate);
                    if (game != null)
                    {
                        return game;
                    }
                }
            }

            foreach (string root in FindSteamRoots())
            {
                GameInstall game = GameFromDirectory(Path.Combine(root, @"steamapps\common\Mass Effect Andromeda"));
                if (game != null)
                {
                    game.IsSteam = true;
                    game.Source = "Steam";
                    return game;
                }
            }

            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string[] common = new string[]
            {
                Path.Combine(pf86, @"Origin Games\Mass Effect Andromeda"),
                Path.Combine(pf86, @"EA Games\Mass Effect Andromeda"),
                Path.Combine(pf, @"EA Games\Mass Effect Andromeda"),
                Path.Combine(pf, @"Origin Games\Mass Effect Andromeda"),
                Path.Combine(pf86, @"Steam\steamapps\common\Mass Effect Andromeda"),
                Path.Combine(pf, @"Steam\steamapps\common\Mass Effect Andromeda")
            };
            foreach (string candidate in common)
            {
                GameInstall game = GameFromDirectory(candidate);
                if (game != null)
                {
                    return game;
                }
            }

            string[] relative = new string[]
            {
                @"SteamLibrary\steamapps\common\Mass Effect Andromeda",
                @"Steam\steamapps\common\Mass Effect Andromeda",
                @"Games\Steam\steamapps\common\Mass Effect Andromeda",
                @"Origin Games\Mass Effect Andromeda",
                @"EA Games\Mass Effect Andromeda",
                @"Games\Mass Effect Andromeda"
            };
            try
            {
                foreach (DriveInfo drive in DriveInfo.GetDrives())
                {
                    try
                    {
                        if (drive.DriveType != DriveType.Fixed || !drive.IsReady)
                        {
                            continue;
                        }
                        foreach (string rel in relative)
                        {
                            GameInstall game = GameFromDirectory(Path.Combine(drive.RootDirectory.FullName, rel));
                            if (game != null)
                            {
                                return game;
                            }
                        }
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        private static bool IsGameDisplayName(string displayName)
        {
            if (string.IsNullOrEmpty(displayName))
            {
                return false;
            }
            string lower = displayName.ToLowerInvariant();
            return lower.IndexOf("mass effect", StringComparison.Ordinal) >= 0
                && lower.IndexOf("andromeda", StringComparison.Ordinal) >= 0
                && lower.IndexOf("free vr", StringComparison.Ordinal) < 0;
        }

        // ---------------------------------------------------------------
        // Osiris viewer detection
        // ---------------------------------------------------------------

        public static string FindOsirisInFolder(string folder)
        {
            string dir = CleanPath(folder);
            if (dir.Length == 0 || !Directory.Exists(dir))
            {
                return null;
            }
            if (IsOsirisDirectory(dir))
            {
                return dir;
            }
            try
            {
                string[] preferred = new string[] { "viewer", "Osiris", "Osiris VR Viewer", "Osiris-Vr-Viewer" };
                foreach (string name in preferred)
                {
                    string preferredDir = Path.Combine(dir, name);
                    if (IsOsirisDirectory(preferredDir))
                    {
                        return preferredDir;
                    }
                }
                foreach (string subdir in Directory.GetDirectories(dir))
                {
                    if (IsOsirisDirectory(subdir))
                    {
                        return subdir;
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        private static bool IsOsirisDirectory(string dir)
        {
            return Directory.Exists(dir)
                && File.Exists(Path.Combine(dir, OsirisGuiExe))
                && File.Exists(Path.Combine(dir, OsirisViewerExe));
        }

        public static string ResolveOsirisDirectory(string configuredPath)
        {
            string found = FindOsirisInFolder(configuredPath);
            if (found != null)
            {
                return found;
            }
            return FindOsirisInFolder(DefaultViewerDirectory);
        }

        // ---------------------------------------------------------------
        // Mod inspection
        // ---------------------------------------------------------------

        public static ModInspection InspectMod(string gameDir, string statePath, string backupDir)
        {
            ModInspection result = new ModInspection();
            string dir = CleanPath(gameDir);
            if (dir.Length == 0 || !Directory.Exists(dir))
            {
                result.State = ModState.NotInstalled;
                result.Detail = "Select the game folder first.";
                return result;
            }

            int present = 0;
            int installMarkers = 0;
            foreach (string file in CoreModFiles)
            {
                if (File.Exists(Path.Combine(dir, file)))
                {
                    present++;
                    if (!string.Equals(file, "d3dx.ini", StringComparison.OrdinalIgnoreCase))
                    {
                        installMarkers++;
                    }
                }
            }
            bool shaderFiles = false;
            try
            {
                string shaderDir = Path.Combine(dir, "ShaderFixes");
                shaderFiles = Directory.Exists(shaderDir) && Directory.GetFiles(shaderDir, "*", SearchOption.AllDirectories).Length > 0;
            }
            catch
            {
            }
            ModStateRecord existingState = LoadModState(statePath);
            bool stateHere = existingState != null && PathsEqual(existingState.GamePath, dir);
            bool stateActive = stateHere && !existingState.Removed && existingState.InstalledFiles.Count > 0;

            // A lone d3dx.ini can belong to another mod. Only treat the folder as a
            // Geo-11 install when a Geo-11 marker (DLL, d3dxdm.ini, shaders) is present.
            if (installMarkers == 0 && !shaderFiles && !stateActive)
            {
                result.State = ModState.NotInstalled;
                result.Detail = "Geo-11 is not installed in this game folder.";
                return result;
            }

            bool configOk = false;
            try
            {
                string d3dxdm = File.ReadAllText(Path.Combine(dir, "d3dxdm.ini"));
                string d3dx = File.ReadAllText(Path.Combine(dir, "d3dx.ini"));
                configOk = IniHasValue(d3dxdm, "direct_mode", "katanga_vr")
                    && IniHasValue(d3dx, "force_stereo", "2")
                    && IniHasValue(d3dx, "upscaling", "0");
            }
            catch
            {
            }

            if (present == CoreModFiles.Length && shaderFiles && configOk)
            {
                if (stateActive)
                {
                    result.State = ModState.Managed;
                    result.Detail = "Geo-11 Katanga VR is installed and ready.";
                }
                else
                {
                    result.State = ModState.Detected;
                    result.Detail = "Geo-11 Katanga VR files found (not installed by this app).";
                }
                return result;
            }

            if (stateHere && existingState.Removed)
            {
                result.State = ModState.NotInstalled;
                result.Detail = "Geo-11 is not installed in this game folder.";
                return result;
            }

            result.State = ModState.Partial;
            result.Detail = "Incomplete or modified Geo-11 install. Click Install / Repair Mod.";
            return result;
        }

        public static bool PathsEqual(string left, string right)
        {
            string a = CleanPath(left).TrimEnd('\\');
            string b = CleanPath(right).TrimEnd('\\');
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        // ---------------------------------------------------------------
        // Config patching
        // ---------------------------------------------------------------

        public static string SetIniValue(string content, string key, string value)
        {
            if (content == null)
            {
                content = "";
            }
            Regex pattern = new Regex(@"^([ \t]*)" + Regex.Escape(key) + @"[ \t]*=[^\r\n;]*", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            if (pattern.IsMatch(content))
            {
                return pattern.Replace(content, new MatchEvaluator(delegate(Match match)
                {
                    return match.Groups[1].Value + key + " = " + value;
                }));
            }
            string newline = content.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";
            if (content.Length > 0 && !content.EndsWith("\n", StringComparison.Ordinal))
            {
                content += newline;
            }
            return content + key + " = " + value + newline;
        }

        public static bool IniHasValue(string content, string key, string value)
        {
            if (content == null)
            {
                return false;
            }
            Regex pattern = new Regex(
                @"^[ \t]*" + Regex.Escape(key) + @"[ \t]*=[ \t]*" + Regex.Escape(value) + @"[ \t]*(?:;[^\r\n]*)?\r?$",
                RegexOptions.Multiline | RegexOptions.IgnoreCase);
            return pattern.IsMatch(content);
        }

        public static string PatchD3dxIni(string content)
        {
            string patched = SetIniValue(content, "force_stereo", "2");
            patched = SetIniValue(patched, "upscaling", "0");
            if (!IniHasValue(patched, "force_stereo", "2"))
            {
                throw new InvalidDataException("Could not enable Geo-11 stereo in d3dx.ini.");
            }
            return patched;
        }

        public static string PatchD3dxdmIni(string content)
        {
            string patched = SetIniValue(content, "direct_mode", "katanga_vr");
            if (!IniHasValue(patched, "direct_mode", "katanga_vr"))
            {
                throw new InvalidDataException("Could not set direct_mode = katanga_vr in d3dxdm.ini.");
            }
            return patched;
        }

        public static string PatchOsirisPreset(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                throw new InvalidDataException("The Osiris preset file is empty.");
            }
            Regex pattern = new Regex("\"stereo_mode\"\\s*:\\s*-?\\d+", RegexOptions.IgnoreCase);
            if (!pattern.IsMatch(json))
            {
                throw new InvalidDataException("The Osiris preset did not contain a stereo_mode setting.");
            }
            return pattern.Replace(json, "\"stereo_mode\": 2", 1);
        }

        // ---------------------------------------------------------------
        // Mod state file
        // ---------------------------------------------------------------

        public static ModStateRecord LoadModState(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    return null;
                }
                ModStateRecord state = new ModStateRecord();
                foreach (string raw in File.ReadAllLines(path))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }
                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                    {
                        continue;
                    }
                    string key = line.Substring(0, eq).Trim();
                    string value = line.Substring(eq + 1).Trim();
                    if (string.Equals(key, "Version", StringComparison.OrdinalIgnoreCase))
                    {
                        state.Version = value;
                    }
                    else if (string.Equals(key, "GamePath", StringComparison.OrdinalIgnoreCase))
                    {
                        state.GamePath = value;
                    }
                    else if (string.Equals(key, "InstalledAt", StringComparison.OrdinalIgnoreCase))
                    {
                        state.InstalledAt = value;
                    }
                    else if (string.Equals(key, "Removed", StringComparison.OrdinalIgnoreCase))
                    {
                        state.Removed = string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) || value == "1";
                    }
                    else if (string.Equals(key, "InstalledFile", StringComparison.OrdinalIgnoreCase))
                    {
                        state.InstalledFiles.Add(value);
                    }
                    else if (string.Equals(key, "BackupFile", StringComparison.OrdinalIgnoreCase))
                    {
                        state.BackupFiles.Add(value);
                    }
                }
                return state;
            }
            catch
            {
                return null;
            }
        }

        public static void SaveModState(string path, ModStateRecord state)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            StringBuilder text = new StringBuilder();
            text.AppendLine("Version=" + (state.Version ?? ""));
            text.AppendLine("GamePath=" + (state.GamePath ?? ""));
            text.AppendLine("InstalledAt=" + (state.InstalledAt ?? ""));
            text.AppendLine("Removed=" + (state.Removed ? "true" : "false"));
            foreach (string file in state.InstalledFiles)
            {
                text.AppendLine("InstalledFile=" + file);
            }
            foreach (string file in state.BackupFiles)
            {
                text.AppendLine("BackupFile=" + file);
            }
            string temp = path + ".tmp";
            File.WriteAllText(temp, text.ToString(), new UTF8Encoding(false));
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            File.Move(temp, path);
        }

        // ---------------------------------------------------------------
        // Uninstall / repair entries
        // ---------------------------------------------------------------

        private sealed class UninstallEntry
        {
            public string DisplayName = "";
            public string InstallLocation = "";
            public string DisplayIcon = "";
            public string UninstallString = "";
        }

        private static string ValueAsString(RegistryKey key, string name)
        {
            try
            {
                object value = key.GetValue(name);
                return value == null ? "" : value.ToString();
            }
            catch
            {
                return "";
            }
        }

        private static List<UninstallEntry> ReadUninstallEntries()
        {
            List<UninstallEntry> entries = new List<UninstallEntry>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            RegistryHive[] hives = new RegistryHive[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine };
            RegistryView[] views = Environment.Is64BitOperatingSystem
                ? new RegistryView[] { RegistryView.Registry64, RegistryView.Registry32 }
                : new RegistryView[] { RegistryView.Default };

            foreach (RegistryHive hive in hives)
            {
                foreach (RegistryView view in views)
                {
                    try
                    {
                        using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                        using (RegistryKey uninstall = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"))
                        {
                            if (uninstall == null)
                            {
                                continue;
                            }
                            foreach (string subName in uninstall.GetSubKeyNames())
                            {
                                try
                                {
                                    using (RegistryKey key = uninstall.OpenSubKey(subName))
                                    {
                                        if (key == null)
                                        {
                                            continue;
                                        }
                                        string displayName = ValueAsString(key, "DisplayName");
                                        if (displayName.Length == 0)
                                        {
                                            continue;
                                        }
                                        UninstallEntry entry = new UninstallEntry();
                                        entry.DisplayName = displayName;
                                        entry.InstallLocation = ValueAsString(key, "InstallLocation");
                                        entry.DisplayIcon = ValueAsString(key, "DisplayIcon");
                                        entry.UninstallString = ValueAsString(key, "UninstallString");
                                        string id = displayName + "|" + entry.InstallLocation + "|" + entry.DisplayIcon;
                                        if (seen.Add(id))
                                        {
                                            entries.Add(entry);
                                        }
                                    }
                                }
                                catch
                                {
                                }
                            }
                        }
                    }
                    catch
                    {
                    }
                }
            }
            return entries;
        }

        private static IEnumerable<string> CandidateFolders(UninstallEntry entry)
        {
            List<string> result = new List<string>();
            if (!string.IsNullOrEmpty(entry.InstallLocation))
            {
                result.Add(CleanPath(entry.InstallLocation));
            }
            AddFolderFromRegistryPath(result, entry.DisplayIcon);
            AddFolderFromRegistryPath(result, entry.UninstallString);
            return result;
        }

        private static void AddFolderFromRegistryPath(List<string> result, string registryValue)
        {
            string path = ExtractExecutableFromRegistryString(registryValue);
            if (path.Length == 0)
            {
                return;
            }
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                {
                    result.Add(CleanPath(dir));
                }
            }
            catch
            {
            }
        }

        private static string ExtractExecutableFromRegistryString(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }
            string text = value.Trim();
            if (text.StartsWith("\"", StringComparison.Ordinal))
            {
                int end = text.IndexOf('"', 1);
                if (end > 1)
                {
                    return text.Substring(1, end - 1);
                }
            }
            int comma = text.IndexOf(',');
            if (comma > 0)
            {
                string before = text.Substring(0, comma).Trim().Trim('"');
                if (before.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || before.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
                {
                    return before;
                }
            }
            int exe = text.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exe > 0)
            {
                return text.Substring(0, exe + 4).Trim('"');
            }
            return text.Trim('"');
        }

        // ---------------------------------------------------------------
        // OpenXR runtime detection
        // ---------------------------------------------------------------

        public static bool IsProcessRunning(string processName)
        {
            if (string.IsNullOrEmpty(processName))
            {
                return false;
            }
            try
            {
                Process[] processes = Process.GetProcessesByName(processName);
                bool any = processes.Length > 0;
                foreach (Process process in processes)
                {
                    process.Dispose();
                }
                return any;
            }
            catch
            {
                return false;
            }
        }

        public static bool IsGameRunning()
        {
            return IsProcessRunning("MassEffectAndromeda");
        }

        private static string ReadRegistryString(RegistryHive hive, RegistryView view, string subKey, string valueName)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                using (RegistryKey key = baseKey.OpenSubKey(subKey))
                {
                    if (key == null)
                    {
                        return "";
                    }
                    object value = key.GetValue(valueName);
                    return value == null ? "" : value.ToString();
                }
            }
            catch
            {
                return "";
            }
        }

        public static string ReadOpenXrActiveRuntime()
        {
            RegistryHive[] hives = new RegistryHive[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser };
            RegistryView[] views = Environment.Is64BitOperatingSystem
                ? new RegistryView[] { RegistryView.Registry64, RegistryView.Registry32 }
                : new RegistryView[] { RegistryView.Default };
            foreach (RegistryHive hive in hives)
            {
                foreach (RegistryView view in views)
                {
                    string value = ReadRegistryString(hive, view, @"SOFTWARE\Khronos\OpenXR\1", "ActiveRuntime");
                    if (!string.IsNullOrEmpty(value))
                    {
                        return CleanPath(Environment.ExpandEnvironmentVariables(value.Trim()));
                    }
                }
            }
            return "";
        }

        public static string GetRuntimeLabelFromPath(string path)
        {
            string lower = (path ?? "").ToLowerInvariant();
            if (lower.IndexOf("steamvr", StringComparison.Ordinal) >= 0)
            {
                return "SteamVR";
            }
            if (lower.IndexOf("oculus", StringComparison.Ordinal) >= 0 || lower.IndexOf("meta", StringComparison.Ordinal) >= 0)
            {
                return "Meta Quest Link";
            }
            if (lower.IndexOf("windows mixed reality", StringComparison.Ordinal) >= 0 || lower.IndexOf("\\wmr", StringComparison.Ordinal) >= 0)
            {
                return "Windows Mixed Reality";
            }
            if (lower.IndexOf("virtualdesktop", StringComparison.Ordinal) >= 0 || lower.IndexOf("virtual desktop", StringComparison.Ordinal) >= 0)
            {
                return "Virtual Desktop";
            }
            if (lower.IndexOf("varjo", StringComparison.Ordinal) >= 0)
            {
                return "Varjo";
            }
            if (lower.IndexOf("pico", StringComparison.Ordinal) >= 0)
            {
                return "Pico Connect";
            }
            if (lower.IndexOf("vive", StringComparison.Ordinal) >= 0)
            {
                return "VIVE";
            }
            return "OpenXR runtime";
        }

        private static bool FindSteamVrInstalled()
        {
            foreach (string root in FindSteamRoots())
            {
                try
                {
                    string bin = Path.Combine(root, @"steamapps\common\SteamVR\bin\win64");
                    if (File.Exists(Path.Combine(bin, "vrstartup.exe")) || File.Exists(Path.Combine(bin, "vrmonitor.exe")))
                    {
                        return true;
                    }
                }
                catch
                {
                }
            }
            return false;
        }

        private static bool HasOculusRuntime()
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Oculus\Support\oculus-runtime");
                return File.Exists(Path.Combine(dir, "OVRServer_x64.exe"))
                    || File.Exists(Path.Combine(dir, "OVRServer_x86.exe"));
            }
            catch
            {
                return false;
            }
        }

        public static HeadsetRuntimeInfo DetectHeadsetRuntime()
        {
            HeadsetRuntimeInfo info = new HeadsetRuntimeInfo();
            string openXrPath = ReadOpenXrActiveRuntime();
            string openXrLabel = openXrPath.Length > 0 ? GetRuntimeLabelFromPath(openXrPath) : "";
            bool openXrOnDisk = openXrPath.Length > 0 && File.Exists(openXrPath);

            bool steamVrRunning = IsProcessRunning("vrserver") || IsProcessRunning("vrmonitor");
            bool oculusRunning = IsProcessRunning("OVRServer_x64") || IsProcessRunning("OVRServer_x86");
            bool virtualDesktopRunning = IsProcessRunning("VirtualDesktop.Streamer") || IsProcessRunning("VirtualDesktop.Server");

            if (steamVrRunning)
            {
                info.Name = "SteamVR";
                info.Installed = true;
                info.Running = true;
                info.Detail = "SteamVR is running.";
                return info;
            }
            if (oculusRunning)
            {
                info.Name = "Meta Quest Link";
                info.Installed = true;
                info.Running = true;
                info.Detail = "Meta Quest Link is running.";
                return info;
            }
            if (virtualDesktopRunning)
            {
                info.Name = "Virtual Desktop";
                info.Installed = true;
                info.Running = true;
                info.Detail = "Virtual Desktop Streamer is running.";
                return info;
            }

            if (openXrOnDisk)
            {
                info.Name = openXrLabel;
                info.Installed = true;
                info.Detail = "OpenXR is set to " + openXrLabel + ". Start it before launching.";
                return info;
            }

            if (openXrPath.Length > 0)
            {
                info.Name = openXrLabel;
                info.Installed = false;
                info.Detail = "The configured OpenXR runtime file was not found.";
                return info;
            }

            if (FindSteamVrInstalled())
            {
                info.Name = "SteamVR";
                info.Installed = false;
                info.Detail = "SteamVR is installed, but it is not the active OpenXR runtime.";
                return info;
            }

            if (HasOculusRuntime())
            {
                info.Name = "Meta Quest Link";
                info.Installed = false;
                info.Detail = "Meta Quest Link is installed, but no OpenXR runtime is active.";
                return info;
            }

            info.Name = "OpenXR runtime";
            info.Installed = false;
            info.Detail = "No OpenXR runtime found. Start SteamVR, Meta Quest Link, or your headset runtime.";
            return info;
        }

        // ---------------------------------------------------------------
        // Settings, log, links
        // ---------------------------------------------------------------

        public static AppSettings LoadSettings(string path)
        {
            AppSettings settings = new AppSettings();
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    return settings;
                }
                foreach (string raw in File.ReadAllLines(path))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal) || line.StartsWith(";", StringComparison.Ordinal))
                    {
                        continue;
                    }
                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                    {
                        continue;
                    }
                    string key = line.Substring(0, eq).Trim();
                    string value = line.Substring(eq + 1).Trim();
                    if (string.Equals(key, "GamePath", StringComparison.OrdinalIgnoreCase))
                    {
                        settings.GamePath = value;
                    }
                    else if (string.Equals(key, "ViewerPath", StringComparison.OrdinalIgnoreCase))
                    {
                        settings.ViewerPath = value;
                    }
                }
            }
            catch
            {
            }
            return settings;
        }

        public static void SaveSettings(string path, AppSettings settings)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            StringBuilder text = new StringBuilder();
            text.AppendLine("# MEA Free VR settings");
            text.AppendLine("GamePath=" + (settings.GamePath ?? ""));
            text.AppendLine("ViewerPath=" + (settings.ViewerPath ?? ""));
            File.WriteAllText(path, text.ToString(), new UTF8Encoding(false));
        }

        public static void AppendLog(string message, string logPath)
        {
            try
            {
                string target = string.IsNullOrEmpty(logPath) ? LogPath : logPath;
                string dir = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                FileInfo info = new FileInfo(target);
                if (info.Exists && info.Length > 512 * 1024)
                {
                    File.Delete(target);
                }
                File.AppendAllText(target, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + Environment.NewLine, new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        public static bool OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool OpenFolder(string folder)
        {
            try
            {
                if (Directory.Exists(folder))
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", "\"" + folder.TrimEnd('\\') + "\"") { UseShellExecute = true });
                    return true;
                }
            }
            catch
            {
            }
            return false;
        }
    }
}
