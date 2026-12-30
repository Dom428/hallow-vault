// Hallow Vault - every question and message in Vault's own look (v1.17.3): the v1.17 restore question made general, so Windows'
// plain message boxes are gone. A small themed window owned by the one you're in (light / dark, the title bar follows), the question
// in bold, what happens in muted text, verb buttons ("Remove game" / "Keep it", "Install now" / "Not now"). Red for anything that
// removes or stops something, the safe choice focused (an accent ring shows where Enter goes), Esc = the cancel choice.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace HallowVault
{
    // Plain: the action is the accent button and focused. Careful: accent, but the cancel choice is focused. Danger: red, cancel focused.
    public enum AskTone { Plain, Careful, Danger }

    public class AskSpec
    {
        public string Title, Question, Detail, Go, Stay;   // Stay == null: a message with one button
        public AskTone Tone;
        public string Icon;                                // a Font Awesome name beside the question (a sensible one when empty)
        public bool SafeNote;                              // the green "your current saves are backed up first" line (restores)
        public bool Notice { get { return string.IsNullOrEmpty(Stay); } }
        public bool SafeFirst { get { return !Notice && Tone != AskTone.Plain; } }
    }

    public class AskView
    {
        public AskSpec Spec; public Window Window; public Button GoButton, StayButton, Focused;
        public readonly Dictionary<Button, Border> Rings = new Dictionary<Button, Border>();
        public bool Result;
    }

    public partial class VaultWindow
    {
        // tests: answer without showing anything (true = the action button); Opening sees the live window just before it shows
        public static Func<AskSpec, bool> Answer;
        public static Action<AskView> Opening;

        bool Ask(Window owner, AskSpec s)
        {
            if (Answer != null) return Answer(s);
            var v = BuildAsk(owner, s);
            if (Opening != null) Opening(v);
            v.Window.ShowDialog();
            return v.Result;
        }
        bool Ask(Window owner, string title, string question, string detail, string go, string stay, AskTone tone)
        { return Ask(owner, new AskSpec { Title = title, Question = question, Detail = detail, Go = go, Stay = stay, Tone = tone }); }
        // a message: the same window with one Close button (a warning sign when something didn't work)
        void Tell(Window owner, string title, string question, string detail, bool warn)
        { Ask(owner, new AskSpec { Title = title, Question = question, Detail = detail, Go = "Close", Icon = warn ? "triangle-exclamation" : "circle-info" }); }

        // Esc = the cancel choice (or closes a message); Enter = the focused button (the safe one when nothing is focused)
        public static bool? KeyResult(AskView v, Key k, object focused)
        {
            if (k == Key.Escape) return false;
            if (k == Key.Enter || k == Key.Return)
            {
                var b = focused as Button;
                if (b == v.GoButton) return true;
                if (b != null && b == v.StayButton) return false;
                return v.Focused == v.GoButton;
            }
            return null;
        }

        public AskView BuildAsk(Window owner, AskSpec s)
        {
            var v = new AskView { Spec = s };
            var shown = owner != null && owner.IsVisible ? owner : null;   // no window to sit on (the tray): its own, in the middle of the screen
            var w = Dialog(s.Title ?? "Hallow Vault", 480, shown); v.Window = w;
            if (shown == null) { w.WindowStartupLocation = WindowStartupLocation.CenterScreen; w.ShowInTaskbar = true; }
            w.MaxWidth = 480;
            var sp = new StackPanel { Margin = new Thickness(24, 20, 24, 20) };
            var head = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var icon = !string.IsNullOrEmpty(s.Icon) ? s.Icon : s.Tone == AskTone.Danger ? "triangle-exclamation" : "circle-info";
            var brush = s.Tone == AskTone.Danger ? (Look.Light ? T("#F07070") : B("#E05A64")) : icon == "triangle-exclamation" ? T("#FFB060") : Accent.Brush();
            var ic = Icons.Make(icon, 18, brush); ic.Margin = new Thickness(0, 2, 12, 0); ic.VerticalAlignment = VerticalAlignment.Top; DockPanel.SetDock(ic, Dock.Left); head.Children.Add(ic);
            head.Children.Add(new TextBlock { Text = s.Question ?? "", FontSize = 16, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
            sp.Children.Add(head);
            if (!string.IsNullOrEmpty(s.Detail)) sp.Children.Add(new TextBlock { Text = s.Detail, Foreground = (Brush)FindResource("Muted"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(30, 0, 0, 10) });
            if (s.SafeNote)
            {
                var safe = new Border { Background = (Brush)FindResource("Panel"), CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(30, 2, 0, 0) };
                var sr = new DockPanel(); var si = Icons.Make("shield-halved", 14, B("#6ED28C")); si.Margin = new Thickness(0, 0, 10, 0); si.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(si, Dock.Left); sr.Children.Add(si);
                sr.Children.Add(new TextBlock { Text = "Your current saves are backed up first, so you can always come back to them.", TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
                safe.Child = sr; sp.Children.Add(safe);
            }
            var row = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            if (!s.Notice) { v.StayButton = AskButton(s.Stay, "Ghost"); row.Children.Add(Ring(v, v.StayButton)); }
            v.GoButton = AskButton(s.Go ?? "Close", s.Notice ? "Btn" : "Accent");
            if (s.Tone == AskTone.Danger && !s.Notice) { var red = new SolidColorBrush(Look.Parse(Look.Light ? "#C2333F" : "#C8414B")); v.GoButton.Background = red; v.GoButton.BorderBrush = red; v.GoButton.Foreground = Brushes.White; v.GoButton.FontWeight = FontWeights.SemiBold; }
            row.Children.Add(Ring(v, v.GoButton));
            sp.Children.Add(row);
            w.Content = sp;
            v.GoButton.Click += (o, e) => { v.Result = true; w.Close(); };
            if (v.StayButton != null) v.StayButton.Click += (o, e) => { v.Result = false; w.Close(); };
            Mark(v, s.SafeFirst ? v.StayButton : v.GoButton);
            foreach (var b in v.Rings.Keys.ToList()) { var bb = b; bb.GotKeyboardFocus += (o, e) => Mark(v, bb); }
            w.PreviewKeyDown += (o, e) =>
            {
                var r = KeyResult(v, e.Key, Keyboard.FocusedElement);
                if (r == null) return;
                e.Handled = true; v.Result = r.Value; w.Close();
            };
            if (!Snap.On) w.Loaded += (o, e) => { var f = v.Focused; f.Focus(); Keyboard.Focus(f); };
            return v;
        }
        Button AskButton(string label, string style)
        {
            // the label as a TextBlock: Theme.xaml turns some plain words into icons
            return new Button { Content = new TextBlock { Text = label }, Style = (Style)FindResource(style), Padding = new Thickness(14, 7, 14, 7), MinWidth = 84, FocusVisualStyle = null };
        }
        static Border Ring(AskView v, Button b)
        {
            var r = new Border { Child = b, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(16), Padding = new Thickness(1), Margin = new Thickness(6, 4, 0, 0), BorderBrush = Brushes.Transparent };
            v.Rings[b] = r; return r;
        }
        static void Mark(AskView v, Button focused)
        {
            v.Focused = focused;
            foreach (var kv in v.Rings) kv.Value.BorderBrush = kv.Key == focused ? (Brush)Accent.Brush() : Brushes.Transparent;
        }
    }
}
