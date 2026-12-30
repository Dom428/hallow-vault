// Hallow Vault tests (v1.18). Strict rules: made-up games and saves only, in a scratch folder - never your real vault, settings, saves,
// registry, network, clipboard or tray. HALLOW_FAMILY_TEST = %TEMP%\HallowVaultTest<pid> is set before anything else runs, so settings,
// the vault and every "user folder" live there; registry saves are made from text (never read from or written to the registry).
//   tests\VaultTests.exe              run the tests (0 = all passed)
//   tests\VaultTests.exe --prep <dir> make a made-up test folder for "HallowVault.exe --snap" (HALLOW_FAMILY_TEST=<dir>)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace HallowVault.Tests
{
    public static partial class Run
    {
        static int pass, fail;
        static void Ok(bool c, string name) { if (c) { pass++; Console.WriteLine("ok   " + name); } else { fail++; Console.WriteLine("FAIL " + name); } }
        static string Dir;

        [STAThread]
        public static int Main(string[] args)
        {
            // Theme.xaml names its converters' assembly "HallowVault": that's this exe while testing
            AppDomain.CurrentDomain.AssemblyResolve += (s, e) => new AssemblyName(e.Name).Name == "HallowVault" ? typeof(Run).Assembly : null;
            int pi = Array.IndexOf(args, "--prep");
            if (pi >= 0 && pi + 1 < args.Length) { Prep(Path.GetFullPath(args[pi + 1])); return 0; }
            Dir = Path.Combine(Path.GetTempPath(), "HallowVaultTest" + Process.GetCurrentProcess().Id);
            Directory.CreateDirectory(Dir);
            Environment.SetEnvironmentVariable("HALLOW_FAMILY_TEST", Dir);
            Saves.Home = Path.Combine(Dir, "profile"); Family.Home = Saves.Home;
            try
            {
                Safe("test folder", TestFolderIsScratch);
                Safe("game filter", FilterTests);
                Safe("game filter speed", FilterSpeed);
                Safe("shortcuts", ShortcutTests);
                Safe("notes", NoteTests);
                Safe("notes travel", NotesTravel);
                Safe("restore to a folder", RestoreToTests);
                Safe("restore to a folder (unsafe zip)", RestoreToUnsafe);
                Safe("versions for the family link", VersionsTests);
                Safe("existing: backup, list, restore, pins", ExistingBasics);
                Safe("main window find", WindowFind);
                Safe("log and check search", ListFilterTests);
                Safe("log and check search in their windows", WindowLists);
                Safe("another PC's family backup: the list", MovePlan);
                Safe("another PC's family backup: writing it", MoveApply);
                Safe("another PC's family backup: refusing", MoveRefuses);
                Safe("another PC's family backup: cut off", MoveCutOff);
                Safe("another PC's family backup: unsafe entries", MoveUnsafe);
                Safe("another PC's family backup: the window", MoveWindow);
            }
            finally { Cleanup(Dir); }
            Console.WriteLine();
            Console.WriteLine(pass + " passed, " + fail + " failed");
            return fail == 0 ? 0 : 1;
        }
        static void Safe(string name, Action a)
        {
            try { a(); } catch (Exception ex) { fail++; Console.WriteLine("FAIL " + name + " threw " + ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace); }
        }
        // removes only what the tests made, file by file
        static void Cleanup(string dir)
        {
            try
            {
                if (!dir.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(dir).StartsWith("HallowVaultTest")) return;
                foreach (var f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories)) { try { File.SetAttributes(f, FileAttributes.Normal); File.Delete(f); } catch { } }
                foreach (var d in Directory.GetDirectories(dir, "*", SearchOption.AllDirectories).OrderByDescending(x => x.Length)) { try { Directory.Delete(d); } catch { } }
                Directory.Delete(dir);
            }
            catch { }
        }

        // ---------------------------------------------------------------- helpers
        static string Mk(string path, string text) { Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path, text); return path; }
        // a backup of `g` as if made at `when` (Backups.Make names zips by the second, so each gets its own time and name)
        static BackupInfo Backup(string root, Game g, List<SaveRoot> rs, string reason, DateTime when)
        {
            when = DateTime.SpecifyKind(when, DateTimeKind.Local);   // (as Make writes it: local time with its offset)
            int sk; var b = Backups.Make(root, g, rs, reason, out sk);
            var to = Path.Combine(Path.GetDirectoryName(b.File), when.ToString("yyyy-MM-dd HH.mm.ss") + ".zip");
            if (File.Exists(to)) File.Delete(to);
            File.Move(b.File, to);
            using (var z = ZipFile.Open(to, ZipArchiveMode.Update))
            {
                var e = z.GetEntry("vault.json"); BackupInfo info; using (var s = e.Open()) info = (BackupInfo)new DataContractJsonSerializer(typeof(BackupInfo)).ReadObject(s);
                e.Delete(); info.Created = when.ToString("o");
                using (var s = z.CreateEntry("vault.json").Open()) new DataContractJsonSerializer(typeof(BackupInfo)).WriteObject(s, info);
            }
            return Backups.Read(to);
        }
        static List<SaveRoot> Roots(params string[] paths)
        {
            return paths.Select(p => new SaveRoot { Path = p, Kind = "Save folder", Files = 1, Bytes = 1 }).ToList();
        }

        // ---------------------------------------------------------------- tests
        static void TestFolderIsScratch()
        {
            Ok(Link.TestDir == Dir, "HALLOW_FAMILY_TEST points at the scratch folder");
            Ok(VaultSettings.Dir.StartsWith(Dir, StringComparison.OrdinalIgnoreCase), "settings live in the scratch folder");
            Ok(Backups.DefaultRoot().StartsWith(Dir, StringComparison.OrdinalIgnoreCase), "the vault lives in the scratch folder");
        }

        static void FilterTests()
        {
            Ok(GameFilter.State(true, false, 3, false, false, false) == "ok", "state: backed up");
            Ok(GameFilter.State(true, false, 0, false, false, false) == "notyet", "state: saves, no backup yet");
            Ok(GameFilter.State(true, true, 3, true, true, true) == "off", "state: turned off wins");
            Ok(GameFilter.State(true, false, 3, true, false, false) == "attention", "state: save alarm needs a look");
            Ok(GameFilter.State(true, false, 3, false, true, false) == "attention", "state: last backup failed needs a look");
            Ok(GameFilter.State(true, false, 3, false, false, true) == "attention", "state: a damaged backup needs a look");
            Ok(GameFilter.State(false, false, 0, true, false, false) == "attention", "state: saves gone (alarm) needs a look");
            Ok(GameFilter.State(false, false, 0, false, false, false) == "nosaves", "state: no saves found");
            Ok(GameFilter.State(false, false, 0, false, true, false) == "nosaves", "state: a stale failure without saves or backups isn't shown as needing a look");
            Ok(GameFilter.Shows(GameFilter.All, "nosaves") && GameFilter.Shows(GameFilter.All, "off"), "All shows everything");
            Ok(GameFilter.Shows(GameFilter.Attention, "attention") && !GameFilter.Shows(GameFilter.Attention, "ok"), "Needs a look shows only those");
            Ok(GameFilter.Shows(GameFilter.NotYet, "notyet") && !GameFilter.Shows(GameFilter.NotYet, "nosaves"), "Not backed up yet shows only games with saves and no backup");
            Ok(GameFilter.Shows(GameFilter.Off, "off") && !GameFilter.Shows(GameFilter.Off, "ok"), "Turned off shows only those");
            Func<string, string, string[], bool> m = (q, n, more) => GameFilter.Matches(GameFilter.Words(q), n, more);
            Ok(m("", "Ember Road", null), "an empty search matches");
            Ok(m("ember", "Ember Road", null) && m("EMBER", "Ember Road", null), "search ignores case");
            Ok(m("road ember", "Ember Road", null), "every word, any order");
            Ok(!m("ember sky", "Ember Road", null), "every word must match");
            Ok(m("witcher3", "The Witcher 3: Wild Hunt", null), "punctuation and spaces don't matter (witcher3)");
            Ok(m("steam", "Ember Road", new[] { "Steam" }), "the launcher matches");
            Ok(m("my games", "Ember Road", new[] { "My Games" }), "a save place matches");
            Ok(!m("xbox", "Ember Road", new[] { "Steam", null }), "no match, nulls are fine");
            Ok(GameFilter.Words("  two   words ").Length == 2, "extra spaces are ignored");
        }

        static void FilterSpeed()
        {
            var rnd = new Random(7); var names = new List<Tuple<string, string[]>>();
            var parts = new[] { "Ember", "Road", "Lantern", "Iron", "Sky", "Hollow", "Tide", "Star", "Moss", "Echo", "Crown", "Rift" };
            for (int i = 0; i < 20000; i++) names.Add(Tuple.Create(parts[rnd.Next(parts.Length)] + " " + parts[rnd.Next(parts.Length)] + " " + i, new[] { "Steam", "My Games", "Saved" }));
            var sw = Stopwatch.StartNew(); int hits = 0;
            foreach (var q in new[] { "e", "em", "emb", "embe", "ember", "ember r" }) { var w = GameFilter.Words(q); hits = names.Count(n => GameFilter.Matches(w, n.Item1, n.Item2)); }
            sw.Stop();
            Ok(hits > 0 && sw.ElapsedMilliseconds < 1500, "typing 6 keys over 20,000 made-up games takes " + sw.ElapsedMilliseconds + " ms (under 1.5 s)");
        }

        static void ShortcutTests()
        {
            Ok(Shortcuts.For(Key.F, ModifierKeys.Control) == "find", "Ctrl+F finds");
            Ok(Shortcuts.For(Key.B, ModifierKeys.Control) == "backup-all", "Ctrl+B backs up everything");
            Ok(Shortcuts.For(Key.N, ModifierKeys.Control) == "add-game", "Ctrl+N adds a game");
            Ok(Shortcuts.For(Key.L, ModifierKeys.Control) == "log", "Ctrl+L opens the log");
            Ok(Shortcuts.For(Key.OemComma, ModifierKeys.Control) == "settings", "Ctrl+, opens Settings");
            Ok(Shortcuts.For(Key.F5, ModifierKeys.None) == "rescan", "F5 looks again");
            Ok(Shortcuts.For(Key.Escape, ModifierKeys.None) == "escape", "Esc");
            Ok(Shortcuts.For(Key.F, ModifierKeys.None) == null && Shortcuts.For(Key.B, ModifierKeys.Shift) == null, "plain typing is never a shortcut");
            Ok(Shortcuts.For(Key.B, ModifierKeys.Control | ModifierKeys.Alt) == null, "Ctrl+Alt (AltGr) is left for typing");
            Ok(Shortcuts.For(Key.F, ModifierKeys.Control | ModifierKeys.Shift) == null, "Ctrl+Shift+F isn't taken");
            Ok(Shortcuts.For(Key.F5, ModifierKeys.Control) == null, "Ctrl+F5 isn't taken");
            Ok(Shortcuts.List.Length == 7, "Settings lists 7 shortcuts");
        }

        static void NoteTests()
        {
            var root = Path.Combine(Dir, "vault-notes"); var g = new Game { Id = "vaultgame:n", Name = "Lantern Tide", Source = "custom" };
            var save = Path.Combine(Saves.Home, "Saves", "Lantern"); Mk(Path.Combine(save, "slot1.sav"), "one");
            var b1 = Backup(root, g, Roots(save), "you asked", new DateTime(2026, 3, 1, 10, 0, 0));
            var b2 = Backup(root, g, Roots(save), "daily", new DateTime(2026, 3, 2, 10, 0, 0));
            var gdir = Backups.GameDir(root, g);
            var zipBefore = File.ReadAllBytes(b1.File);
            Ok(Backups.SetNote(b1.File, "Before the final boss") == "Before the final boss", "a note is stored");
            Ok(File.Exists(Path.Combine(gdir, Backups.NotesFile)), "notes.txt is next to the zips");
            Ok(File.ReadAllBytes(b1.File).SequenceEqual(zipBefore), "a note never changes the zip");
            var hs = Backups.List(root, g);
            Ok(hs.First(x => x.File == b1.File).Note == "Before the final boss" && hs.First(x => x.File == b2.File).Note == null, "List gives each version its note");
            Ok(Backups.CleanNote("a\tb\r\nc") == "a b c", "tabs and line breaks become spaces");
            Ok(Backups.CleanNote(new string('x', 200)).Length == Backups.NoteMax, "notes are at most " + Backups.NoteMax + " characters");
            Backups.SetNote(b2.File, "Lighthouse \u2013 100% \u2713");
            Ok(Backups.Notes(gdir)[Path.GetFileName(b2.File)] == "Lighthouse \u2013 100% \u2713", "notes keep any characters (UTF-8)");
            Backups.SetNote(b1.File, "   ");
            Ok(!Backups.Notes(gdir).ContainsKey(Path.GetFileName(b1.File)), "an empty note removes it");
            Backups.SetPin(b2.File, true);
            Ok(Backups.List(root, g).First(x => x.File == b2.File).Pinned, "pins still work beside notes");
            File.Delete(b2.File); Backups.SetNote(b1.File, "");
            Ok(!File.Exists(Path.Combine(gdir, Backups.NotesFile)), "notes of pruned zips are forgotten, and no notes = no notes.txt");
            File.WriteAllText(Path.Combine(gdir, Backups.NotesFile), "garbage line\n\tno name\n" + Path.GetFileName(b1.File) + "\tok\n");
            Ok(Backups.Notes(gdir).Count == 1, "a broken notes.txt is read as far as it makes sense");
        }

        static void NotesTravel()
        {
            var root = Path.Combine(Dir, "vault-travel"); var copy = Path.Combine(Dir, "copy-travel");
            var g = new Game { Id = "vaultgame:t", Name = "Iron Sky", Source = "custom" };
            var save = Path.Combine(Saves.Home, "Saves", "IronSky"); Mk(Path.Combine(save, "a.sav"), "aaa");
            var b = Backup(root, g, Roots(save), "you asked", new DateTime(2026, 4, 1, 9, 0, 0));
            Backups.SetNote(b.File, "Act 2");
            Directory.CreateDirectory(copy);
            Backups.Mirror(root, copy);
            var cdir = Path.Combine(copy, Path.GetFileName(Backups.GameDir(root, g)));
            Ok(Backups.Notes(cdir).ContainsKey(Path.GetFileName(b.File)), "the second copy gets the notes");
            var st = Backups.CopyState(root, copy, 0);
            Ok(st.Conflicts.Count == 0, "notes.txt isn't taken for a sync conflict");
            File.WriteAllText(Path.Combine(cdir, "notes (1).txt"), "x");
            Ok(Backups.CopyState(root, copy, 0).Conflicts.Count == 1, "a cloud app's \"notes (1).txt\" is spotted as a conflict");
            File.Delete(Path.Combine(cdir, "notes (1).txt"));
            Backups.SetNote(b.File, ""); Backups.Mirror(root, copy);
            Ok(!File.Exists(Path.Combine(cdir, Backups.NotesFile)), "removing the last note removes it from the copy too");
            Backups.SetNote(b.File, "Act 3");
            int n; var ex = Mover.Export(root, new Places(), id => null, Path.Combine(Dir, "export"), out n);
            var edir = Path.Combine(ex, Path.GetFileName(Backups.GameDir(root, g)));
            Ok(n == 1 && Backups.Notes(edir).ContainsKey(Path.GetFileName(b.File)), "Export for a new PC takes the notes along");
        }

        static void RestoreToTests()
        {
            var root = Path.Combine(Dir, "vault-redirect"); var g = new Game { Id = "vaultgame:r", Name = "Moss Echo", Source = "custom" };
            var save = Path.Combine(Saves.Home, "Documents", "My Games", "Moss Echo");
            Mk(Path.Combine(save, "slot1.sav"), "slot one"); Mk(Path.Combine(save, "sub", "deep.sav"), "deep");
            var cfg = Mk(Path.Combine(Saves.Home, "AppData", "Local", "MossEcho", "settings.ini"), "volume=3");
            var rs = new List<SaveRoot> { new SaveRoot { Path = save, Kind = "My Games" }, new SaveRoot { Path = cfg, Kind = "Settings file" },
                new SaveRoot { Path = @"HKCU\Software\Made Up Studio\Moss Echo", Kind = "Registry", RegText = "Windows Registry Editor Version 5.00\r\n\r\n[HKEY_CURRENT_USER\\Software\\Made Up Studio\\Moss Echo]\r\n\"Volume\"=dword:00000003\r\n" } };
            var b = Backup(root, g, rs, "you asked", new DateTime(2026, 5, 6, 7, 8, 0));
            Backups.SetNote(b.File, "Boss down"); b = Backups.List(root, g)[0];
            // the saves change after the backup: restoring to a folder must leave them alone
            File.WriteAllText(Path.Combine(save, "slot1.sav"), "changed since");
            var target = Path.Combine(Dir, "look inside"); Directory.CreateDirectory(target);
            Mk(Path.Combine(target, "keep me.txt"), "mine");
            int files; var outDir = Backups.RestoreTo(b, target, out files);
            Ok(Path.GetFileName(outDir) == "Moss Echo 2026-05-06 0708", "a new folder named after the game and the version (" + Path.GetFileName(outDir) + ")");
            Ok(files == 4, "every file in the version is written (" + files + ")");
            var mg = Path.Combine(outDir, "Moss Echo");
            Ok(File.ReadAllText(Path.Combine(mg, "slot1.sav")) == "slot one" && File.ReadAllText(Path.Combine(mg, "sub", "deep.sav")) == "deep", "the folder's files, with their subfolders");
            Ok(File.ReadAllText(Path.Combine(outDir, "MossEcho", "settings.ini")) == "volume=3", "a single-file save place goes in a folder named after its folder");
            var regDir = Directory.GetDirectories(outDir).FirstOrDefault(d => Path.GetFileName(d).StartsWith("Registry"));
            Ok(regDir != null && File.Exists(Path.Combine(regDir, Saves.RegFile)), "a registry export is written as its .reg file (never imported)");
            Ok(File.ReadAllText(Path.Combine(save, "slot1.sav")) == "changed since", "your saves aren't touched");
            Ok(File.ReadAllText(Path.Combine(target, "keep me.txt")) == "mine", "the folder's own files stay");
            var origins = File.ReadAllText(Path.Combine(outDir, Backups.OriginsFile));
            Ok(origins.Contains(save) && origins.Contains(cfg) && origins.Contains("Boss down"), "\"Where these came from.txt\" lists each place (and the version's name)");
            var when = File.GetLastWriteTime(Path.Combine(mg, "sub", "deep.sav"));
            Ok(Math.Abs((when - File.GetLastWriteTime(Path.Combine(save, "sub", "deep.sav"))).TotalSeconds) < 3, "files keep their save times");
            int f2; var out2 = Backups.RestoreTo(b, target, out f2);
            Ok(out2 != outDir && Path.GetFileName(out2) == "Moss Echo 2026-05-06 0708 (2)" && f2 == 4, "a second time gets its own folder - nothing is overwritten");
            bool threw = false; try { int f3; Backups.RestoreTo(b, Path.Combine(Dir, "not there"), out f3); } catch (IOException) { threw = true; }
            Ok(threw, "a folder that isn't there is refused");
        }

        static void RestoreToUnsafe()
        {
            // a hand-made zip that tries to write outside the new folder
            var dir = Path.Combine(Dir, "vault-unsafe", "Bad"); Directory.CreateDirectory(dir);
            var zip = Path.Combine(dir, "2026-01-01 00.00.00.zip");
            var info = new BackupInfo { Game = "Bad", Created = new DateTime(2026, 1, 1).ToString("o"), Reason = "test", Roots = new List<string> { @"C:\Nowhere\Bad" }, IsFile = new List<bool> { false } };
            using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                foreach (var n in new[] { "0/../../escaped.txt", "0/..\\..\\escaped2.txt", "0/C:/escaped3.txt", "0/ok.txt", "7/wrong-root.txt", "nofolder.txt" })
                    using (var w = new StreamWriter(z.CreateEntry(n).Open())) w.Write("x");
                using (var s = z.CreateEntry("vault.json").Open()) new DataContractJsonSerializer(typeof(BackupInfo)).WriteObject(s, info);
            }
            var target = Path.Combine(Dir, "unsafe-target"); Directory.CreateDirectory(target);
            int files; var outDir = Backups.RestoreTo(Backups.Read(zip), target, out files);
            var all = Directory.GetFiles(Dir, "escaped*", SearchOption.AllDirectories);
            Ok(all.Length == 0, "entries with .. or a drive never land anywhere");
            Ok(files == 1 && File.Exists(Path.Combine(outDir, "Bad", "ok.txt")), "the safe entry is written, the rest skipped");
        }

        static void VersionsTests()
        {
            var root = Path.Combine(Dir, "vault-versions"); var g = new Game { Id = "vaultgame:v", Name = "Star Crown", Source = "custom" };
            var save = Path.Combine(Saves.Home, "Saves", "StarCrown"); Mk(Path.Combine(save, "a.sav"), "a");
            var b1 = Backup(root, g, Roots(save), "daily", new DateTime(2026, 6, 1, 8, 0, 0));
            var b2 = Backup(root, g, Roots(save), "Star Crown closed", new DateTime(2026, 6, 2, 8, 0, 0));
            Backups.SetNote(b2.File, "Before the dragon"); Backups.SetPin(b1.File, true);
            var d = Backups.VersionsData(g.Name, Backups.List(root, g), f => f == b1.File ? "ok" : null);
            var json = Link.Json(d);
            var back = (Dictionary<string, object>)new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(json);
            var vl = ((object[])back["versions"]).Cast<Dictionary<string, object>>().ToList();
            Ok((string)back["game"] == "Star Crown" && vl.Count == 2, "versions: the game and both versions");
            Ok((string)vl[0]["when"] == "2026-06-02T08:00:00" && (string)vl[0]["note"] == "Before the dragon" && (bool)vl[0]["pinned"] == false && vl[0]["check"] == null, "newest first, with its name");
            Ok((string)vl[1]["reason"] == "daily" && (bool)vl[1]["pinned"] && vl[1]["note"] == null && (string)vl[1]["check"] == "ok", "pinned, no name, its last check");
            Ok(vl.All(v => v.ContainsKey("file") && v.ContainsKey("bytes")), "every version has its file name and size");
        }

        static void ExistingBasics()
        {
            var root = Path.Combine(Dir, "vault-basics"); var g = new Game { Id = "vaultgame:b", Name = "Rift Hollow", Source = "custom" };
            var save = Path.Combine(Saves.Home, "Saves", "Rift"); Mk(Path.Combine(save, "s.sav"), "first");
            var b = Backup(root, g, Roots(save), "you asked", new DateTime(2026, 7, 1, 8, 0, 0));
            File.WriteAllText(Path.Combine(save, "s.sav"), "second"); Mk(Path.Combine(save, "new.sav"), "new");
            var n = Backups.Restore(b);
            Ok(n == 1 && File.ReadAllText(Path.Combine(save, "s.sav")) == "first" && File.Exists(Path.Combine(save, "new.sav")), "restore puts the version back and never deletes newer files");
            Backup(root, g, Roots(save), "daily", new DateTime(2026, 7, 2, 8, 0, 0)); Backup(root, g, Roots(save), "daily", new DateTime(2026, 7, 3, 8, 0, 0));
            Backups.SetPin(b.File, true); Backups.Prune(root, g, 1);
            var left = Backups.List(root, g);
            Ok(left.Count == 2 && left.Any(x => x.File == b.File && x.Pinned), "pruning keeps the newest and the pinned one");
            var s = new VaultSettings(); CustomGame c;
            Ok(CustomGame.Save(s, null, "Rift Hollow", new[] { save }, null, new string[0], out c) == null && s.Custom.Count == 1, "adding a game still works");
        }

        // the real main window in test / snapshot mode (no tray, no pipe, no timers), with 400 made-up games
        static void WindowFind()
        {
            var td = Path.Combine(Dir, "window"); Environment.SetEnvironmentVariable("HALLOW_FAMILY_TEST", td);
            try
            {
                Fake(td, 400);
                Snap.On = true; VaultSettings.Frozen = true;
                var app = Application.Current ?? new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                Accent.Apply(app, Accent.Want(true), false);
                var sw = Stopwatch.StartNew(); var w = new VaultWindow(true); sw.Stop();
                Ok(sw.ElapsedMilliseconds < 6000, "the window with 400 made-up games (and a full Saved Games folder) opens in " + sw.ElapsedMilliseconds + " ms (1.17.3: ~14 s)");
                // the scan cache finds exactly what a fresh look finds
                var s0 = VaultSettings.Load(); var some = s0.Custom.Take(40).ToList();
                Func<List<string>> look = () => some.SelectMany(c => Saves.Find(c.ToGame(), null, c.Folders).Select(r => c.Id + "|" + r.Kind + "|" + r.Path)).ToList();
                var fresh = look(); Saves.BeginScan(); List<string> cached; try { cached = look(); } finally { Saves.EndScan(); }
                Ok(fresh.Count >= 40 && fresh.SequenceEqual(cached), "a scan finds the same save places as looking one game at a time (" + fresh.Count + ")");
                var extra = Path.Combine(Saves.Home, "Saved Games", "Ember Road 0 Extra"); Directory.CreateDirectory(extra);
                Ok(Saves.CommonPlaces(new[] { Library.Norm("Ember Road 0 Extra") }, false).Any(x => x.Item1 == extra), "outside a scan, a new folder is seen straight away");
                var t = typeof(VaultWindow); var bf = BindingFlags.NonPublic | BindingFlags.Instance;
                var box = (TextBox)t.GetField("findBox", bf).GetValue(w);
                var rows = (System.Collections.IList)t.GetField("rowInfo", bf).GetValue(w);
                Func<int> visible = () => rows.Cast<object>().Count(r => ((Border)r.GetType().GetProperty("Item2").GetValue(r, null)).Visibility == Visibility.Visible);
                Ok(rows.Count == 401, "every game has a card (400 + Hallow apps): " + rows.Count);
                Ok(visible() == 401, "all shown at first");
                sw.Restart(); foreach (var q in new[] { "e", "em", "emb", "embe", "ember" }) box.Text = q; sw.Stop();
                var emberCount = visible();
                Ok(emberCount > 0 && emberCount < 401, "typing \"ember\" shows only matching games (" + emberCount + ")");
                Ok(sw.ElapsedMilliseconds < 1500, "typing 5 keys over 400 cards takes " + sw.ElapsedMilliseconds + " ms (under 1.5 s)");
                box.Text = "zzz nothing";
                var empty = (StackPanel)t.GetField("emptyState", bf).GetValue(w);
                var emptyText = (TextBlock)t.GetField("emptyText", bf).GetValue(w);
                Ok(visible() == 0 && empty.Visibility == Visibility.Visible && emptyText.Text.Contains("zzz nothing"), "nothing found: the empty state says what was searched");
                var esc = t.GetMethod("EscapePressed", bf);
                Ok((bool)esc.Invoke(w, null) && box.Text == "" && visible() == 401, "Esc clears the search");
                var setPill = t.GetMethod("SetPill", bf);
                setPill.Invoke(w, new object[] { GameFilter.Off }); Ok(visible() == 3, "Turned off: the 3 made-up games that are off");
                setPill.Invoke(w, new object[] { GameFilter.Attention }); Ok(visible() == 2, "Needs a look: the failed one and the alarmed one");
                setPill.Invoke(w, new object[] { GameFilter.NotYet }); Ok(visible() == 400 - 10 - 3, "Not backed up yet: every game with saves and no backup");
                var pills = (System.Collections.IDictionary)t.GetField("pills", bf).GetValue(w);
                Ok(((string)((ToggleButton)pills[GameFilter.Attention]).Content).EndsWith("2"), "the pill shows its count");
                box.Text = "lantern"; var both = visible();
                Ok(both > 0 && both < 387, "the search and the pill work together (" + both + ")");
                box.Text = "";
                Ok((bool)esc.Invoke(w, null) && visible() == 401, "Esc with no search goes back to All");
                Ok(!(bool)esc.Invoke(w, null), "Esc with nothing to do is left alone");
                var gear = (ToggleButton)t.GetField("gearBtn", bf).GetValue(w);
                // 1.21, the Graphite look: neutral greys, a plain name in the text colour, and the header's tools fit at the smallest window
                Snap.Save(w, Path.Combine(td, "smallest.png"), w.MinWidth, w.MinHeight);
                var greys = new[] { "Bg", "Panel", "PanelHi", "Line", "Text", "Muted" }.Select(k => ((SolidColorBrush)w.FindResource(k)).Color).ToList();
                Ok(greys.All(x => x.G >= x.R && Math.Max(x.G, x.B) - x.R <= 20), "1.21: the greys are neutral, no purple tint");
                var name = FindAll<TextBlock>(w.Content as DependencyObject).FirstOrDefault(x => x.Text == "Hallow Vault");
                Ok(name != null && ((SolidColorBrush)name.Foreground).Color == ((SolidColorBrush)w.FindResource("Text")).Color, "1.21: the header has the app's name in the text colour");
                var headEl = (FrameworkElement)((FrameworkElement)gear.Parent).Parent; var tools = ((Panel)gear.Parent).Children.OfType<ButtonBase>().Where(x => x.Visibility == Visibility.Visible).ToList();
                var firstX = tools[0].TranslatePoint(new Point(0, 0), headEl).X; var lastX = gear.TranslatePoint(new Point(gear.ActualWidth, 0), headEl).X; var nameEnd = name.TranslatePoint(new Point(name.ActualWidth, 0), headEl).X;
                Ok(tools.Count == 4 && gear.ActualWidth > 20 && firstX > nameEnd && lastX <= headEl.ActualWidth + 0.5, "1.21: add, back up, more and settings fit beside the name at the smallest window (" + tools.Count + ", " + nameEnd + " < " + firstX + ")");
                t.GetMethod("DoShortcut", bf).Invoke(w, new object[] { "settings" }); Ok(gear.IsChecked == true, "Ctrl+, opens Settings");
                Ok((bool)esc.Invoke(w, null) && gear.IsChecked == false, "Esc closes Settings");
                t.GetMethod("DoShortcut", bf).Invoke(w, new object[] { "settings" }); t.GetMethod("DoShortcut", bf).Invoke(w, new object[] { "find" });
                Ok(gear.IsChecked == false, "Ctrl+F closes Settings to show the search");
                // the restore window: the version search appears with more than 6 versions, and finds named ones
                var games = (List<Game>)t.GetField("games", bf).GetValue(w);
                var many = games.First(x => x.Name == "Ember Road 0");
                var rw = (Window)t.GetMethod("BuildRestore", bf).Invoke(w, new object[] { many });
                var vf = FindAll<TextBox>(rw.Content as DependencyObject).FirstOrDefault(x => x.Style == (Style)w.FindResource("Search"));
                Ok(vf != null, "Restore has a version search with more than 6 versions");
                var cards = FindAll<Border>(rw.Content as DependencyObject).Where(x => x.Tag is BackupInfo).ToList();
                Ok(cards.Count == 8, "Restore shows all 8 versions");
                vf.Text = "boss"; Ok(cards.Count(x => x.Visibility == Visibility.Visible) == 1, "searching \"boss\" finds the named version");
                vf.Text = "pinned"; Ok(cards.Count(x => x.Visibility == Visibility.Visible) == 1, "searching \"pinned\" finds the pinned one");
                vf.Text = "daily"; Ok(cards.Count(x => x.Visibility == Visibility.Visible) == 7, "searching a reason (daily)");
                rw.Close(); w.Close();
            }
            finally { Environment.SetEnvironmentVariable("HALLOW_FAMILY_TEST", Dir); Saves.Home = Path.Combine(Dir, "profile"); Snap.On = false; VaultSettings.Frozen = false; }
        }
        static List<T> FindAll<T>(DependencyObject o) where T : class
        {
            var res = new List<T>(); if (o == null) return res; var t = o as T; if (t != null) res.Add(t);
            foreach (var c in LogicalTreeHelper.GetChildren(o)) res.AddRange(FindAll<T>(c as DependencyObject));
            return res;
        }

        // ---------------------------------------------------------------- made-up test folders
        // `count` made-up games you "added" (no launchers), each with a save folder in a fake profile. Game 0 has 8 versions (one named
        // "Before the final boss", one pinned); games 1-9 one backup each; the last 3 are turned off; one's last backup failed and one has
        // a save alarm. Everything is inside `td`.
        static void Fake(string td, int count)
        {
            Environment.SetEnvironmentVariable("HALLOW_FAMILY_TEST", td);
            var prof = Path.Combine(td, "profile"); Saves.Home = prof;
            var s = new VaultSettings();
            var parts = new[] { "Ember Road", "Lantern Tide", "Iron Sky", "Hollow Star", "Moss Echo", "Rift Crown", "Tide Lantern", "Echo Moss" };
            for (int i = 0; i < count; i++)
            {
                var name = parts[i % parts.Length] + " " + i;
                var folder = Path.Combine(prof, "Saved Games", Backups.SafeName(name)); Mk(Path.Combine(folder, "save1.sav"), "made-up save " + i + new string('x', i % 50));
                CustomGame c; var problem = CustomGame.Save(s, null, name, new[] { folder }, null, new string[0], out c);
                if (problem != null) throw new Exception(problem);
                c.Id = "vaultgame:test" + i;
            }
            var root = Backups.DefaultRoot();
            Func<int, Game> gm = i => s.Custom[i].ToGame();
            Func<int, List<SaveRoot>> rs = i => Roots(s.Custom[i].Folders[0]);
            var start = DateTime.Now.Date.AddDays(-9).AddHours(9);
            var reasons = new[] { "daily", "daily", "daily", "Ember Road 0 closed", "daily", "daily", "daily", "daily" };
            for (int v = 0; v < 8; v++)
            {
                var b = Backup(root, gm(0), rs(0), v == 3 ? "you asked" : "daily", start.AddDays(v).AddMinutes(v * 7));
                if (v == 3) Backups.SetNote(b.File, "Before the final boss");
                if (v == 1) Backups.SetPin(b.File, true);
                if (v == 6) Backups.SetNote(b.File, "Lighthouse done, 100% map");
            }
            for (int i = 1; i < 10; i++) Backup(root, gm(i), rs(i), "daily", start.AddDays(8).AddMinutes(i));
            for (int i = count - 3; i < count; i++) s.Off.Add(s.Custom[i].Id);
            s.Results[s.Custom[1].Id] = "failed|" + DateTime.Now.AddHours(-3).ToString("o") + "|the save folder couldn't be read";
            s.Alarms[s.Custom[2].Id] = start.ToString("o") + "\nthe saves shrank from 40 KB to 2 KB";
            s.Save();
        }

        // tests\VaultTests.exe --prep <dir>: a made-up test folder for snapshots (12 games, the same mix as above)
        static void Prep(string dir)
        {
            if (Directory.Exists(dir) && Directory.EnumerateFileSystemEntries(dir).Any()) { Console.WriteLine("Pick an empty or new folder."); return; }
            Directory.CreateDirectory(dir);
            Fake(dir, 12); PrepFamily(dir);
            Console.WriteLine("Made-up test folder ready: " + dir);
        }
    }
}
