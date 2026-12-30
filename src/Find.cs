// Hallow Vault v1.18 - find a game and keyboard shortcuts. Pure logic (no windows), so the tests can run it on thousands of made-up games.
//   GameFilter: the search box (every word must match the name, the launcher or a save place; punctuation and case don't matter) and the
//               filter pills (All / Needs a look / Not backed up yet / Turned off).
//   ListFilter: (1.20) what the same search looks through in the Backup log and Check backups.
//   Shortcuts:     the main window's shortcuts (Ctrl+F find, Ctrl+B back up everything, Ctrl+N add a game, F5 look again, Ctrl+L backup log,
//               Ctrl+, Settings, Esc clears the search or closes Settings).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;

namespace HallowVault
{
    public static class GameFilter
    {
        public const string All = "all", Attention = "attention", NotYet = "notyet", Off = "off";
        // the pills, in order: (id, label)
        public static readonly Tuple<string, string>[] Pills = {
            Tuple.Create(All, "All"), Tuple.Create(Attention, "Needs a look"), Tuple.Create(NotYet, "Not backed up yet"), Tuple.Create(Off, "Turned off") };

        // one game's state for the pills: "off", "attention" (saves look damaged, its last backup failed, or a damaged backup in the last check),
        // "notyet" (saves found, no backup yet), "ok" (backed up) or "nosaves" (no save folder found)
        public static string State(bool hasSaves, bool off, int versions, bool alarm, bool failed, bool damaged)
        {
            if (off) return "off";
            if (alarm || ((failed || damaged) && (hasSaves || versions > 0))) return "attention";
            if (!hasSaves) return "nosaves";
            return versions == 0 ? "notyet" : "ok";
        }
        public static bool Shows(string pill, string state)
        {
            if (pill == Attention) return state == "attention";
            if (pill == NotYet) return state == "notyet";
            if (pill == Off) return state == "off";
            return true;
        }

        // the words typed in the search box
        public static string[] Words(string query)
        {
            return (query ?? "").Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).Select(w => w.ToLowerInvariant()).ToArray();
        }
        // every word must be in the name or one of the other texts (launcher, save places); "witcher3" finds "The Witcher 3"
        public static bool Matches(string[] words, string name, IEnumerable<string> more)
        {
            if (words == null || words.Length == 0) return true;
            var hay = ((name ?? "") + " " + string.Join(" ", (more ?? new string[0]).Where(x => x != null))).ToLowerInvariant();
            var squashed = Squash(hay);
            foreach (var w in words)
            {
                if (hay.Contains(w)) continue;
                var sw = Squash(w);
                if (sw.Length > 0 && squashed.Contains(sw)) continue;
                return false;
            }
            return true;
        }
        static string Squash(string s) { return new string(s.Where(char.IsLetterOrDigit).ToArray()); }
    }

    // v1.20: the texts (besides the game's name) the Backup log's and Check backups' search looks through, with GameFilter's own rules
    public static class ListFilter
    {
        // a log line (time, game, what): what happened, the time as written and as shown, and "Tuesday 29 December 2026" ("29 dec" finds it)
        public static string[] LogTexts(string[] line)
        {
            DateTime t; var time = line.Length > 0 ? line[0] : "";
            return new[] { line.Length > 2 ? line[2] : null, time, DateTime.TryParse(time, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out t) ? t.ToString("dddd d MMMM yyyy") : null };
        }
        // one game in Check backups: its result ("fine", "worth a look", "damaged"), the summary, and each listed backup's date and problem
        public static string[] CheckTexts(FolderCheck f)
        {
            return new[] { Checker.Words[Math.Max(0, Math.Min(2, f.Level))], f.Summary }.Concat(f.Zips.Where(z => z.Level > 0).Select(z => ZipLabel(z.File) + " " + Checker.Words[Math.Min(2, z.Level)] + " " + z.Note)).ToArray();
        }
        // a backup's date as shown, or its file name when it isn't one of Vault's
        public static string ZipLabel(string file)
        {
            DateTime made;
            return DateTime.TryParseExact(System.IO.Path.GetFileNameWithoutExtension(file), "yyyy-MM-dd HH.mm.ss", null, System.Globalization.DateTimeStyles.None, out made) ? made.ToString("d MMM yyyy, HH:mm") : System.IO.Path.GetFileName(file);
        }
    }

    public static class Shortcuts
    {
        // (keys as shown, what it does) - listed in Settings > Keyboard shortcuts
        public static readonly Tuple<string, string>[] List = {
            Tuple.Create("Ctrl+F", "Find a game"), Tuple.Create("Ctrl+B", "Back up everything"), Tuple.Create("Ctrl+N", "Add a game"),
            Tuple.Create("F5", "Look again for games"), Tuple.Create("Ctrl+L", "Backup log"), Tuple.Create("Ctrl+,", "Settings"),
            Tuple.Create("Esc", "Clear search / close Settings") };

        // the action for a key press in the main window, or null (only Ctrl shortcuts, F5 and Esc, so typing in a box is never taken)
        public static string For(Key k, ModifierKeys m)
        {
            var ctrl = (m & ModifierKeys.Control) != 0 && (m & (ModifierKeys.Alt | ModifierKeys.Windows)) == 0;
            if (ctrl && (m & ModifierKeys.Shift) == 0)
            {
                if (k == Key.F) return "find";
                if (k == Key.B) return "backup-all";
                if (k == Key.N) return "add-game";
                if (k == Key.L) return "log";
                if (k == Key.OemComma) return "settings";
            }
            if (m == ModifierKeys.None)
            {
                if (k == Key.F5) return "rescan";
                if (k == Key.Escape) return "escape";
            }
            return null;
        }
    }
}
