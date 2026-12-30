// Hallow Vault tests (v1.20): the search in the Backup log and Check backups, and restoring another PC's family backup onto this one.
// Made-up "Hallow apps", "encrypted" files and PCs in the scratch folder only. Which apps run is always faked - no real app is looked at.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace HallowVault.Tests
{
    public static partial class Run
    {
        // ================================================================ search
        static void ListFilterTests()
        {
            Func<string, string[], bool> log = (q, l) => GameFilter.Matches(GameFilter.Words(q), l[1], ListFilter.LogTexts(l));
            var line = new[] { "2026-12-29 14:05:09", "The Witcher 3", "backed up 4 files (daily)" };
            Ok(log("", line) && log("witcher3", line) && log("WITCHER", line), "log search: the game's name, same rules as the games search");
            Ok(log("daily", line) && log("backed witcher", line), "log search: what happened, every word in any order");
            Ok(log("29 december", line) && log("2026-12-29", line) && log("14:05", line) && log("tuesday", line), "log search: the date and time");
            Ok(!log("failed", line) && !log("witcher failed", line), "log search: every word must match");
            Ok(ListFilter.LogTexts(new[] { "not a time", "x", "y" })[2] == null && log("y", new[] { "", "x", "y" }) && ListFilter.LogTexts(new string[0]).Length == 3, "log search: a broken line is fine");
            var bad = new FolderCheck { Name = "Iron Sky", Level = 2 }; bad.Zips.Add(new ZipCheck { File = @"C:\v\Iron Sky\2026-12-01 08.30.00.zip", Level = 2, Note = "won't open" }); bad.Zips.Add(new ZipCheck { File = @"C:\v\Iron Sky\2026-12-02 08.30.00.zip", Level = 0 });
            var fine = new FolderCheck { Name = "Ember Road", Level = 0 }; fine.Zips.Add(new ZipCheck { File = @"C:\v\Ember Road\2026-12-02 08.30.00.zip", Level = 0 });
            Func<string, FolderCheck, bool> chk = (q, f) => GameFilter.Matches(GameFilter.Words(q), f.Name, ListFilter.CheckTexts(f));
            Ok(chk("damaged", bad) && !chk("damaged", fine) && chk("fine", fine) && !chk("fine", bad), "check search: the result");
            Ok(chk("iron", bad) && chk("open", bad) && chk("1 dec", bad) && !chk("sep", bad), "check search: name, what's wrong, the listed backup's date");
            Ok(ListFilter.ZipLabel(@"C:\v\odd name.zip") == "odd name.zip", "a zip that isn't named by date keeps its name");
        }
        static void WindowLists()
        {
            var td = Path.Combine(Dir, "window-lists"); Environment.SetEnvironmentVariable("HALLOW_FAMILY_TEST", td);
            try
            {
                Fake(td, 12); FakeLog(700);
                Snap.On = true; VaultSettings.Frozen = true;
                if (Application.Current == null) new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                Accent.Apply(Application.Current, Accent.Want(true), false);
                var w = new VaultWindow(true); var t = typeof(VaultWindow); var bf = BindingFlags.NonPublic | BindingFlags.Instance;
                var lw = (Window)t.GetMethod("BuildLog", bf).Invoke(w, new object[] { w });
                Func<Window, TextBox> box = x => FindAll<TextBox>(x.Content as DependencyObject).First(b => b.Style == (Style)w.FindResource("Search"));
                Func<int> rows = () => FindAll<DockPanel>(lw.Content as DependencyObject).Count(d => d.Tag is string[]);
                Func<Window, string, bool> says = (x, s) => FindAll<TextBlock>(x.Content as DependencyObject).Any(b => b.Text.Contains(s) && (!(b.Parent is StackPanel) || ((StackPanel)b.Parent).Visibility == Visibility.Visible));
                Ok(rows() == 300 && says(lw, "700 entries") && says(lw, "newest 300"), "the log lists the newest 300 and says there are more");
                box(lw).Text = "the very first"; Ok(rows() == 1 && says(lw, "1 of 700 shown"), "a search looks through the whole log, not only the rows listed");
                box(lw).Text = "zzz"; Ok(rows() == 0 && says(lw, "No entries match"), "nothing found: says so");
                box(lw).Text = ""; Ok(rows() == 300 && !says(lw, "No entries match"), "clearing the search brings the list back"); lw.Close();
                t.GetMethod("ApplyCheck", bf).Invoke(w, new object[] { null, Checker.All(Backups.DefaultRoot(), new Dictionary<string, string>()) });
                var cw = (Window)t.GetMethod("BuildCheck", bf).Invoke(w, new object[] { w });
                Func<int> games = () => FindAll<DockPanel>(cw.Content as DependencyObject).Count(d => d.Tag is FolderCheck); var all = games();
                Ok(all == 10, "Check backups lists all 10 games");
                box(cw).Text = "ember"; var some = games(); Ok(some > 0 && some < all && says(cw, some + " of " + all + " shown"), "searching shows only matching games (" + some + ")");
                box(cw).Text = "zzz"; Ok(games() == 0 && says(cw, "No games match"), "Check backups: nothing found says so");
                box(cw).Text = "ember"; t.GetMethod("RefreshCheckWindow", bf).Invoke(w, null); Ok(games() == some && box(cw).Text == "ember", "a refresh keeps the search"); cw.Close(); w.Close();
            }
            finally { Environment.SetEnvironmentVariable("HALLOW_FAMILY_TEST", Dir); Saves.Home = Path.Combine(Dir, "profile"); Snap.On = false; VaultSettings.Frozen = false; }
        }
        // made-up log lines, oldest first
        static void FakeLog(int n)
        {
            var who = new[] { "Ember Road 0", "Lantern Tide 1", "Iron Sky 2", "Hallow family", "Moss Echo 4" };
            var what = new[] { "backed up 3 files (daily)", "skipped: nothing changed (daily)", "failed: the save folder couldn't be read", "copied to E:\\Backups", "refused: the saves shrank from 40 KB to 2 KB", "backed up 12 files (Moss Echo 4 closed)" };
            var at = new DateTime(2026, 12, 28, 21, 40, 0).AddMinutes(-97 * n); var o = new List<string> { at.ToString("yyyy-MM-dd HH:mm:ss") + "\tEmber Road 0\tbacked up 3 files (the very first)" };
            for (int i = 1; i < n; i++) o.Add(at.AddMinutes(97 * i).ToString("yyyy-MM-dd HH:mm:ss") + "\t" + who[i % who.Length] + "\t" + what[i % what.Length]);
            Mk(Log.File, string.Join("\r\n", o) + "\r\n");
        }

        // ================================================================ another PC's family backup
        const string KeysFile = "Hallow Keys backup 2026-12-20 0900.hkbackup";
        // a made-up old PC's version in <dir>\dest and a made-up new PC (its profile is Family.Home afterwards). Returns the zip.
        static string OldPc(string dir)
        {
            var old = Path.Combine(dir, "old"); var r = Path.Combine(old, @"AppData\Roaming"); var l = Path.Combine(old, @"AppData\Local");
            Mk(Path.Combine(r, @"Hallow\theme.json"), "{\"accent\":\"#22C55E\"}"); Mk(Path.Combine(r, @"HallowHub\hub.json"), "old hub"); Mk(Path.Combine(r, @"HallowHub\lists\games.json"), "old games");
            Mk(Path.Combine(r, @"HallowMixer\mixer.json"), "old mixer"); Mk(Path.Combine(l, @"HallowClips\settings.json"), "old clips"); Mk(Path.Combine(r, @"HallowVault\vault.json"), "old vault");
            Mk(Path.Combine(r, @"HallowKeys\device-id.txt"), "old-device"); Mk(Path.Combine(r, @"HallowKeys\settings.json"), "{\"AutoBackupFolder\":\"" + Path.Combine(dir, "old-keys").Replace("\\", "\\\\") + "\"}");
            Mk(Path.Combine(dir, "old-keys", KeysFile), "made-up sealed bytes A"); Mk(Path.Combine(dir, "old-keys", "Hallow Keys backup 2026-12-21 0900.hkbackup"), "made-up sealed bytes B");
            Mk(Path.Combine(r, @"HallowAuthenticator\backups\backup-1.hallowauth"), "made-up sealed bytes C");
            foreach (var f in Directory.GetFiles(old, "*", SearchOption.AllDirectories)) File.SetLastWriteTime(f, new DateTime(2026, 12, 20, 9, 0, 0));
            var zip = Path.Combine(dir, "dest", Family.Folder, "OLD-PC", Family.VersionName(new DateTime(2026, 12, 21, 18, 30, 0)));
            var pc = Family.PcName; Family.Home = old; Family.PcName = "OLD-PC";
            try { Family.MakeZip(Family.Collect(false, null), zip, null); } finally { Family.PcName = pc; }
            NewPc(dir, "new"); return zip;
        }
        // this PC: Hub and Keys are used already, the rest isn't
        static void NewPc(string dir, string name)
        {
            var home = Path.Combine(dir, name); var r = Path.Combine(home, @"AppData\Roaming"); Family.Home = home; Directory.CreateDirectory(Path.Combine(home, @"AppData\Local"));
            Mk(Path.Combine(r, @"HallowHub\hub.json"), "new hub"); Mk(Path.Combine(r, @"HallowHub\mine.json"), "only here"); Mk(Path.Combine(r, @"Hallow\theme.json"), "{\"accent\":\"#22C55E\"}");
            Mk(Path.Combine(r, @"HallowKeys\device-id.txt"), "new-device"); Mk(Path.Combine(r, @"HallowKeys\settings.json"), "{\"AutoBackupFolder\":\"" + Path.Combine(dir, name + "-keys").Replace("\\", "\\\\") + "\"}");
            Mk(Path.Combine(dir, name + "-keys", KeysFile), "made-up sealed bytes HERE");
        }
        static List<string> AllKeys(string zip) { return Family.Groups(Family.ReadManifest(zip)).Select(g => g.Key).ToList(); }
        // every file under the made-up PC and its Keys folder, with its bytes: to prove nothing changed
        static string State(params string[] dirs)
        {
            return string.Join("\n", dirs.Where(Directory.Exists).SelectMany(d => Directory.GetFiles(d, "*", SearchOption.AllDirectories)).OrderBy(x => x, StringComparer.Ordinal).Select(f => f + "=" + File.ReadAllText(f)));
        }
        static void WithMove(string name, Action<string, string, string> test)   // (folder, zip, safety root)
        {
            var home = Family.Home; var run = FamilyMove.IsRunning; var pc = Family.PcName;
            try { Family.PcName = "NEW-PC"; FamilyMove.IsRunning = a => false; var d = Path.Combine(Dir, "move-" + name); test(d, OldPc(d), Path.Combine(d, "safety")); }
            finally { Family.Home = home; FamilyMove.IsRunning = run; Family.PcName = pc; FamilyMove.BeforeWrite = null; }
        }

        static void MovePlan()
        {
            WithMove("plan", (d, zip, safety) =>
            {
                var before = State(Path.Combine(d, "new"), Path.Combine(d, "new-keys")); var r = Path.Combine(d, @"new\AppData\Roaming");
                var p = FamilyMove.Make(zip, AllKeys(zip)); Func<string, FamilyMove.PlanFile> of = e => p.Files.Single(f => f.Item.Entry == e);
                Ok(p.Problem == null && p.Pc == "OLD-PC" && p.When == new DateTime(2026, 12, 21, 18, 30, 0), "the plan knows the PC and the date");
                Ok(of("roaming/HallowMixer/mixer.json").Do == "new" && of("roaming/HallowMixer/mixer.json").To == Path.Combine(r, @"HallowMixer\mixer.json"), "%APPDATA% is this PC's");
                Ok(of("local/HallowClips/settings.json").To == Path.Combine(d, @"new\AppData\Local\HallowClips\settings.json"), "%LOCALAPPDATA% is this PC's");
                Ok(of("roaming/HallowHub/hub.json").Do == "replace" && of("roaming/HallowHub/hub.json").HereNewer, "a different file here is shown as replaced (and that it's newer)");
                Ok(of("roaming/Hallow/theme.json").Do == "same", "an identical file isn't written");
                Ok(of("keys/Hallow Keys backup 2026-12-21 0900.hkbackup").To == Path.Combine(d, "new-keys", "Hallow Keys backup 2026-12-21 0900.hkbackup"), "Keys' backups go to this PC's Keys backup folder");
                var k = of("keys/" + KeysFile); Ok(k.Do == "beside" && Path.GetFileName(k.To) == "Hallow Keys backup 2026-12-20 0900 (from OLD-PC).hkbackup", "a Keys backup with a taken name goes beside it");
                Ok(of("roaming/HallowKeys/settings.json").Do == "out" && of("roaming/HallowKeys/device-id.txt").Do == "out", "the other PC's Keys settings and device id stay out");
                Ok(of("roaming/HallowVault/vault.json").Do == "out", "Vault's own settings stay out");
                Ok(State(Path.Combine(d, "new"), Path.Combine(d, "new-keys")) == before && !Directory.Exists(safety), "making the plan writes nothing");
                Ok(FamilyMove.Make(zip, new[] { "settings:Mixer" }).Files.Count == 1, "only the ticked apps are in it");
                Ok(p.Apps.SequenceEqual(new[] { "Clips", "Hub", "Keys", "Mixer", "Remote" }), "the matching apps: " + string.Join(", ", p.Apps));
                var junk = Mk(Path.Combine(d, "dest", Family.Folder, "OLD-PC", "Hallow family 2026-01-01 000000.zip"), "not a zip");
                Ok(FamilyMove.Make(junk, AllKeys(zip)).Problem != null && FamilyMove.Make(Path.Combine(d, "nope.zip"), null).Problem != null, "a broken or missing zip is a problem, not a crash");
            });
        }
        static void MoveApply()
        {
            WithMove("apply", (d, zip, safety) =>
            {
                var r = Path.Combine(d, @"new\AppData\Roaming"); var p = FamilyMove.Make(zip, AllKeys(zip)); var res = FamilyMove.Apply(p, safety);
                Ok(res.Ok && res.Written == p.Writes && res.Written == 7, "everything on the list is written (" + res.Written + ")" + res.Refused);
                Ok(File.ReadAllText(Path.Combine(r, @"HallowHub\hub.json")) == "old hub" && File.ReadAllText(Path.Combine(r, @"HallowHub\lists\games.json")) == "old games", "settings are the other PC's now");
                Ok(File.ReadAllText(Path.Combine(r, @"HallowHub\mine.json")) == "only here", "a file only this PC has stays");
                Ok(res.Kept == 1 && File.ReadAllText(Path.Combine(res.SafetyDir, @"before\roaming\HallowHub\hub.json")) == "new hub", "the replaced file is in the safety folder");
                Ok(File.ReadAllText(Path.Combine(d, "new-keys", KeysFile)) == "made-up sealed bytes HERE" && File.ReadAllText(Path.Combine(d, "new-keys", "Hallow Keys backup 2026-12-20 0900 (from OLD-PC).hkbackup")) == "made-up sealed bytes A", "Keys: this PC's own backup is untouched, the other one is beside it, byte for byte");
                Ok(File.ReadAllText(Path.Combine(r, @"HallowKeys\device-id.txt")) == "new-device", "this PC's Keys device id stays");
                Ok(File.GetLastWriteTime(Path.Combine(r, @"HallowMixer\mixer.json")) == new DateTime(2026, 12, 20, 9, 0, 0), "files keep their times (so old Keys backups don't look new)");
                Ok(!Directory.GetFiles(d, "*.restoring.tmp", SearchOption.AllDirectories).Any() && FamilyMove.Unfinished(safety).Count == 0, "no half-written files, nothing unfinished");
                Ok(!File.ReadAllText(Path.Combine(res.SafetyDir, FamilyMove.JournalName)).Contains("sealed"), "the notes hold no file contents");
                var p2 = FamilyMove.Make(zip, AllKeys(zip)); Ok(p2.Writes == 0 && FamilyMove.Apply(p2, safety).Refused != null, "a second time there is nothing left to write");
            });
        }
        static void MoveRefuses()
        {
            WithMove("refuse", (d, zip, safety) =>
            {
                var dirs = new[] { Path.Combine(d, "new"), Path.Combine(d, "new-keys") }; var before = State(dirs); var p = FamilyMove.Make(zip, AllKeys(zip));
                FamilyMove.IsRunning = a => a == "Mixer" || a == "Keys"; var res = FamilyMove.Apply(p, safety);
                Ok(!res.Ok && res.Refused.Contains("Hallow Keys and Hallow Mixer") && State(dirs) == before, "running apps are named and nothing is written: " + res.Refused);
                Ok(FamilyMove.Make(zip, new[] { "settings:Hub" }).Running().Count == 0, "an app that isn't ticked doesn't matter");
                FamilyMove.IsRunning = a => false;
                var hub = Path.Combine(d, @"new\AppData\Roaming\HallowHub\hub.json"); File.WriteAllText(hub, "edited after the list"); before = State(dirs); res = FamilyMove.Apply(p, safety);
                Ok(!res.Ok && res.Refused.Contains("changed since") && State(dirs) == before, "a file changed since the list: refused, nothing written");
                p = FamilyMove.Make(zip, AllKeys(zip)); Mk(Path.Combine(d, @"new\AppData\Roaming\HallowMixer\mixer.json"), "appeared"); before = State(dirs); res = FamilyMove.Apply(p, safety);
                Ok(!res.Ok && State(dirs) == before, "a file that appeared since the list is never overwritten silently");
                // an app started, or a file changed, half-way: everything goes back
                p = FamilyMove.Make(zip, AllKeys(zip)); FamilyMove.BeforeWrite = i => { if (i == 3) throw new IOException("the drive went away"); }; res = FamilyMove.Apply(p, safety);
                Ok(!res.Ok && res.Refused.Contains("back as it was") && State(dirs) == before, "a write that fails half-way: everything is back as it was");
                int asked = 0; var count = p.Apps.Count; FamilyMove.BeforeWrite = null; FamilyMove.IsRunning = a => ++asked > count + 1; res = FamilyMove.Apply(p, safety);
                Ok(!res.Ok && res.Refused.Contains("started meanwhile") && State(dirs) == before, "an app started half-way: stopped and put back"); FamilyMove.IsRunning = a => false;
                // this PC's file is locked by something
                using (new FileStream(hub, FileMode.Open, FileAccess.Read, FileShare.Read)) res = FamilyMove.Apply(FamilyMove.Make(zip, AllKeys(zip)), safety);
                Ok(!res.Ok && State(dirs) == before, "a locked file: nothing changes");
                Ok(FamilyMove.Unfinished(safety).Count == 0, "none of these count as unfinished");
                // the old way in (this PC's versions) won't take another PC's
                var old = Family.Restore(zip, AllKeys(zip), safety, null); Ok(old.Files == 0 && old.Notes.Count == 1 && State(dirs) == before, "the restore that asks apps to quit refuses another PC's version");
            });
        }
        static void MoveCutOff()
        {
            WithMove("cut", (d, zip, safety) =>
            {
                var dirs = new[] { Path.Combine(d, "new"), Path.Combine(d, "new-keys") }; var before = State(dirs); var n = FamilyMove.Make(zip, AllKeys(zip)).Writes; var good = 0;
                for (int at = 0; at < n; at++)   // cut off before every single file
                {
                    var stop = at; FamilyMove.BeforeWrite = i => { if (i == stop) throw new FamilyMove.CutOff(); };
                    var cut = false; try { FamilyMove.Apply(FamilyMove.Make(zip, AllKeys(zip)), safety); } catch (FamilyMove.CutOff) { cut = true; }
                    var u = FamilyMove.Unfinished(safety); if (!cut || u.Count != 1) break;
                    if (at > 0 && State(dirs) == before) break;
                    if (FamilyMove.Undo(u[0]).Count == 0 && State(dirs) == before && FamilyMove.Unfinished(safety).Count == 0) good++;
                }
                Ok(good == n, "cut off before any file: found again, and everything can be put back (" + good + " of " + n + ")");
                // cut off, then a file is changed by its app: that one is left alone
                FamilyMove.BeforeWrite = i => { if (i == n - 1) throw new FamilyMove.CutOff(); }; try { FamilyMove.Apply(FamilyMove.Make(zip, AllKeys(zip)), safety); } catch (FamilyMove.CutOff) { }
                var hub = Path.Combine(d, @"new\AppData\Roaming\HallowHub\hub.json"); Ok(File.ReadAllText(hub) == "old hub", "(the replaced file was written before the cut)"); File.WriteAllText(hub, "used since");
                File.WriteAllText(hub + ".restoring.tmp", "half"); var j = FamilyMove.Unfinished(safety)[0]; var left = FamilyMove.Undo(j);
                Ok(left.Count == 1 && left[0].Contains("hub.json") && File.ReadAllText(hub) == "used since" && !File.Exists(hub + ".restoring.tmp"), "putting back leaves a file that was used since, and says so");
                Ok(FamilyMove.Unfinished(safety).Count == 1, "and it stays listed"); FamilyMove.Leave(j); Ok(FamilyMove.Unfinished(safety).Count == 0, "until you leave it as it is");
                // or simply restore again
                FamilyMove.BeforeWrite = null; var res = FamilyMove.Apply(FamilyMove.Make(zip, AllKeys(zip)), safety); Ok(res.Ok && File.ReadAllText(hub) == "old hub", "restoring again finishes the job");
                // notes that were tampered with can't move files elsewhere
                var mine = Mk(Path.Combine(d, "mine.txt"), "mine"); var fake = new FamilyMove.Journal { Dir = Path.Combine(safety, FamilyMove.SafetyFolder, "x"), State = "started" }; Directory.CreateDirectory(fake.Dir);
                fake.Steps.Add(new FamilyMove.Step { To = mine, Item = new FamilyEntry { Entry = "roaming/HallowHub/hub.json", App = "Hub", Kind = "settings", Source = @"%APPDATA%\HallowHub\hub.json", Sha256 = Family.Sha(Encoding.UTF8.GetBytes("mine")) } });
                Ok(FamilyMove.Undo(fake).Count == 1 && File.ReadAllText(mine) == "mine", "putting back only touches places Vault restores to");
            });
        }
        static void MoveUnsafe()
        {
            WithMove("unsafe", (d, good, safety) =>
            {
                Func<string, string, string, string, FamilyEntry> e = (kind, app, entry, source) => new FamilyEntry { Kind = kind, App = app, Entry = entry, Source = source, Bytes = 1, Sha256 = Family.Sha(new[] { (byte)'x' }), Modified = "" };
                Func<string, string, FamilyEntry> hub = (entry, source) => e("settings", "Hub", entry, source); const string A = "%APPDATA%\\";
                var bad = new[] {
                    hub("roaming/HallowHub/../../escaped.json", A + @"HallowHub\..\..\escaped.json"), hub("roaming/HallowHub/..\\..\\escaped.json", A + @"HallowHub\..\..\escaped.json"), hub("roaming/HallowHub/C:/escaped.json", A + @"HallowHub\C:\escaped.json"),
                    hub("roaming/HallowHub/a.json", @"C:\escaped.json"), hub("roaming/HallowHub/b.json", @"%APPDATA%\HallowMixer\b.json"), hub("roaming/HallowHub/a.json:escaped", A + @"HallowHub\a.json:escaped"),
                    hub("roaming/Microsoft/escaped.json", A + @"Microsoft\escaped.json"), hub("roaming/HallowMixer/escaped.json", A + @"HallowMixer\escaped.json"), hub("roaming/escaped.json", A + "escaped.json"), hub("elsewhere/HallowHub/a.json", A + @"HallowHub\a.json"),
                    hub("roaming/HallowHub/CON.json", A + @"HallowHub\CON.json"), hub("roaming/HallowHub/dot.", A + @"HallowHub\dot."), hub("roaming/HallowHub//escaped.json", A + @"HallowHub\\escaped.json"),
                    hub("roaming/HallowHub/run.exe", A + @"HallowHub\run.exe"), hub("roaming/HallowHub/cache/x.json", A + @"HallowHub\cache\x.json"), e("settings", "Keys", "roaming/HallowKeys/main.hkvault", A + @"HallowKeys\main.hkvault"),
                    e("keys", "Keys", "keys/..\\escaped.hkbackup", ""), e("keys", "Keys", "keys/escaped.exe", ""), e("keys", "Keys", "keys/../Hallow Keys backup x.hkbackup", ""), e("authenticator", "Authenticator", "authenticator/other/backup-1.hallowauth", ""), e("authenticator", "Authenticator", "authenticator/backups/escaped.txt", ""),
                    e("clips", "Clips", "clips/escaped.mp4", @"C:\escaped.mp4"), e("odd", "Hub", "roaming/HallowHub/a.json", A + @"HallowHub\a.json"), new FamilyEntry() };
                var wrong = bad.Where(x => { string why; return FamilyMove.Target(x, out why) != null || string.IsNullOrEmpty(why); }).Select(x => x.Entry).ToList();
                Ok(wrong.Count == 0, bad.Length + " unsafe entries all refused, each with a reason " + string.Join(" | ", wrong));
                string w2; Ok(FamilyMove.Target(hub("roaming/HallowHub/fine/a.json", A + @"HallowHub\fine\a.json"), out w2) != null, "a normal entry isn't");
                // the same in a hand-made zip, with one good entry, one damaged and one that claims the wrong size
                var ok = hub("roaming/HallowHub/fine.json", A + @"HallowHub\fine.json"); var dmg = hub("roaming/HallowHub/damaged.json", A + @"HallowHub\damaged.json"); dmg.Sha256 = new string('0', 64);
                var size = hub("roaming/HallowHub/size.json", A + @"HallowHub\size.json"); size.Bytes = 5; var twice = hub("roaming/HallowHub/FINE.json", A + @"HallowHub\FINE.json");
                var man = new FamilyManifest { Pc = "OLD-PC", Items = bad.Take(bad.Length - 1).Concat(new[] { ok, dmg, size, twice }).ToList() };
                var zip = Path.Combine(d, "dest", Family.Folder, "OLD-PC", Family.VersionName(new DateTime(2026, 12, 22, 1, 0, 0)));
                using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
                {
                    foreach (var it in man.Items) using (var s = z.CreateEntry(it.Entry).Open()) s.WriteByte((byte)'x');
                    using (var s = z.CreateEntry(Family.ManifestName).Open()) new DataContractJsonSerializer(typeof(FamilyManifest)).WriteObject(s, man);
                }
                var p = FamilyMove.Make(zip, man.Items.Select(x => x.Kind + ":" + x.App)); Ok(p.Writes == 1 && p.Files.Count(f => f.Do == "out" && f.Why != null) == man.Items.Count - 1, "only the good entry is on the list, the rest are left out with a reason");
                Ok(FamilyMove.Apply(p, safety).Written == 1 && Directory.GetFiles(Dir, "*escaped*", SearchOption.AllDirectories).Length == 0, "and nothing lands anywhere else");
                // the everyday restore (this PC's own versions) refuses them too
                Family.PcName = "OLD-PC"; File.Delete(Path.Combine(d, @"new\AppData\Roaming\HallowHub\fine.json")); var close = Family.CloseApp; Family.CloseApp = a => null;
                try { var r = Family.Restore(zip, man.Items.Select(x => x.Kind + ":" + x.App).Where(k => k != "clips:Clips"), safety, null); Ok(r.Files >= 1 && Directory.GetFiles(Dir, "*escaped*", SearchOption.AllDirectories).Length == 0, "restoring this PC's own version never leaves the apps' folders either"); }
                finally { Family.CloseApp = close; }
                // a junction in the way (made with mklink /J inside the scratch folder)
                Family.PcName = "NEW-PC"; var outside = Path.Combine(d, "outside"); Directory.CreateDirectory(outside); var link = Path.Combine(d, @"new\AppData\Roaming\HallowHub\linked");
                var ps = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c mklink /J \"" + link + "\" \"" + outside + "\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true }); ps.WaitForExit();
                Ok(Directory.Exists(link) && FamilyMove.Target(hub("roaming/HallowHub/linked/a.json", A + @"HallowHub\linked\a.json"), out w2) == null && w2.Contains("link"), "a folder that is a link to somewhere else is refused: " + w2);
                if (Directory.Exists(link)) Directory.Delete(link);
            });
        }
        // the window: the list says what will happen, and the button waits for running apps
        static void MoveWindow()
        {
            WithMove("window", (d, zip, safety) =>
            {
                Environment.SetEnvironmentVariable("HALLOW_FAMILY_TEST", Path.Combine(d, "td")); Snap.On = true; VaultSettings.Frozen = true;
                try
                {
                    var keep = Family.Home; var w = new VaultWindow(true); Family.Home = keep; var bf = BindingFlags.NonPublic | BindingFlags.Instance; var m = typeof(VaultWindow).GetMethod("BuildFamilyMove", bf);
                    var p = FamilyMove.Make(zip, AllKeys(zip)); Func<FamilyMove.Plan> again = () => p; Action<FamilyMove.Plan, FamilyMove.Result> done = (a, b) => { };
                    Func<List<string>, Window> open = run => (Window)m.Invoke(w, new object[] { w, p, run, again, done });
                    Func<Window, Button> go = x => FindAll<Button>(x.Content as DependencyObject).First(b => b.Style == (Style)w.FindResource("Accent"));
                    var mw = open(new List<string>()); Ok(go(mw).IsEnabled && (string)go(mw).Content == "Write 7 files" && FindAll<DockPanel>(mw.Content as DependencyObject).Count(x => x.Tag is FamilyMove.PlanFile) == p.Files.Count, "the window lists every file and says how many it writes"); mw.Close();
                    mw = open(new List<string> { "Hallow Mixer" }); Ok(!go(mw).IsEnabled && FindAll<TextBlock>(mw.Content as DependencyObject).Any(t => t.Text.Contains("Close Hallow Mixer first")), "a running app is named and the button waits"); mw.Close(); w.Close();
                }
                finally { Environment.SetEnvironmentVariable("HALLOW_FAMILY_TEST", Dir); Saves.Home = Path.Combine(Dir, "profile"); Snap.On = false; VaultSettings.Frozen = false; }
            });
        }
        // --prep: a made-up old PC's version and this PC's own at a made-up destination, a long log and one damaged backup
        static void PrepFamily(string dir)
        {
            var pc = Family.PcName; OldPc(dir); var dest = Path.Combine(dir, "dest");
            foreach (var place in new[] { "Roaming", "Local" })   // the made-up new PC becomes the snapshot's profile
                foreach (var f in Directory.GetFiles(Path.Combine(dir, @"new\AppData", place), "*", SearchOption.AllDirectories)) { var to = f.Replace(Path.Combine(dir, "new") + "\\", Path.Combine(dir, "profile") + "\\"); Directory.CreateDirectory(Path.GetDirectoryName(to)); File.Copy(f, to, true); }
            Family.Home = Path.Combine(dir, "profile"); Family.MakeZip(Family.Collect(false, null), Path.Combine(Family.DestDir(dest), Family.VersionName(new DateTime(2026, 12, 28, 9, 0, 0))), null); Family.PcName = pc;
            var s = VaultSettings.Load(); s.Family.On = true; s.Family.Dests.Add(new FamilyDest { Path = dest }); s.Save(); FakeLog(700);
            var zips = Directory.GetFiles(Path.Combine(Backups.DefaultRoot()), "*.zip", SearchOption.AllDirectories).OrderBy(x => x).ToList(); File.WriteAllText(zips[zips.Count - 1], "cut off");
        }
    }
}
