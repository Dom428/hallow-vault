// Hallow Vault 1.20 - the search box of the Backup log and Check backups: the same box, words, Clear button, count and "nothing found"
// message as the games search (1.18, src\Find.cs decides what matches). Ctrl+F goes to the box, Esc clears it first and then closes the window.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace HallowVault
{
    public partial class VaultWindow
    {
        class FindUi
        {
            public DockPanel Bar; public TextBox Box; public TextBlock Count; public StackPanel Empty; public TextBlock EmptyText;
            public string[] Words { get { return GameFilter.Words(Box.Text); } }
            // shown of all: the count beside the box, and the empty state when a search finds nothing
            public void Show(int shown, int all, string one, string many)
            {
                Count.Text = Words.Length > 0 ? shown + " of " + all + " shown" : all + " " + (all == 1 ? one : many);
                EmptyText.Text = "No " + many + " match \u201C" + Box.Text.Trim() + "\u201D.";
                Empty.Visibility = shown == 0 && all > 0 && Words.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
        }
        FindUi MakeFind(Window w, string hint, string tip, Action changed)
        {
            var f = new FindUi { Bar = new DockPanel { Margin = new Thickness(0, 0, 0, 10), LastChildFill = false } };
            var box = new Grid { Width = 300, VerticalAlignment = VerticalAlignment.Center };
            f.Box = new TextBox { Style = (Style)FindResource("Search"), ToolTip = tip + " (Ctrl+F)" }; AutomationProps(f.Box, hint);
            var mag = Icons.Make("magnifying-glass", 13, (Brush)FindResource("Muted")); mag.HorizontalAlignment = HorizontalAlignment.Left; mag.VerticalAlignment = VerticalAlignment.Center; mag.Margin = new Thickness(12, 0, 0, 0); mag.IsHitTestVisible = false;
            var h = new TextBlock { Text = hint + "   Ctrl+F", Foreground = (Brush)FindResource("Muted"), FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(36, 0, 0, 0), IsHitTestVisible = false };
            var clear = new Button { Content = "Clear", Tag = "icon", Width = 26, Height = 26, Padding = new Thickness(0), Style = (Style)FindResource("Ghost"), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 4, 0), ToolTip = "Clear the search (Esc)", Visibility = Visibility.Collapsed, Focusable = false };
            clear.Click += (s, e) => { f.Box.Text = ""; f.Box.Focus(); };
            f.Box.TextChanged += (s, e) => { var none = f.Box.Text.Length == 0; h.Visibility = none ? Visibility.Visible : Visibility.Collapsed; clear.Visibility = none ? Visibility.Collapsed : Visibility.Visible; changed(); };
            box.Children.Add(f.Box); box.Children.Add(mag); box.Children.Add(h); box.Children.Add(clear);
            DockPanel.SetDock(box, Dock.Left); f.Bar.Children.Add(box);
            f.Count = new TextBlock { Foreground = (Brush)FindResource("Muted"), FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            DockPanel.SetDock(f.Count, Dock.Left); f.Bar.Children.Add(f.Count);
            f.Empty = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 24, 0, 24), Visibility = Visibility.Collapsed };
            f.EmptyText = new TextBlock { FontSize = 13.5, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 10) };
            var again = new Button { Content = "Clear the search", Style = (Style)FindResource("Btn"), HorizontalAlignment = HorizontalAlignment.Center }; again.Click += (s, e) => { f.Box.Text = ""; f.Box.Focus(); };
            f.Empty.Children.Add(f.EmptyText); f.Empty.Children.Add(again);
            w.PreviewKeyDown += (s, e) =>
            {
                if (f.Bar.Visibility != Visibility.Visible) return;
                if (Shortcuts.For(e.Key, Keyboard.Modifiers) == "find") { f.Box.Focus(); f.Box.SelectAll(); e.Handled = true; }
                else if (e.Key == Key.Escape && f.Box.Text.Length > 0) { f.Box.Text = ""; e.Handled = true; }
            };
            return f;
        }

        // ================================================================ the Backup log
        const int LogRows = 300;   // rows drawn at once; a search looks through the whole log
        Window BuildLog(Window owner)
        {
            var w = Dialog("Backup log", 760, owner);
            var sp = new StackPanel { Margin = new Thickness(24, 20, 24, 20) };
            sp.Children.Add(new TextBlock { Text = "Backup log", FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
            sp.Children.Add(new TextBlock { Text = "Newest first - what was backed up, skipped, refused or failed. It stays on this PC.", Foreground = (Brush)FindResource("Muted"), Margin = new Thickness(0, 0, 0, 10) });
            var lines = Log.Recent(int.MaxValue); var texts = lines.Select(ListFilter.LogTexts).ToList();
            var lst = new StackPanel(); FindUi find = null;
            var older = new TextBlock { Foreground = (Brush)FindResource("Muted"), FontSize = 11.5, Margin = new Thickness(0, 6, 0, 0) };
            Action fill = () =>
            {
                lst.Children.Clear(); var words = find.Words;
                var hits = Enumerable.Range(0, lines.Count).Where(i => GameFilter.Matches(words, lines[i][1], texts[i])).ToList();
                foreach (var i in hits.Take(LogRows)) lst.Children.Add(LogRow(lines[i]));
                if (lines.Count == 0) lst.Children.Add(new TextBlock { Text = "Nothing yet.", Foreground = (Brush)FindResource("Muted") });
                else if (hits.Count > LogRows) { older.Text = "The newest " + LogRows + " are listed" + (words.Length > 0 ? " - type another word to narrow it down." : " - search to find older ones."); lst.Children.Add(older); }
                find.Show(hits.Count, lines.Count, "entry", "entries");
            };
            find = MakeFind(w, "Find in the log", "Find entries by game, what happened or date", fill);
            if (lines.Count == 0) find.Bar.Visibility = Visibility.Collapsed;
            sp.Children.Add(find.Bar); sp.Children.Add(find.Empty);
            sp.Children.Add(new ScrollViewer { Content = lst, MaxHeight = 440, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            var open = new Button { Content = "Open folder", Style = (Style)FindResource("Ghost"), Margin = new Thickness(0, 0, 8, 0) };
            open.Click += (s, e) => { try { Process.Start("explorer.exe", System.IO.File.Exists(Log.File) ? "/select,\"" + Log.File + "\"" : "\"" + VaultSettings.Dir + "\""); } catch { } };
            var close = new Button { Content = "Close", Style = (Style)FindResource("Ghost"), IsCancel = true };
            row.Children.Add(open); row.Children.Add(close); sp.Children.Add(row);
            fill(); w.Content = sp; return w;
        }
        DockPanel LogRow(string[] l)
        {
            var d = new DockPanel { Margin = new Thickness(0, 0, 0, 3), Tag = l };
            var t = new TextBlock { Text = l[0].Length >= 16 ? l[0].Substring(5, 11) : l[0], Width = 92, Foreground = (Brush)FindResource("Muted") }; DockPanel.SetDock(t, Dock.Left); d.Children.Add(t);
            var gname = new TextBlock { Text = l[1], Width = 150, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis }; DockPanel.SetDock(gname, Dock.Left); d.Children.Add(gname);
            var what = l[2]; var col = what.StartsWith("backed up") || what.StartsWith("restored") || what.StartsWith("imported") ? "#6ED28C" : what.StartsWith("refused") || what.StartsWith("failed") ? "#F07070" : what.StartsWith("waiting") ? "#F0BE5A" : null;
            d.Children.Add(new TextBlock { Text = what, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = what, Foreground = col == null ? (Brush)FindResource("Muted") : T(col) });
            return d;
        }
    }
}
