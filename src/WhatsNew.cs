// Hallow Vault - "What's new": shown once after an update, with the versions you skipped.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace HallowVault
{
    public static class WhatsNew
    {
        // Newest first. One or two short lines per version.
        public static readonly Tuple<string, string[]>[] Notes = {
            Tuple.Create("1.21", new[] { "A new look: neutral black or clean white and rounder corners, with a plain header. Everything is where it was" }),
            Tuple.Create("1.20", new[] { "Search the Backup log and Check backups the same way as your games (Ctrl+F)", "New PC? Restore the Hallow family backup made on your old one: Vault lists every file it would write first, keeps a copy of what it replaces, and can put everything back if it's cut off" }),
            Tuple.Create("1.19", new[] { "Switches, tabs and option buttons work for screen readers and other accessibility tools: flipping one saves the setting or opens the page, just like a click" }),
            Tuple.Create("1.18", new[] { "Find a game: type in the search box (Ctrl+F) or pick Needs a look, Not backed up yet or Turned off", "Name a version (\"before the final boss\") in Restore, find versions by name, reason or date, and Restore to a folder - a version's files go into a new folder without touching your saves", "Keyboard shortcuts: Ctrl+B back up everything, Ctrl+N add a game, F5 look again, Ctrl+L backup log, Ctrl+, Settings (listed in Settings)" }),
            Tuple.Create("1.17.3", new[] { "Questions and messages in Vault's own look instead of Windows' plain message boxes: verb buttons (\"Remove game\" / \"Keep it\"), red for removing or stopping, the safe choice focused, Esc cancels" }),
            Tuple.Create("1.17.2", new[] { "Update prompts show the full version number (e.g. v1.4.1)" }),
            Tuple.Create("1.17.1", new[] { "Cleaner wording: Hallow's own names on everyday screens; the parts that power it are listed under Settings > About" }),
            Tuple.Create("1.17", new[] { "A cleaner, calmer look matching Hallow Hub: a slim header with one main button and a More menu for the rest, quiet buttons, Settings as its own page, slim scroll bars and a status bar", "Restoring asks in Vault's own look - what is put back, from when, and that your current saves are backed up first" }),
            Tuple.Create("1.16", new[] { "Hallow family backup (the Family backup button): every Hallow app's settings, Hallow Keys' and Hallow Authenticator's encrypted backups (copied as they are, never opened) and optionally Clips favourites - daily and after changes, to another drive, a USB drive or your NAS, keeping the newest 14 versions", "Restore a date, app by app (each app is asked to quit first); Test restore checks a version without restoring. If Windows' Ransomware protection blocks a destination, Vault says so and shows how to allow it" }),
            Tuple.Create("1.15", new[] { "Light mode readability fixes: green and amber status text, accent buttons (white text on a darker fill for light accents like violet) and accent text are easier to read", "Open windows switch look and accent straight away when you change them" }),
            Tuple.Create("1.14", new[] { "Light and dark mode: follows Hallow Toolkit's Light / Dark / Same as Windows, live", "Settings > Look: Follow Hallow, Light or Dark just for Vault" }),
            Tuple.Create("1.13", new[] { "Second copy to any folder - now also a NAS share you type in (\\\\NAS\\share). Every copy is read back and checked (SHA-256), it can keep its own number of versions, and Verify copies checks them all again", "Restore > Preview: what changed since a backup (sizes and times), and Restore file puts back just one file - your saves are backed up first", "Finds saves in more common places (My Games, Saved Games, LocalLow) and shows which games Steam Cloud already syncs" }),
            Tuple.Create("1.12", new[] { "Check backups (the heart button, or Settings): every zip must open and every file must match its checksum - green, amber or red per game. It only reads; a weekly check is in Settings (off by default)", "Add a game: back up a game no launcher knows - give it a name, its save folders and (optionally) its .exe. Edit or remove it any time; removing never deletes its backups" }),
            Tuple.Create("1.11", new[] { "Saves for 19,000+ games: Vault uses a community save database (credits in Settings > About), checked weekly", "Settings > Online save database to turn it off; Vault's own detection still covers games it doesn't know" }),
            Tuple.Create("1.10", new[] { "The second copy shows whether it's up to date, behind or out of reach (USB unplugged) - and catches up by itself", "Spots sync conflict copies your cloud app made in the second copy" }),
            Tuple.Create("1.9", new[] { "Settings: also back up every few hours, and pick the compression (smallest or faster)", "Right-click a game > Files to back up: include or leave out files with patterns like *.sav", "Settings > Backup log: what was backed up, skipped, refused or failed" }),
            Tuple.Create("1.8", new[] { "Updates itself (asks first) - Settings > Check for updates", "Finds more saves: games that keep settings in the registry (like many Unity games), and folders named after the game's developer" }),
            Tuple.Create("1.7", new[] { "Pin a version (Restore > pin) so it's never pruned - before a big boss, a finished run", "Save alarm: saves that suddenly shrink or vanish aren't backed up over - Vault tells you and offers the last good one", "Moving PC? Settings > Export, then Import on the new PC puts every game's newest saves back" }),
            Tuple.Create("1.6", new[] { "Uses the Hallow accent colour you pick in Hallow Toolkit (Settings to turn it off)", "If Vault ever closes unexpectedly, it keeps a crash report on this PC and tells you next time - nothing is sent anywhere" }),
            Tuple.Create("1.5", new[] { "One Hallow icon: with Hallow Hub running, Vault lives in Hub's tray menu (Back up everything, Restore, Open the vault folder) instead of its own icon", "Settings: Use the Hallow icon (on by default)" }),
            Tuple.Create("1.4", new[] { "Hallow Hub's game pages show each game's Saves: last backup, Back up now, Restore", "Hallow Remote: Back up now from your phone" }),
            Tuple.Create("1.3", new[] { "Second copy (Settings): every backup is copied to a OneDrive, Google Drive or Dropbox folder, or a USB drive", "Size limits per game and for the whole vault - the oldest versions go first, never a game's newest" }),
            Tuple.Create("1.2", new[] { "Restore > Compare: see which files were added, removed, got bigger or smaller before you restore", "Backs up a Steam game right before it updates, and never while a game is still writing its saves" }),
            Tuple.Create("1.1", new[] { "Finds Delta Force's settings and saves", "Hallow Hub and Hallow Remote can see your backups and start one (Hallow family link)" }),
        };

        static int Cmp(string a, string b) { Version x, y; return Version.TryParse(a, out x) && Version.TryParse(b, out y) ? x.CompareTo(y) : string.CompareOrdinal(a, b); }

        // The versions newer than `seen` (at most 6). Empty for a fresh install or no update.
        public static List<Tuple<string, string[]>> Since(string seen)
        {
            if (string.IsNullOrEmpty(seen)) return new List<Tuple<string, string[]>>();
            return Notes.Where(n => Cmp(n.Item1, seen) > 0 && Cmp(n.Item1, Program.Version) <= 0).Take(6).ToList();
        }
    }

    public class WhatsNewWindow : Window
    {
        static SolidColorBrush B(string hex) { return Look.B(hex); }   // v1.15: tagged, so it recolours while open
        public WhatsNewWindow(List<Tuple<string, string[]>> items)
        {
            Title = "What's new in Hallow Vault"; Width = 560; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.NoResize;
            Background = (Brush)FindResource("Bg"); Foreground = (Brush)FindResource("Text");
            FontFamily = new FontFamily("Segoe UI"); FontSize = 12.5; WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false;
            Look.Follow(this);   // v1.14
            var sp = new StackPanel { Margin = new Thickness(24, 20, 24, 20) };
            sp.Children.Add(new TextBlock { Text = "What's new in Hallow Vault " + Program.Version, FontSize = 20, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) });
            foreach (var v in items)
            {
                sp.Children.Add(new TextBlock { Text = "VERSION " + v.Item1, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = (Brush)FindResource("Muted"), Margin = new Thickness(0, 12, 0, 6) });   // v1.17: a quiet section label
                foreach (var line in v.Item2)
                {
                    var d = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
                    var dot = new TextBlock { Text = "•", Foreground = (Brush)FindResource("Muted"), Width = 16, FontWeight = FontWeights.Bold }; DockPanel.SetDock(dot, Dock.Left);
                    d.Children.Add(dot); d.Children.Add(new TextBlock { Text = line, TextWrapping = TextWrapping.Wrap });
                    sp.Children.Add(d);
                }
            }
            var foot = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            var all = new Button { Content = "All release notes", Style = (Style)FindResource("Ghost"), Margin = new Thickness(0, 0, 8, 0) };
            all.Click += (s, e) => { try { Process.Start(new ProcessStartInfo("https://github.com/Dom428/hallow-vault/releases") { UseShellExecute = true }); } catch { } };
            var ok = new Button { Content = "Got it", Style = (Style)FindResource("Accent"), MinWidth = 90 };
            ok.Click += (s, e) => Close();
            foot.Children.Add(all); foot.Children.Add(ok); sp.Children.Add(foot);
            Content = sp;
        }
    }
}
