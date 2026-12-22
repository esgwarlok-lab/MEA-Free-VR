using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using MeaFreeVr;

internal static class CoreTests
{
    private static int _passed;
    private static int _failed;
    private static string _root;

    private static int Main()
    {
        _root = Path.Combine(Path.GetTempPath(), "meafreevr-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        try
        {
            Run("CleanPath trims quotes and spaces", TestCleanPath);
            Run("Steam library parser reads new and old formats", TestSteamLibraryParser);
            Run("Game folder detection finds root and immediate child", TestGameFolderDetection);
            Run("Config patching sets Geo-11 Katanga VR values", TestConfigPatching);
            Run("Osiris preset switches to Full-SBS", TestOsirisPreset);
            Run("Path guard blocks traversal and rooted paths", TestPathGuard);
            Run("Mod state round trip", TestModStateRoundTrip);
            Run("InspectMod reports not installed, partial, detected, managed", TestInspectModStates);
            Run("Zip extraction blocks zip-slip entries", TestZipSlip);
            Run("Hashing and verification", TestHashing);
            Run("Runtime label mapping", TestRuntimeLabels);
            Run("Install, reinstall, and remove restores original files", TestInstallReinstallRemove);
            Run("Fresh install removes all mod-only files", TestFreshInstallRemove);
            Run("Viewer install sets Full-SBS and preserves user preset", TestViewerInstall);
            Run("Viewer archive without executables is rejected", TestViewerInvalidArchive);
            Run("Cached download with correct hash skips the network", TestCachedDownload);
        }
        finally
        {
            try
            {
                Directory.Delete(_root, true);
            }
            catch
            {
            }
        }

        Console.WriteLine();
        Console.WriteLine("Passed: " + _passed + "; Failed: " + _failed);
        return _failed == 0 ? 0 : 1;
    }

    private static void Run(string name, Action test)
    {
        try
        {
            test();
            _passed++;
            Console.WriteLine("PASS  " + name);
        }
        catch (Exception ex)
        {
            _failed++;
            Console.WriteLine("FAIL  " + name);
            Console.WriteLine("      " + ex.Message);
        }
    }

    private static void AssertTrue(bool condition, string message)
    {
        if (!condition)
        {
            throw new Exception(message);
        }
    }

    private static void AssertEqual(string expected, string actual, string message)
    {
        if (!string.Equals(expected, actual, StringComparison.Ordinal))
        {
            throw new Exception(message + " Expected [" + expected + "] but got [" + actual + "].");
        }
    }

    private static void AssertEqualInt(int expected, int actual, string message)
    {
        if (expected != actual)
        {
            throw new Exception(message + " Expected [" + expected + "] but got [" + actual + "].");
        }
    }

    private static void AssertContains(string text, string expected, string message)
    {
        if (text == null || text.IndexOf(expected, StringComparison.Ordinal) < 0)
        {
            throw new Exception(message + " Missing [" + expected + "].");
        }
    }

    private static void AssertThrows<T>(Action action, string message) where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return;
        }
        catch (Exception ex)
        {
            throw new Exception(message + " Wrong exception: " + ex.GetType().Name + ": " + ex.Message);
        }
        throw new Exception(message + " No exception was thrown.");
    }

    private static string NewDir(string name)
    {
        string path = Path.Combine(_root, name + "-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void WriteText(string path, string text)
    {
        string parent = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(parent))
        {
            Directory.CreateDirectory(parent);
        }
        File.WriteAllText(path, text, new UTF8Encoding(false));
    }

    private static string ReadText(string path)
    {
        return File.ReadAllText(path, Encoding.UTF8);
    }

    private static void CreateZip(string zipPath, List<KeyValuePair<string, string>> entries)
    {
        string parent = Path.GetDirectoryName(zipPath);
        if (!string.IsNullOrEmpty(parent))
        {
            Directory.CreateDirectory(parent);
        }
        using (FileStream stream = File.Create(zipPath))
        using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            foreach (KeyValuePair<string, string> pair in entries)
            {
                ZipArchiveEntry entry = archive.CreateEntry(pair.Key);
                using (StreamWriter writer = new StreamWriter(entry.Open(), new UTF8Encoding(false)))
                {
                    writer.Write(pair.Value);
                }
            }
        }
    }

    // ---------------------------------------------------------------

    private static void TestCleanPath()
    {
        string path = Path.Combine(_root, "Some Folder");
        AssertEqual(path, Core.CleanPath("  \"" + path + "\"  "), "Quoted path was not cleaned.");
        AssertEqual("", Core.CleanPath("   "), "Blank path was not empty.");
        AssertEqual("", Core.CleanPath(null), "Null path was not empty.");
    }

    private static void TestSteamLibraryParser()
    {
        string vdf = "\"libraryfolders\"\n{\n"
            + "\t\"0\"\n\t{\n\t\t\"path\"\t\t\"C:\\\\Program Files (x86)\\\\Steam\"\n\t}\n"
            + "\t\"1\"\n\t{\n\t\t\"path\"\t\t\"D:\\\\SteamLibrary\"\n\t}\n"
            + "}\n";
        List<string> libraries = Core.ParseSteamLibraryFolders(vdf);
        AssertTrue(libraries.Count == 2, "Expected 2 libraries but got " + libraries.Count + ".");
        AssertTrue(Core.PathsEqual(@"C:\Program Files (x86)\Steam", libraries[0]), "Unexpected first library: " + libraries[0]);
        AssertTrue(Core.PathsEqual(@"D:\SteamLibrary", libraries[1]), "Unexpected second library: " + libraries[1]);

        string oldVdf = "\"LibraryFolders\"\n{\n\t\"TimeNextStatsReport\"\t\t\"123\"\n\t\"1\"\t\t\"E:\\\\Games\\\\Steam\"\n}\n";
        List<string> oldLibraries = Core.ParseSteamLibraryFolders(oldVdf);
        AssertTrue(oldLibraries.Count == 1, "Expected 1 old-style library but got " + oldLibraries.Count + ".");
        AssertTrue(Core.PathsEqual(@"E:\Games\Steam", oldLibraries[0]), "Unexpected old-style library: " + oldLibraries[0]);
    }

    private static void TestGameFolderDetection()
    {
        string parent = NewDir("game-detect");
        string gameDir = Path.Combine(parent, "Mass Effect Andromeda");
        WriteText(Path.Combine(gameDir, Core.GameExeName), "fake exe");
        AssertTrue(Core.FindGameInFolder(gameDir) != null, "Exe was not found in the game folder.");
        AssertTrue(Core.FindGameInFolder(parent) != null, "Exe was not found in an immediate subfolder.");
        AssertTrue(Core.FindGameInFolder(Path.Combine(parent, "missing")) == null, "Missing folder should not be detected.");

        GameInstall direct = Core.GameFromDirectory(gameDir);
        AssertTrue(direct != null && !direct.IsSteam, "Direct folder should not be marked as Steam.");
        string steamDir = Path.Combine(NewDir("steamlib"), "steamapps", "common", "Mass Effect Andromeda");
        WriteText(Path.Combine(steamDir, Core.GameExeName), "fake exe");
        GameInstall steam = Core.GameFromDirectory(steamDir);
        AssertTrue(steam != null && steam.IsSteam, "Steam library folder should be marked as Steam.");
    }

    private static void TestConfigPatching()
    {
        string d3dx = "[Device]\r\nupscaling = 1\r\n;force_stereo=0\r\nforce_stereo=0\r\n";
        string patched = Core.PatchD3dxIni(d3dx);
        AssertContains(patched, "force_stereo = 2", "force_stereo was not enabled.");
        AssertContains(patched, "upscaling = 0", "upscaling was not disabled.");
        AssertContains(patched, ";force_stereo=0", "Commented force_stereo line should be kept.");
        AssertTrue(Core.IniHasValue(patched, "force_stereo", "2"), "Patched d3dx.ini should match force_stereo=2.");
        AssertTrue(!Core.IniHasValue(patched, "force_stereo", "0"), "Commented force_stereo=0 should not match.");

        string d3dxdm = "[Device]\r\ndirect_mode = sbs\r\n[Stereo]\r\ndm_separation = 20\r\n";
        string patchedDm = Core.PatchD3dxdmIni(d3dxdm);
        AssertContains(patchedDm, "direct_mode = katanga_vr", "direct_mode was not set to katanga_vr.");
        AssertTrue(Core.IniHasValue(patchedDm, "direct_mode", "katanga_vr"), "Patched d3dxdm.ini should match katanga_vr.");
        AssertTrue(!Core.IniHasValue(patchedDm, "direct_mode", "sbs"), "Old direct_mode value should be gone.");

        string missing = Core.PatchD3dxdmIni("[Device]\r\n");
        AssertTrue(Core.IniHasValue(missing, "direct_mode", "katanga_vr"), "Appended direct_mode was not detected.");
    }

    private static void TestOsirisPreset()
    {
        string json = "{\"version\":1,\"name\":\"default\",\"config\":{\"stereo_mode\":0,\"swap_eyes\":true,\"nested\":{\"stereo_mode\": 5}}}";
        string patched = Core.PatchOsirisPreset(json);
        AssertContains(patched, "\"stereo_mode\": 2", "stereo_mode was not set to Full-SBS.");
        AssertContains(patched, "\"stereo_mode\": 5", "Nested value should not be changed.");
        AssertThrows<InvalidDataException>(delegate { Core.PatchOsirisPreset("{\"config\":{}}"); }, "Missing stereo_mode should fail.");
    }

    private static void TestPathGuard()
    {
        string root = NewDir("guard");
        string good = Core.CombineUnderRoot(root, @"ShaderFixes\sub\file.txt");
        AssertTrue(good.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase), "Good path should stay under root.");
        AssertThrows<InvalidDataException>(delegate { Core.CombineUnderRoot(root, @"..\evil.txt"); }, "Parent traversal should be rejected.");
        AssertThrows<InvalidDataException>(delegate { Core.CombineUnderRoot(root, @"ShaderFixes\..\..\evil.txt"); }, "Nested traversal should be rejected.");
        AssertThrows<InvalidDataException>(delegate { Core.CombineUnderRoot(root, @"C:\Windows\evil.txt"); }, "Rooted path should be rejected.");
    }

    private static void TestModStateRoundTrip()
    {
        string dir = NewDir("state");
        string path = Path.Combine(dir, "mod-state.ini");
        ModStateRecord state = new ModStateRecord();
        state.Version = "1.0.0";
        state.GamePath = @"D:\Games\Mass Effect Andromeda";
        state.InstalledAt = "2026-12-22 15:00:00";
        state.InstalledFiles.Add("d3d11.dll");
        state.InstalledFiles.Add(@"ShaderFixes\a.txt");
        state.BackupFiles.Add("d3d11.dll");
        Core.SaveModState(path, state);
        ModStateRecord loaded = Core.LoadModState(path);
        AssertTrue(loaded != null, "State was not loaded.");
        AssertEqual(state.GamePath, loaded.GamePath, "GamePath mismatch.");
        AssertEqual("1.0.0", loaded.Version, "Version mismatch.");
        AssertTrue(loaded.InstalledFiles.Count == 2 && loaded.BackupFiles.Count == 1, "File lists mismatch.");
        AssertTrue(Core.LoadModState(Path.Combine(dir, "missing.ini")) == null, "Missing state should load as null.");
    }

    private static void TestInspectModStates()
    {
        string dir = NewDir("inspect");
        string game = Path.Combine(dir, "game");
        string statePath = Path.Combine(dir, "data", "mod-state.ini");
        string backupDir = Path.Combine(dir, "data", "backup");
        WriteText(Path.Combine(game, Core.GameExeName), "exe");

        AssertTrue(Core.InspectMod(game, statePath, backupDir).State == ModState.NotInstalled, "Empty game should be NotInstalled.");
        WriteText(Path.Combine(game, "d3d11.dll"), "dll");
        AssertTrue(Core.InspectMod(game, statePath, backupDir).State == ModState.Partial, "Single DLL should be Partial.");

        WriteText(Path.Combine(game, "d3dcompiler_47.dll"), "compiler");
        WriteText(Path.Combine(game, "nvapi64.dll"), "nvapi");
        WriteText(Path.Combine(game, "d3dxdm.ini"), "[Device]\r\ndirect_mode = katanga_vr\r\n");
        WriteText(Path.Combine(game, "d3dx.ini"), "[Device]\r\nupscaling = 0\r\nforce_stereo = 2\r\n");
        WriteText(Path.Combine(game, "ShaderFixes", "a.txt"), "shader");
        AssertTrue(Core.InspectMod(game, statePath, backupDir).State == ModState.Detected, "Valid external install should be Detected.");

        ModStateRecord state = new ModStateRecord();
        state.GamePath = game;
        state.InstalledFiles.Add("d3d11.dll");
        Core.SaveModState(statePath, state);
        AssertTrue(Core.InspectMod(game, statePath, backupDir).State == ModState.Managed, "Valid managed install should be Managed.");
    }

    private static void TestZipSlip()
    {
        string dir = NewDir("zipslip");
        string zip = Path.Combine(dir, "evil.zip");
        CreateZip(zip, new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("../evil.txt", "bad")
        });
        string extract = Path.Combine(dir, "out");
        AssertThrows<InvalidDataException>(delegate { StackInstaller.ExtractZipSafely(zip, extract); }, "Zip-slip entry should fail extraction.");
        AssertTrue(!File.Exists(Path.Combine(dir, "evil.txt")), "Zip-slip file escaped the output folder.");
        AssertTrue(!File.Exists(Path.Combine(Path.GetDirectoryName(extract), "evil.txt")), "Zip-slip file escaped the extraction root.");
    }

    private static void TestHashing()
    {
        string dir = NewDir("hash");
        string file = Path.Combine(dir, "abc.txt");
        WriteText(file, "abc");
        string expected = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
        AssertEqual(expected, StackInstaller.ComputeSha256(file), "SHA-256 mismatch.");
        AssertTrue(StackInstaller.VerifyFile(file, expected), "Correct hash should verify.");
        AssertTrue(StackInstaller.VerifyFile(file, expected.ToUpperInvariant()), "Hash check should ignore case.");
        AssertTrue(!StackInstaller.VerifyFile(file, new string('0', 64)), "Wrong hash should not verify.");
    }

    private static void TestRuntimeLabels()
    {
        AssertEqual("SteamVR", Core.GetRuntimeLabelFromPath(@"C:\Program Files (x86)\Steam\steamapps\common\SteamVR\steamxr_win64.json"), "SteamVR label.");
        AssertEqual("Meta Quest Link", Core.GetRuntimeLabelFromPath(@"C:\Program Files\Oculus\Support\oculus-runtime\oculus_openxr_64.json"), "Oculus label.");
        AssertEqual("Virtual Desktop", Core.GetRuntimeLabelFromPath(@"C:\Program Files\Virtual Desktop Streamer\OpenXR\virtualdesktop-openxr.json"), "Virtual Desktop label.");
        AssertEqual("OpenXR runtime", Core.GetRuntimeLabelFromPath(@"C:\Unknown\runtime.json"), "Fallback label.");
    }

    private static void CreateFakeGeoArchive(string zipPath, string dllContent)
    {
        CreateZip(zipPath, new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("x32/d3d11.dll", "wrong architecture"),
            new KeyValuePair<string, string>("x64/d3d11.dll", dllContent),
            new KeyValuePair<string, string>("x64/d3dcompiler_47.dll", "geo compiler"),
            new KeyValuePair<string, string>("x64/nvapi64.dll", "geo nvapi"),
            new KeyValuePair<string, string>("x64/d3dxdm.ini", "[Device]\r\ndirect_mode = sbs\r\n[Stereo]\r\ndm_separation = 20\r\ndm_convergence = 3.0\r\n"),
            new KeyValuePair<string, string>("x64/d3dx.ini", "should not be used")
        });
    }

    private static void CreateFakeFixArchive(string zipPath)
    {
        CreateZip(zipPath, new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("d3dx.ini", "; test fix\r\n[Device]\r\nupscaling = 1\r\n;force_stereo=0\r\nforce_stereo=0\r\n"),
            new KeyValuePair<string, string>("d3d11.dll", "old fix dll that must not be copied"),
            new KeyValuePair<string, string>("ShaderFixes/a.txt", "shader A"),
            new KeyValuePair<string, string>("ShaderFixes/sub/b.txt", "shader B")
        });
    }

    private static void TestInstallReinstallRemove()
    {
        string dir = NewDir("install");
        string game = Path.Combine(dir, "Mass Effect Andromeda");
        WriteText(Path.Combine(game, Core.GameExeName), "game exe");
        WriteText(Path.Combine(game, "d3d11.dll"), "ORIGINAL DLL");
        WriteText(Path.Combine(game, "d3dx.ini"), "ORIGINAL CONFIG");
        string geoZip = Path.Combine(dir, "geo.zip");
        string fixZip = Path.Combine(dir, "fix.zip");
        CreateFakeGeoArchive(geoZip, "GEO DLL");
        CreateFakeFixArchive(fixZip);
        string stage = Path.Combine(dir, "cache", "stage");
        string backup = Path.Combine(dir, "data", "backup");
        string statePath = Path.Combine(dir, "data", "mod-state.ini");

        StackInstaller.InstallModFromArchives(game, geoZip, fixZip, stage, backup, statePath, null);

        AssertEqual("GEO DLL", ReadText(Path.Combine(game, "d3d11.dll")), "Geo DLL was not installed from x64.");
        AssertEqual("geo compiler", ReadText(Path.Combine(game, "d3dcompiler_47.dll")), "Geo compiler was not installed.");
        AssertEqual("geo nvapi", ReadText(Path.Combine(game, "nvapi64.dll")), "Geo nvapi was not installed.");
        AssertTrue(!File.Exists(Path.Combine(game, "d3dcompiler_46.dll")), "Old 46 compiler should not be installed.");
        AssertContains(ReadText(Path.Combine(game, "d3dxdm.ini")), "direct_mode = katanga_vr", "d3dxdm.ini was not patched.");
        string d3dx = ReadText(Path.Combine(game, "d3dx.ini"));
        AssertContains(d3dx, "force_stereo = 2", "d3dx.ini was not patched.");
        AssertContains(d3dx, "upscaling = 0", "d3dx.ini upscaling was not disabled.");
        AssertContains(d3dx, "; test fix", "The fix's own d3dx.ini should be used.");
        AssertEqual("shader B", ReadText(Path.Combine(game, "ShaderFixes", "sub", "b.txt")), "ShaderFixes files were not installed.");
        AssertEqual("ORIGINAL DLL", ReadText(Path.Combine(backup, "d3d11.dll")), "Original DLL was not backed up.");
        AssertEqual("ORIGINAL CONFIG", ReadText(Path.Combine(backup, "d3dx.ini")), "Original config was not backed up.");
        AssertTrue(Core.InspectMod(game, statePath, backup).State == ModState.Managed, "Install should be Managed.");
        ModStateRecord firstState = Core.LoadModState(statePath);
        AssertTrue(firstState != null && firstState.BackupFiles.Count == 2, "State should record two backups.");

        // Reinstall: backups must remain the original files, not the modded ones.
        StackInstaller.InstallModFromArchives(game, geoZip, fixZip, stage, backup, statePath, null);
        AssertEqual("ORIGINAL DLL", ReadText(Path.Combine(backup, "d3d11.dll")), "Reinstall overwrote the original DLL backup.");
        AssertEqual("ORIGINAL CONFIG", ReadText(Path.Combine(backup, "d3dx.ini")), "Reinstall overwrote the original config backup.");
        ModStateRecord secondState = Core.LoadModState(statePath);
        AssertTrue(secondState != null && secondState.BackupFiles.Count == 2, "Reinstall should keep two backups.");
        AssertEqual("GEO DLL", ReadText(Path.Combine(game, "d3d11.dll")), "Reinstall did not rewrite the mod DLL.");

        RemoveResult result = StackInstaller.RemoveModInstall(statePath, backup);
        AssertTrue(result.Removed, "Remove should report success.");
        AssertEqualInt(2, result.RestoredFiles, "Two original files should be restored.");
        AssertEqual("ORIGINAL DLL", ReadText(Path.Combine(game, "d3d11.dll")), "Original DLL was not restored.");
        AssertEqual("ORIGINAL CONFIG", ReadText(Path.Combine(game, "d3dx.ini")), "Original config was not restored.");
        AssertTrue(!File.Exists(Path.Combine(game, "d3dxdm.ini")), "Mod-only d3dxdm.ini was not removed.");
        AssertTrue(!File.Exists(Path.Combine(game, "nvapi64.dll")), "Mod-only nvapi64.dll was not removed.");
        AssertTrue(!File.Exists(Path.Combine(game, "d3dcompiler_47.dll")), "Mod-only compiler was not removed.");
        AssertTrue(!Directory.Exists(Path.Combine(game, "ShaderFixes")), "ShaderFixes folder should be removed when empty.");
        ModStateRecord tombstone = Core.LoadModState(statePath);
        AssertTrue(tombstone != null && tombstone.Removed && tombstone.InstalledFiles.Count == 0, "State should be a removed tombstone.");
        AssertTrue(!Directory.Exists(backup), "Backup folder should be removed.");
        AssertTrue(File.Exists(Path.Combine(game, Core.GameExeName)), "Game exe must not be touched.");
        AssertTrue(Core.InspectMod(game, statePath, backup).State == ModState.NotInstalled, "After removal the mod should be NotInstalled.");

        RemoveResult again = StackInstaller.RemoveModInstall(statePath, backup);
        AssertTrue(!again.Removed, "Second remove should be a no-op.");
    }

    private static void TestFreshInstallRemove()
    {
        string dir = NewDir("fresh");
        string game = Path.Combine(dir, "game");
        WriteText(Path.Combine(game, Core.GameExeName), "game exe");
        string geoZip = Path.Combine(dir, "geo.zip");
        string fixZip = Path.Combine(dir, "fix.zip");
        CreateFakeGeoArchive(geoZip, "GEO DLL");
        CreateFakeFixArchive(fixZip);
        string stage = Path.Combine(dir, "stage");
        string backup = Path.Combine(dir, "backup");
        string statePath = Path.Combine(dir, "mod-state.ini");

        StackInstaller.InstallModFromArchives(game, geoZip, fixZip, stage, backup, statePath, null);
        ModStateRecord state = Core.LoadModState(statePath);
        AssertTrue(state != null && state.BackupFiles.Count == 0, "Fresh install should not create backups.");
        AssertTrue(Directory.GetFileSystemEntries(backup).Length == 0, "Backup folder should be empty on a fresh install.");

        RemoveResult result = StackInstaller.RemoveModInstall(statePath, backup);
        AssertTrue(result.Removed && result.RestoredFiles == 0, "Fresh remove should not restore files.");
        AssertTrue(result.DeletedFiles >= 7, "Expected mod files to be deleted, got " + result.DeletedFiles + ".");
        AssertTrue(!File.Exists(Path.Combine(game, "d3d11.dll")), "d3d11.dll should be gone.");
        AssertTrue(!File.Exists(Path.Combine(game, "d3dx.ini")), "d3dx.ini should be gone.");
        AssertTrue(!Directory.Exists(Path.Combine(game, "ShaderFixes")), "ShaderFixes should be gone.");
        AssertTrue(File.Exists(Path.Combine(game, Core.GameExeName)), "Game exe must not be touched.");
    }

    private static void CreateFakeOsirisZip(string zipPath, bool includeExes)
    {
        List<KeyValuePair<string, string>> entries = new List<KeyValuePair<string, string>>();
        if (includeExes)
        {
            entries.Add(new KeyValuePair<string, string>("osiris-gui.exe", "fake gui"));
            entries.Add(new KeyValuePair<string, string>("osiris-vr-viewer.exe", "fake viewer"));
            entries.Add(new KeyValuePair<string, string>("osiris_vr_core.dll", "fake core"));
        }
        entries.Add(new KeyValuePair<string, string>("presets/default.json", "{\"version\":1,\"name\":\"default\",\"config\":{\"stereo_mode\":0,\"swap_eyes\":true,\"head_lock\":false}}"));
        entries.Add(new KeyValuePair<string, string>("docs/readme.txt", "docs"));
        CreateZip(zipPath, entries);
    }

    private static void TestViewerInstall()
    {
        string dir = NewDir("viewer");
        string zip = Path.Combine(dir, "osiris.zip");
        CreateFakeOsirisZip(zip, true);
        string viewer = Path.Combine(dir, "viewer");
        string stage = Path.Combine(dir, "stage");

        StackInstaller.InstallViewerFromArchive(zip, stage, viewer, null);
        AssertTrue(File.Exists(Path.Combine(viewer, "osiris-gui.exe")), "osiris-gui.exe was not installed.");
        AssertTrue(File.Exists(Path.Combine(viewer, "osiris-vr-viewer.exe")), "osiris-vr-viewer.exe was not installed.");
        AssertTrue(File.Exists(Path.Combine(viewer, "docs", "readme.txt")), "Viewer docs were not installed.");
        AssertContains(ReadText(Path.Combine(viewer, "presets", "default.json")), "\"stereo_mode\": 2", "Viewer preset was not set to Full-SBS.");
        AssertEqual(viewer, Core.FindOsirisInFolder(viewer), "Viewer folder should be detected.");
        AssertEqual(viewer, Core.FindOsirisInFolder(dir), "Viewer should be found one level down.");

        string presetPath = Path.Combine(viewer, "presets", "default.json");
        WriteText(presetPath, "{\"version\":1,\"name\":\"default\",\"config\":{\"stereo_mode\":4}}");
        StackInstaller.InstallViewerFromArchive(zip, stage, viewer, null);
        AssertContains(ReadText(presetPath), "\"stereo_mode\":4", "User preset should be preserved on reinstall.");
    }

    private static void TestViewerInvalidArchive()
    {
        string dir = NewDir("viewer-bad");
        string zip = Path.Combine(dir, "osiris-bad.zip");
        CreateFakeOsirisZip(zip, false);
        AssertThrows<InvalidDataException>(
            delegate { StackInstaller.InstallViewerFromArchive(zip, Path.Combine(dir, "stage"), Path.Combine(dir, "viewer"), null); },
            "Viewer archive without executables should be rejected.");
    }

    private static void TestCachedDownload()
    {
        string dir = NewDir("cached");
        string file = Path.Combine(dir, "cached.bin");
        WriteText(file, "cached content");
        string hash = StackInstaller.ComputeSha256(file);
        long reported = -1;
        string result = StackInstaller.DownloadFile("https://invalid.example.invalid/should-not-be-requested", file, hash, delegate(long read, long total) { reported = total; });
        AssertEqual(file, result, "Cached download should return the existing path.");
        AssertTrue(reported == new FileInfo(file).Length, "Cached download should report the full size.");
        AssertEqual("cached content", ReadText(file), "Cached file must not be changed.");
    }
}
