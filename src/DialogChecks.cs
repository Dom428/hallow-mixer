// Hallow Mixer 3.30.3 - checks for Hallow Mixer's own dialog (in place of the Windows message boxes), run by --snap into
// dialogs-checks.txt ("ok" / "FAIL" per line, the count at the end), and the dialog pictures. The dialog really waits here (its
// nested frame), answered by the test hook; real flows (Forget an app / a game) are only ever answered "Cancel", so no saved level,
// rule, EQ or profile changes - and snap mode never touches audio devices or volumes.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace HallowMixer
{
    public partial class MixerWindow
    {
        // the Windows message box must not come back: src (next to the exe in the repo) and the exe's own metadata
        public static List<string> MessageBoxUses(string srcDir)
        {
            var hits = new List<string>();
            foreach (var f in Directory.GetFiles(srcDir, "*.cs"))
            {
                var lines = File.ReadAllLines(f);
                for (int i = 0; i < lines.Length; i++)
                    if (Regex.IsMatch(lines[i], @"MessageBox\s*\.\s*Show") && !lines[i].Contains("last-resort")) hits.Add(Path.GetFileName(f) + ":" + (i + 1));
            }
            return hits;
        }
        static bool ExeRefersToMsgBoxType()
        {
            var bytes = File.ReadAllBytes(Assembly.GetExecutingAssembly().Location);
            var needle = Encoding.ASCII.GetBytes("MessageBox\0");
            for (int i = 0; i + needle.Length <= bytes.Length; i++)
            {
                int j = 0; while (j < needle.Length && bytes[i + j] == needle[j]) j++;
                if (j == needle.Length) return true;
            }
            return false;
        }
        static List<T> Under<T>(DependencyObject root) where T : DependencyObject
        {
            var r = new List<T>(); var todo = new Stack<DependencyObject>(); todo.Push(root);
            while (todo.Count > 0)
            {
                var o = todo.Pop(); if (o is T && o != root) r.Add((T)o);
                foreach (var c in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>()) todo.Push(c);
            }
            return r;
        }
        class NoSource : PresentationSource   // a key event needs an input source; the card only reads the key
        {
            Visual root;
            public override Visual RootVisual { get { return root; } set { root = value; } }
            public override bool IsDisposed { get { return false; } }
            protected override CompositionTarget GetCompositionTargetCore() { return null; }
        }

        public string DialogChecks(string dir)
        {
            var lines = new List<string>(); int pass = 0, fail = 0;
            Action<bool, string> ok = (cond, name) => { if (cond) pass++; else fail++; lines.Add((cond ? "ok   " : "FAIL ") + name); };
            var tag = Look.IsLight ? "-light" : "-dark";
            var keepShown = HallowDialog.Shown; var keepOff = HallowDialog.Offscreen;
            try
            {
                var src = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "src");
                if (Directory.Exists(src)) { var hits = MessageBoxUses(src); ok(hits.Count == 0, "no Windows message box call in src (" + (hits.Count == 0 ? "none" : string.Join(", ", hits)) + ")"); }
                else ok(false, "src folder next to the exe (run --snap from the repo): " + src);
                ok(!ExeRefersToMsgBoxType(), "the exe doesn't reference MessageBox at all");

                HallowDialog.Offscreen = true;
                int seen = 0, forced = 0; HallowDialog last = null;
                // answer: a button index, or -1 when it answered by itself (a key); still waiting after that = closed safely and counted
                Func<Func<HallowDialog, int>, Func<int>, int> run = (answer, show) =>
                {
                    HallowDialog.Shown = d => { seen++; last = d; int a = answer(d); if (a >= 0) d.Press(a); if (d.Waiting) { forced++; d.Cancel(); } };
                    try { return show(); } finally { HallowDialog.Shown = null; }
                };
                Func<HallowDialog, Key, bool> key = (d, k) =>
                {
                    var e = new KeyEventArgs(Keyboard.PrimaryDevice, new NoSource(), 0, k) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
                    d.Card.RaiseEvent(e); return e.Handled;
                };
                Func<int> del = () => HallowDialog.Confirm(this, "Delete the \"Streaming\" profile and switch to \"Default\"?", "Its levels, presets, app choices and EQ are deleted - this can't be undone.", "Delete for good", "Cancel", true) ? 1 : 0;
                ok(run(d => 0, del) == 1, "Confirm: Delete for good -> true");
                ok(run(d => 1, del) == 0, "Confirm: Cancel -> false");
                bool h = false; ok(run(d => { h = key(d, Key.Escape); return -1; }, del) == 0 && h && forced == 0, "Esc -> Cancel (false)");
                ok(run(d => { key(d, Key.Enter); return -1; }, del) == 0 && forced == 0, "Enter with nothing focused -> Cancel, never the delete");
                ok(last != null && !last.InWindow && last.Danger && ((SolidColorBrush)last.Buttons[0].Background).Color == HallowDialog.Red, "inside the mixer window, the delete button red");
                var layer = last.Card.Parent as Grid; var root = (Grid)Content;
                ok(layer != null && layer.Margin.Left == -root.Margin.Left && layer.Margin.Top == -root.Margin.Top && layer.Parent == null, "the dimmed layer covered the window's padding too, and went away after");
                ok(root.Children.OfType<UIElement>().All(c => c.IsEnabled), "the mixer is switched back on after the answer");
                ok(run(d => 0, () => { HallowDialog.Info(this, "Hallow Mixer didn't take the command", "Made-up note."); return 3; }) == 3 && last.Labels.Length == 1, "Info: one button");

                // the real Forget buttons: they ask first, and Cancel changes nothing
                var aw = new AppsWindow(eng, () => { });
                var forgets = Under<Button>(aw).Where(b => (b.Content as string) == "Forget").ToList();
                if (forgets.Count > 0)
                {
                    var before = aw.Content; HallowDialog asked = null; int rows = forgets.Count;
                    run(d => { asked = d; Snap.Save(aw, Path.Combine(dir, "dialog-apps-forget" + tag + ".png"), 940, 620); Snap.Save(aw, Path.Combine(dir, "dialog-apps-forget-narrow" + tag + ".png"), 760, 420); return d.Safe; },
                        () => { forgets[0].RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); return 0; });
                    ok(asked != null && asked.Title.StartsWith("Forget ") && asked.Danger && asked.Labels.SequenceEqual(new[] { "Forget", "Cancel" }), "Apps > Forget asks first: \"" + (asked == null ? "-" : asked.Title) + "\" [Forget (red)] [Cancel]");
                    ok(aw.Content == before && Under<Button>(aw).Count(b => (b.Content as string) == "Forget") == rows, "Cancel: the app keeps its rules, and the window its own content");
                }
                else ok(false, "made-up apps to forget in the Apps window");
                var gw = new GamesWindow(eng, () => { });
                var gf = Under<Button>(gw).Where(b => (b.Content as string) == "Forget").ToList();
                if (gf.Count > 0)
                {
                    HallowDialog asked = null;
                    run(d => { asked = d; Snap.Save(gw, Path.Combine(dir, "dialog-games-forget" + tag + ".png"), 760, 600); return d.Safe; }, () => { gf[0].RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); return 0; });
                    ok(asked != null && asked.Title.EndsWith("saved levels and EQ?") && asked.Danger, "Games > Forget asks first: \"" + (asked == null ? "-" : asked.Title) + "\"");
                    ok(Under<Button>(gw).Count(b => (b.Content as string) == "Forget") == gf.Count, "Cancel: the game keeps its levels and EQ");
                }
                else lines.Add("--   no made-up games with saved levels in this snap (Games > Forget not checked)");

                // pictures: the delete-profile question (normal and the smallest window), the update question, the tray / no-window note
                run(d => { Snap.Save(this, Path.Combine(dir, "dialog-delete-profile" + tag + ".png"), 974, 733); Snap.Save(this, Path.Combine(dir, "dialog-delete-profile-min" + tag + ".png"), 884, 561); return d.Safe; }, del);
                run(d => { Snap.Save(this, Path.Combine(dir, "dialog-update" + tag + ".png"), 974, 733); return d.Safe; },
                    () => HallowDialog.Confirm(this, "Install Hallow Mixer v3.31 now?", "It downloads from GitHub, checks the file, and reopens by itself. Your levels and settings are kept.", "Install update", "Not now", false) ? 1 : 0);
                var card = (Border)HallowDialog.Preview(this, "Hallow Mixer didn't take the command", "It's running, but its local connection is off. Turn on Settings > \"Let Hallow Toolkit and its phone dashboard control the mixer\" - shortcuts use the same local connection.", false, "OK");
                card.Margin = new Thickness(0); card.BorderBrush = Look.Line; card.BorderThickness = new Thickness(1);
                Snap.Save(new Window { Background = Brushes.Transparent, Foreground = Foreground, FontFamily = FontFamily, FontSize = 13, Content = card }, Path.Combine(dir, "dialog-window" + tag + ".png"), 440, 0);
            }
            catch (Exception e) { fail++; lines.Add("FAIL exception: " + e); }
            finally { HallowDialog.Shown = keepShown; HallowDialog.Offscreen = keepOff; }
            lines.Add(""); lines.Add(pass + " passed, " + fail + " failed");
            return string.Join("\r\n", lines);
        }
    }
}
