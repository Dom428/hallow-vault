// Hallow Vault 1.20 - restore another PC's family backup onto this one (a new PC). No windows here, so the tests can run all of it.
//   Make    reads a version and lists exactly what would be written where on THIS PC - nothing is written. Settings go under this PC's
//           %APPDATA% / %LOCALAPPDATA%, Hallow Keys' encrypted backups into the folder Keys on this PC backs up to. Entries that would
//           land anywhere else, are damaged, or that a family backup never holds are left out, with the reason.
//   Apply   only what Make listed: refuses when a matching app runs (never closes it) or when anything changed since the list was made;
//           copies every file it will replace into the safety folder first, writes down what it is about to do (restore.json), then
//           writes file by file (a new file beside the old one, then swapped in one step). If a write fails, everything is put back.
//   Unfinished / Undo   a restore cut off half-way (power cut, crash) is found next time, and what was there before can be put back.
// Hallow Keys' and Authenticator's files are only ever bytes here: copied and compared by SHA-256, never opened, shown or logged.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace HallowVault
{
    public static class FamilyMove
    {
        public const string SafetyFolder = "family-restore-safety", JournalName = "restore.json", BeforeFolder = "before", UndoneFolder = "undone";
        const string Part = ".restoring.tmp";   // (.tmp files are never backed up)
        const long MaxOpaque = 256L << 20;

        // tests: which apps run, and a hook called before each file is written (to cut a restore off)
        public static Func<string, bool> IsRunning = DefaultRunning;
        public static Action<int> BeforeWrite;

        // ================================================================ where an entry belongs on this PC
        static readonly Regex Reserved = new Regex(@"^(CON|PRN|AUX|NUL|COM\d|LPT\d|CONIN\$|CONOUT\$)(\..*)?$", RegexOptions.IgnoreCase);
        static bool GoodName(string n)
        {
            return n.Length > 0 && n.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && !n.EndsWith(".") && !n.EndsWith(" ") && !n.StartsWith(" ") && !Reserved.IsMatch(n);   // (also . and ..)
        }
        // null (and why) unless the entry is something a family backup holds and lands inside that app's own folder. The place comes from the
        // entry's name; the path recorded beside it must say the same.
        public static string Target(FamilyEntry it, out string why)
        {
            why = null; string dir;
            var p = (it.Entry ?? "").Split('/');
            if (p.Any(x => !GoodName(x))) { why = "its path isn't a safe one"; return null; }
            if (it.Kind == "settings")
            {
                if (p.Length < 3 || (p[0] != "roaming" && p[0] != "local")) { why = "its place isn't one Vault knows"; return null; }
                var token = p[0] == "roaming" ? "%APPDATA%" : "%LOCALAPPDATA%";
                if (!string.Equals(it.Source, token + "\\" + string.Join("\\", p.Skip(1)), StringComparison.OrdinalIgnoreCase)) { why = "the backup gives two different places for it"; return null; }
                if (!Family.IsApp(p[1]) || !string.Equals(Family.AppOf(p[1]), it.App, StringComparison.OrdinalIgnoreCase)) { why = "it isn't in that Hallow app's own folder"; return null; }
                if (!Family.Holds(p.Skip(1).ToArray())) { why = "it isn't a kind of file the family backup keeps"; return null; }
                dir = Path.Combine(p[0] == "roaming" ? Family.RoamingDir : Family.LocalDir, p[1]);
                p = p.Skip(2).ToArray();
            }
            else if (it.Kind == "keys")
            {
                if (p.Length != 2 || p[0] != "keys" || !Family.IsKeysBackup(p[1])) { why = "it isn't a Hallow Keys backup file"; return null; }
                dir = Family.KeysBackupFolder(); p = new[] { p[1] };
                if (dir.Length < 3 || !(dir[1] == ':' && dir[2] == '\\' || dir.StartsWith("\\\\"))) { why = "Hallow Keys' backup folder on this PC isn't a full path"; return null; }
            }
            else if (it.Kind == "authenticator")
            {
                if (p.Length != 3 || p[0] != "authenticator" || (p[1] != "backups" && p[1] != "autobackups") || !Family.IsAuthBackup(p[2])) { why = "it isn't a Hallow Authenticator backup file"; return null; }
                dir = Family.AuthDir; p = p.Skip(1).ToArray();
            }
            else { why = "Vault doesn't know what it is"; return null; }
            try
            {
                var root = Path.GetFullPath(dir).TrimEnd('\\'); var to = Path.GetFullPath(Path.Combine(root, string.Join("\\", p)));
                if (!to.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase)) { why = "it would land outside " + root; return null; }
                // a link or junction on the way could lead anywhere (Keys' folder is your own pick, so only the file itself is looked at there)
                var at = to; var stop = it.Kind == "keys" ? to : root;
                while (true)
                {
                    if (Linked(at)) { why = at + " is a link to somewhere else"; return null; }
                    if (at.Length <= stop.Length) break;
                    at = Path.GetDirectoryName(at);
                }
                return to;
            }
            catch (PathTooLongException) { why = "its path is too long on this PC"; return null; }
            catch (Exception ex) { why = ex.Message.TrimEnd('.'); return null; }
        }
        static bool Linked(string p)
        {
            try { return (File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0; }
            catch (FileNotFoundException) { return false; } catch (DirectoryNotFoundException) { return false; } catch { return true; }   // can't tell = no
        }
        // made on another PC?
        public static bool OtherPc(FamilyManifest m) { return m != null && !string.IsNullOrEmpty(m.Pc) && !m.Pc.Equals(Family.PcName, StringComparison.OrdinalIgnoreCase); }

        // groups that can't come over from another PC (null = it can)
        public static string Blocked(string kind, string app)
        {
            if (kind == "clips") return "the clips' own folders are on the other PC; copy them from the destination's \"" + Family.ClipsFolder + "\" folder";
            if (kind == "settings" && app.Equals("Vault", StringComparison.OrdinalIgnoreCase)) return "Hallow Vault can't replace its own settings while it runs";
            if (kind == "settings" && app.Equals("Keys", StringComparison.OrdinalIgnoreCase)) return "they name the other PC's backup folder and belong to that PC; Keys keeps this PC's own";
            return null;
        }
        // the app that uses a group's files: it must not run while they are written
        public static string AppFor(string kind, string app) { return kind == "authenticator" ? "Remote" : kind == "settings" && app == "Hallow" ? "Toolkit" : app; }

        // ================================================================ the list of what would be written
        public class PlanFile
        {
            public FamilyEntry Item; public string Group, App, To, Why; public string Here;   // Here: SHA-256 of the file there now (null = none)
            public string Do;                          // new / replace / beside (kept both) / same (nothing to do) / out (left out, see Why)
            public bool HereNewer;
            public bool Writes { get { return Do == "new" || Do == "replace" || Do == "beside"; } }
        }
        public class Plan
        {
            public string Zip, Pc, Problem; public DateTime When; public List<PlanFile> Files = new List<PlanFile>();
            public int Count(string what) { return Files.Count(f => f.Do == what); }
            public int Writes { get { return Files.Count(f => f.Writes); } }
            public List<string> Apps { get { return Files.Where(f => f.Writes).Select(f => f.App).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList(); } }
            // the matching apps that run right now ("Hallow Mixer")
            public List<string> Running() { return Apps.Where(a => IsRunning(a)).Select(a => "Hallow " + a).ToList(); }
        }
        // reads only
        public static Plan Make(string zip, IEnumerable<string> keys)
        {
            var plan = new Plan { Zip = zip, When = Family.WhenOf(zip) ?? DateTime.MinValue, Pc = "" }; var want = new HashSet<string>(keys ?? new string[0]);
            var man = Family.ReadManifest(zip); if (man == null || man.Items == null) { plan.Problem = "That version can't be read."; return plan; }
            plan.Pc = string.IsNullOrEmpty(man.Pc) ? "another PC" : man.Pc;
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (var fs = Open(zip)) using (var z = new ZipArchive(fs, ZipArchiveMode.Read))
                    foreach (var it in man.Items.Where(x => x != null && want.Contains(x.Kind + ":" + x.App)))
                    {
                        var f = new PlanFile { Item = it, Group = Family.Label(it.Kind, it.App), App = AppFor(it.Kind, it.App), Do = "out" }; plan.Files.Add(f);
                        f.Why = Blocked(it.Kind, it.App); if (f.Why != null) continue;
                        f.To = Target(it, out f.Why); if (f.To == null) continue;
                        if (Data(z, it) == null) { f.Why = "it's damaged in this version"; continue; }
                        try { Decide(f, plan.Pc); } catch (Exception ex) { f.Do = "out"; f.Why = "the file there now can't be read (" + ex.Message.TrimEnd('.') + ")"; continue; }
                        if (f.Do != "out" && !used.Add(f.To)) { f.Do = "out"; f.Why = "the backup holds that file twice"; }
                    }
            }
            catch (Exception ex) { plan.Files.Clear(); plan.Problem = "That version can't be read: " + ex.Message.TrimEnd('.') + "."; }
            return plan;
        }
        static void Decide(PlanFile f, string pc)
        {
            if (Directory.Exists(f.To)) { f.Do = "out"; f.Why = "a folder with that name is there"; return; }
            if (!File.Exists(f.To)) { f.Do = "new"; return; }
            f.Here = HashOf(f.To);
            if (Same(f.Here, f.Item.Sha256)) { f.Do = "same"; return; }
            if (f.Item.Kind == "settings")
            {
                DateTime m; f.HereNewer = DateTime.TryParse(f.Item.Modified, null, System.Globalization.DateTimeStyles.RoundtripKind, out m) && File.GetLastWriteTimeUtc(f.To) > m.ToUniversalTime();
                f.Do = "replace"; return;
            }
            // Keys / Authenticator backups are never replaced: the other PC's goes beside it under its own name
            var safe = new string(pc.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == ' ').Take(40).ToArray()).Trim(); if (safe.Length == 0) safe = "another PC";
            var stem = Path.Combine(Path.GetDirectoryName(f.To), Path.GetFileNameWithoutExtension(f.To)); var ext = Path.GetExtension(f.To);
            for (int i = 1; ; i++)
            {
                var to = stem + " (from " + safe + (i > 1 ? " " + i : "") + ")" + ext;
                if (Directory.Exists(to)) continue;
                if (!File.Exists(to)) { f.To = to; f.Here = null; f.Do = "beside"; return; }
                if (Same(HashOf(to), f.Item.Sha256)) { f.To = to; f.Do = "same"; return; }
            }
        }

        // ================================================================ writing it
        [DataContract]
        public class Step { [DataMember] public FamilyEntry Item = new FamilyEntry(); [DataMember] public string To = "", Old = ""; }   // Old: SHA-256 of the replaced file ("" = there was none)
        [DataContract]
        public class Journal
        {
            [DataMember] public string State = "", Pc = "", Version = "", Started = "";   // State: started / done / undone / left
            [DataMember] public List<Step> Steps = new List<Step>();
            public string Dir;
        }
        public class Result { public bool Ok; public string Refused, SafetyDir; public int Written, Kept; public List<string> Notes = new List<string>(); }

        public static Result Apply(Plan plan, string safetyRoot)
        {
            var r = new Result(); var todo = plan.Files.Where(f => f.Writes).ToList();
            if (todo.Count == 0) { r.Refused = "There is nothing to write."; return r; }
            var run = plan.Running(); if (run.Count > 0) { r.Refused = CloseFirst(run); return r; }
            Journal j = null; bool writing = false;
            try
            {
                using (var fs = Open(plan.Zip)) using (var z = new ZipArchive(fs, ZipArchiveMode.Read))   // (nobody can change the zip while it's open here)
                {
                    // 1. the zip and this PC are still what the list was made from
                    foreach (var f in todo)
                    {
                        string why; var to = Target(f.Item, out why);
                        if (to == null || !SameFolder(to, f.To)) { r.Refused = "Something changed since the list was made (" + (why ?? f.To) + "). Look again; nothing was written."; return r; }
                        if (Data(z, f.Item) == null || !AsPlanned(f)) { r.Refused = "Something changed since the list was made (" + f.To + "). Look again; nothing was written."; return r; }
                    }
                    // 2. a safety copy of every file that will be replaced, checked
                    var root = Path.Combine(safetyRoot, SafetyFolder); var stamp = DateTime.Now.ToString("yyyy-MM-dd HHmmss"); var dir = Path.Combine(root, stamp);
                    for (int i = 2; Directory.Exists(dir); i++) dir = Path.Combine(root, stamp + " (" + i + ")");
                    Directory.CreateDirectory(dir); r.SafetyDir = dir;
                    j = new Journal { State = "started", Pc = plan.Pc, Version = Path.GetFileName(plan.Zip), Started = DateTime.Now.ToString("o"), Dir = dir };
                    foreach (var f in todo)
                    {
                        if (f.Do == "replace")
                        {
                            var keep = Kept(dir, f.Item); Directory.CreateDirectory(Path.GetDirectoryName(keep)); var when = File.GetLastWriteTimeUtc(f.To);
                            Write(keep, ReadAll(f.To), when);
                            if (!Same(HashOf(keep), f.Here)) throw new IOException("the safety copy of " + f.To + " doesn't match");
                            r.Kept++;
                        }
                        j.Steps.Add(new Step { Item = f.Item, To = f.To, Old = f.Do == "replace" ? f.Here : "" });
                    }
                    Save(j);   // 3. from here on a cut-off restore can be found and undone
                    writing = true; string app = null;
                    for (int i = 0; i < todo.Count; i++)
                    {
                        var f = todo[i];
                        if (f.App != app) { app = f.App; if (IsRunning(app)) throw new IOException("Hallow " + app + " was started meanwhile"); }
                        if (BeforeWrite != null) BeforeWrite(i);
                        var data = Data(z, f.Item); if (data == null) throw new IOException(f.Item.Entry + " can't be read any more");
                        DateTime m; var when = DateTime.TryParse(f.Item.Modified, null, System.Globalization.DateTimeStyles.RoundtripKind, out m) ? m.ToUniversalTime() : (DateTime?)null;
                        Directory.CreateDirectory(Path.GetDirectoryName(f.To));
                        Write(f.To + Part, data, when);
                        if (!AsPlanned(f)) throw new IOException(f.To + " was changed by something else meanwhile");
                        if (f.Do == "replace") File.Replace(f.To + Part, f.To, null); else File.Move(f.To + Part, f.To);   // (Move never overwrites)
                        r.Written++;
                    }
                    j.State = "done"; Save(j);
                    if (r.Kept == 0) r.SafetyDir = null;
                    r.Ok = true; return r;
                }
            }
            catch (CutOff) { throw; }
            catch (Exception ex)
            {
                var what = ex.Message.TrimEnd('.');
                if (!writing) { r.Refused = "Couldn't prepare the restore: " + what + ". Nothing was written."; return r; }
                r.Written = 0; List<string> left;
                try { left = Undo(j); } catch (Exception e2) { left = new List<string> { e2.Message.TrimEnd('.') }; }
                r.Notes.AddRange(left);
                r.Refused = "The restore stopped: " + what + ". " + (left.Count == 0 ? "Everything is back as it was." : "Not everything could be put back; the files from before are in " + j.Dir + ".");
                return r;
            }
        }
        public class CutOff : Exception { }   // tests: as if the power went, so nothing gets tidied up
        public static string CloseFirst(List<string> apps) { return "Close " + (apps.Count == 1 ? apps[0] : string.Join(", ", apps.Take(apps.Count - 1)) + " and " + apps.Last()) + " first. Vault doesn't close " + (apps.Count == 1 ? "it" : "them") + " for you. Nothing was written."; }
        static bool AsPlanned(PlanFile f)
        {
            if (f.Do == "replace") return File.Exists(f.To) && Same(HashOf(f.To), f.Here);
            return !File.Exists(f.To) && !Directory.Exists(f.To);
        }
        static bool SameFolder(string a, string b) { return string.Equals(Path.GetDirectoryName(a), Path.GetDirectoryName(b), StringComparison.OrdinalIgnoreCase); }

        // ================================================================ a restore that was cut off
        public static List<Journal> Unfinished(string safetyRoot)
        {
            var o = new List<Journal>();
            try
            {
                var root = Path.Combine(safetyRoot, SafetyFolder); if (!Directory.Exists(root)) return o;
                foreach (var d in Directory.GetDirectories(root).OrderByDescending(x => x, StringComparer.Ordinal))
                {
                    var f = Path.Combine(d, JournalName); if (!File.Exists(f)) continue;
                    try { Journal j; using (var s = File.OpenRead(f)) j = (Journal)new DataContractJsonSerializer(typeof(Journal)).ReadObject(s); if (j != null && j.State == "started" && j.Steps != null) { j.Dir = d; o.Add(j); } } catch { }
                }
            }
            catch { }
            return o;
        }
        public static List<string> Apps(Journal j) { return j.Steps.Where(s => s.Item != null).Select(s => AppFor(s.Item.Kind, s.Item.App)).Distinct(StringComparer.OrdinalIgnoreCase).Where(a => IsRunning(a)).Select(a => "Hallow " + a).ToList(); }
        public static void Leave(Journal j) { j.State = "left"; Save(j); }
        // puts back what was there before: replaced files from the safety folder; files that are new go into its "undone" folder (nothing is
        // deleted). Only touches a file that is exactly what the restore wrote. Returns what it couldn't put back.
        public static List<string> Undo(Journal j)
        {
            var left = new List<string>();
            foreach (var s in j.Steps)
                try
                {
                    string why; var home = s.Item == null ? null : Target(s.Item, out why);
                    if (home == null || !SameFolder(home, s.To) || (s.Item.Kind == "settings" && !string.Equals(home, s.To, StringComparison.OrdinalIgnoreCase))) { left.Add(s.To + " isn't a place Vault restores to - left alone"); continue; }
                    if (File.Exists(s.To + Part)) File.Delete(s.To + Part);   // the restore's own half-written file
                    var now = File.Exists(s.To) ? HashOf(s.To) : null; var old = string.IsNullOrEmpty(s.Old) ? null : s.Old;
                    if (now == null ? old == null : Same(now, old)) continue;   // it never got that far
                    if (now != null && !Same(now, s.Item.Sha256)) { left.Add(s.To + " was changed since - left as it is"); continue; }
                    if (old == null)
                    {
                        var to = Path.Combine(j.Dir, UndoneFolder, s.Item.Entry.Replace('/', '\\')); Directory.CreateDirectory(Path.GetDirectoryName(to));
                        for (int i = 2; File.Exists(to); i++) to = Path.Combine(j.Dir, UndoneFolder + " " + i, s.Item.Entry.Replace('/', '\\'));
                        Directory.CreateDirectory(Path.GetDirectoryName(to)); File.Move(s.To, to); continue;
                    }
                    var keep = Kept(j.Dir, s.Item);
                    if (!File.Exists(keep) || !Same(HashOf(keep), old)) { left.Add("the safety copy of " + s.To + " is missing or damaged"); continue; }
                    Write(s.To + Part, ReadAll(keep), File.GetLastWriteTimeUtc(keep));
                    if (now != null) File.Replace(s.To + Part, s.To, null); else File.Move(s.To + Part, s.To);
                }
                catch (Exception ex) { left.Add(s.To + ": " + ex.Message.TrimEnd('.')); }
            if (left.Count == 0) j.State = "undone";
            Save(j); return left;
        }
        static string Kept(string dir, FamilyEntry it) { return Path.Combine(dir, BeforeFolder, it.Entry.Replace('/', '\\')); }

        // ================================================================ bytes
        static FileStream Open(string zip) { return new FileStream(zip, FileMode.Open, FileAccess.Read, FileShare.Read); }
        static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        static byte[] ReadAll(string f) { using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var ms = new MemoryStream()) { fs.CopyTo(ms); return ms.ToArray(); } }
        static string HashOf(string f)
        {
            using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
        }
        // an entry's bytes, only if they are exactly what was recorded (size first, so a tampered zip can't fill the memory)
        static byte[] Data(ZipArchive z, FamilyEntry it)
        {
            try
            {
                var e = z.GetEntry(it.Entry); if (e == null || it.Bytes < 0 || it.Bytes > (it.Kind == "settings" ? Family.MaxSettingsFile : MaxOpaque) || e.Length != it.Bytes) return null;
                var b = new byte[it.Bytes]; int got = 0, n;
                using (var s = e.Open()) { while (got < b.Length && (n = s.Read(b, got, b.Length - got)) > 0) got += n; if (got != b.Length || s.ReadByte() >= 0) return null; }
                return Same(Family.Sha(b), it.Sha256) ? b : null;
            }
            catch (InvalidDataException) { return null; }
        }
        static void Write(string to, byte[] data, DateTime? whenUtc)
        {
            using (var fs = new FileStream(to, FileMode.Create, FileAccess.Write, FileShare.None)) { fs.Write(data, 0, data.Length); fs.Flush(true); }   // on the disk, not just in Windows' cache
            if (whenUtc != null) try { File.SetLastWriteTimeUtc(to, whenUtc.Value); } catch { }
        }
        static void Save(Journal j)
        {
            var f = Path.Combine(j.Dir, JournalName); var ms = new MemoryStream(); new DataContractJsonSerializer(typeof(Journal)).WriteObject(ms, j);
            Write(f + ".tmp", ms.ToArray(), null);
            if (File.Exists(f)) File.Replace(f + ".tmp", f, null); else File.Move(f + ".tmp", f);
        }

        // does that Hallow app run? Its family pipe answers, or its program is there. Test copies (HALLOW_FAMILY_TEST) only see ".test" pipes.
        // When Windows won't say, the answer is yes: better to refuse than to write under a running app.
        static bool DefaultRunning(string app)
        {
            string r; if (Link.SendTo(app, "ping", 300, 1500, out r) != 2) return true;
            if (Link.TestDir != null) return false;
            try { return Process.GetProcessesByName("Hallow" + app.Replace(" ", "")).Length > 0; } catch { return true; }
        }
    }
}
