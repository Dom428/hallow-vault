// Hallow Vault 1.20 - restoring another PC's family backup, in the window: the list of everything that would be written on this PC (nothing
// is written until you press the button), which app to close first, and the note about a restore that was cut off. src\FamilyMove.cs does the work.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace HallowVault
{
    public partial class VaultWindow
    {
        static readonly Dictionary<string, Tuple<string, string>> MoveWords = new Dictionary<string, Tuple<string, string>> {
            { "new", Tuple.Create("New", "#6ED28C") }, { "replace", Tuple.Create("Replaces", "#F0BE5A") }, { "beside", Tuple.Create("Beside", "#6ED28C") }, { "same", Tuple.Create("Same", (string)null) }, { "out", Tuple.Create("Left out", "#F0BE5A") } };

        // plan: the list to start with; again: makes it anew; done: after a restore that worked
        Window BuildFamilyMove(Window owner, FamilyMove.Plan plan, List<string> running, Func<FamilyMove.Plan> again, Action<FamilyMove.Plan, FamilyMove.Result> done)
        {
            var w = Dialog("Restore from another PC", 780, owner); var busyNow = false;
            var sp = new StackPanel { Margin = new Thickness(24, 20, 24, 20) };
            sp.Children.Add(new TextBlock { Text = "Restore from " + plan.Pc + " onto this PC", FontSize = 18, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
            sp.Children.Add(Muted("This is everything that will be written, from " + plan.When.ToString("dddd d MMM yyyy, HH:mm") + ". Nothing has been changed yet. Files that are replaced are copied to a safety folder first, and nothing is deleted.", 12, 0));
            var sum = new TextBlock { FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) }; sp.Children.Add(sum);
            var warn = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = T("#F0BE5A"), VerticalAlignment = VerticalAlignment.Center };
            var warnBox = new Border { Background = (Brush)FindResource("Panel"), CornerRadius = new CornerRadius(16), Padding = new Thickness(14, 10, 10, 10), Margin = new Thickness(0, 0, 0, 10) };
            var warnRow = new DockPanel(); var look = new Button { Content = "Look again", Style = (Style)FindResource("Btn"), Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; DockPanel.SetDock(look, Dock.Right);
            warnRow.Children.Add(look); warnRow.Children.Add(warn); warnBox.Child = warnRow; sp.Children.Add(warnBox);
            var lst = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
            sp.Children.Add(new ScrollViewer { Content = lst, MaxHeight = 380, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            sp.Children.Add(Muted("Some settings name things on the other PC (folders, sound devices, screens): check them in each app. Anything " + plan.Pc + " locked to its own Windows sign-in has to be entered again.", 11.5, 10));
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            var go = new Button { Style = (Style)FindResource("Accent"), Margin = new Thickness(0, 0, 8, 0) };
            var cancel = new Button { Content = "Cancel", Style = (Style)FindResource("Ghost"), IsCancel = true };
            row.Children.Add(go); row.Children.Add(cancel); sp.Children.Add(row);

            Action<string> show = problem =>
            {
                int n = plan.Count("new") + plan.Count("beside"), rep = plan.Count("replace"), same = plan.Count("same"), left = plan.Count("out");
                var parts = new List<string>();
                if (n > 0) parts.Add(Pl(n, "new file")); if (rep > 0) parts.Add(Pl(rep, "file") + " replaced"); if (same > 0) parts.Add(same + " already the same"); if (left > 0) parts.Add(left + " left out");
                sum.Text = plan.Problem ?? (parts.Count == 0 ? "There is nothing to restore." : string.Join("   \u00B7   ", parts));
                var msg = problem ?? (running.Count > 0 ? FamilyMove.CloseFirst(running) : null);
                warn.Text = msg ?? ""; warnBox.Visibility = msg == null ? Visibility.Collapsed : Visibility.Visible;
                go.Content = plan.Writes == 0 ? "Nothing to write" : "Write " + Pl(plan.Writes, "file"); go.IsEnabled = plan.Writes > 0 && running.Count == 0 && !busyNow; look.IsEnabled = !busyNow; cancel.IsEnabled = !busyNow;
                lst.Children.Clear();
                foreach (var g in plan.Files.GroupBy(f => f.Group))
                {
                    lst.Children.Add(new TextBlock { Text = g.Key, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 4) });
                    foreach (var f in g)
                    {
                        var d = new DockPanel { Margin = new Thickness(0, 0, 0, 3), Tag = f }; var word = MoveWords[f.Do];
                        var t = new TextBlock { Text = word.Item1, Width = 76, FontSize = 11.5, Foreground = word.Item2 == null ? (Brush)FindResource("Muted") : T(word.Item2) }; DockPanel.SetDock(t, Dock.Left); d.Children.Add(t);
                        var size = new TextBlock { Text = VaultSettings.Size(f.Item.Bytes), FontSize = 11.5, Foreground = (Brush)FindResource("Muted"), Margin = new Thickness(10, 0, 0, 0) }; DockPanel.SetDock(size, Dock.Right); d.Children.Add(size);
                        var note = f.Do == "out" ? f.Why : f.HereNewer ? "the one here is newer" : f.Do == "beside" ? "one with that name is here already and stays" : null;
                        var tx = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 11.5 };
                        tx.Inlines.Add(f.To ?? f.Item.Entry); if (note != null) tx.Inlines.Add(new System.Windows.Documents.Run("  -  " + note) { Foreground = (Brush)FindResource("Muted") });
                        d.Children.Add(tx); lst.Children.Add(d);
                    }
                }
            };
            // work off the window's thread; the window can't be closed while files are written
            Action<Action, Action> work = (job, then) =>
            {
                busyNow = true; go.IsEnabled = look.IsEnabled = cancel.IsEnabled = false;
                new Thread(() => { job(); Dispatcher.BeginInvoke(new Action(() => { busyNow = false; then(); })); }) { IsBackground = false, Name = "Family restore" }.Start();
            };
            w.Closing += (s, e) => { if (busyNow) e.Cancel = true; };
            Action<string> refresh = problem => work(() => { var p = again(); var r = p.Running(); plan = p; running = r; }, () => show(problem));
            look.Click += (s, e) => refresh(null);
            go.Click += (s, e) =>
            {
                if (famBusy) { show("The family backup is running right now. Try again when it has finished."); return; }
                famBusy = true; famNow = "Restoring from " + plan.Pc + "..."; RefreshFamily(); go.Content = "Writing..."; FamilyMove.Result r = null; var p = plan;
                work(() => { try { r = FamilyMove.Apply(p, VaultSettings.Dir); } catch (Exception ex) { r = new FamilyMove.Result { Refused = "Couldn't restore: " + ex.Message }; } }, () =>
                {
                    famBusy = false; famNow = null; RefreshFamily();
                    Log.Add("Hallow family", r.Ok ? "restored " + Pl(r.Written, "file") + " from " + p.Pc + " (" + System.IO.Path.GetFileName(p.Zip) + ")" : "failed: restoring from " + p.Pc + ": " + r.Refused);
                    if (r.Ok) { done(p, r); w.Close(); }
                    else refresh(r.Refused + (r.Notes.Count > 0 ? "\n" + string.Join("\n", r.Notes) : ""));
                });
            };
            show(null); w.Loaded += (s, e) => cancel.Focus();
            w.Content = sp; return w;
        }

        // a restore that was cut off (power cut, crash): say so, and offer to put back what was there before. null = none
        FrameworkElement FamilyUnfinished(Window owner, Action changed)
        {
            var j = FamilyMove.Unfinished(VaultSettings.Dir).FirstOrDefault(); if (j == null || famBusy) return null;
            DateTime at; var when = DateTime.TryParse(j.Started, out at) ? at.ToString("d MMM, HH:mm") : "earlier";
            var box = new Border { Background = (Brush)FindResource("Panel"), CornerRadius = new CornerRadius(16), Padding = new Thickness(14, 10, 10, 10), Margin = new Thickness(0, 8, 0, 4) };
            var d = new DockPanel(); var bs = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) }; DockPanel.SetDock(bs, Dock.Right);
            var back = new Button { Content = "Put back", Style = (Style)FindResource("Btn"), Margin = new Thickness(0, 0, 6, 0), ToolTip = "Put back the files that were here before that restore" };
            var keep = new Button { Content = "Leave it", Style = (Style)FindResource("Ghost"), ToolTip = "Keep the files as they are now; the ones from before stay in " + j.Dir };
            back.Click += (s, e) =>
            {
                var run = FamilyMove.Apps(j); if (run.Count > 0) { Tell(owner, "Hallow family backup", "Close " + string.Join(", ", run) + " first", "A running app would overwrite the files. Vault doesn't close it for you.", true); return; }
                List<string> left; try { left = FamilyMove.Undo(j); } catch (Exception ex) { left = new List<string> { ex.Message }; }
                Log.Add("Hallow family", left.Count == 0 ? "restored what was there before the unfinished restore from " + j.Pc : "failed: putting back what was there before the restore from " + j.Pc + ": " + string.Join("; ", left));
                if (left.Count == 0) Tell(owner, "Hallow family backup", "Everything is back as it was", "The files from before the unfinished restore are in place again.", false);
                else Tell(owner, "Hallow family backup", "Some files couldn't be put back", string.Join("\n", left.Take(8)) + "\n\nThe files from before are in " + j.Dir + ".", true);
                changed();
            };
            keep.Click += (s, e) => { try { FamilyMove.Leave(j); } catch (Exception ex) { Tell(owner, "Hallow family backup", "Couldn't note that down", ex.Message, true); } changed(); };
            bs.Children.Add(back); bs.Children.Add(keep); d.Children.Add(bs);
            d.Children.Add(new TextBlock { Text = "The restore from " + j.Pc + " (" + when + ") was cut off before it finished. Put back what was here before, or leave it and restore again.", TextWrapping = TextWrapping.Wrap, Foreground = T("#F0BE5A"), VerticalAlignment = VerticalAlignment.Center });
            box.Child = d; return box;
        }
    }
}
