// Hallow Mixer 3.31 - quick controls in the window: Hush (Ctrl+Alt+H, notice bar, tray, More menu, pipe, API), the mic mute
// sound and push-to-talk release delay (Settings > Mic), the keyboard shortcuts sheet (F1, More menu), and the family pipe's
// mute / unmute / level / mic / hush lines. The logic is in QuickKeys.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WF = System.Windows.Forms;

namespace HallowMixer
{
    public partial class MixerWindow
    {
        // ---- Hush: everything but Chat goes quiet; only what Hush muted comes back
        Border hushNotice; TextBlock hushNoticeText; WF.ToolStripMenuItem trayHush;
        Border BuildHushNotice()
        {
            var back = new Button { Content = "Bring sound back", Style = (Style)FindResource("Accent"), ToolTip = "Unmutes what Hush muted (Ctrl+Alt+H does it too)" };
            back.Click += (s, e) => SetHush(false);
            hushNoticeText = new TextBlock();
            hushNotice = Notice("volume-xmark", "#A98BE0", hushNoticeText, back);
            UpdateHushNotice();
            return hushNotice;
        }
        void UpdateHushNotice()
        {
            if (hushNotice == null) return;
            hushNotice.Visibility = eng.S.Hushed ? Visibility.Visible : Visibility.Collapsed;
            // exactly what Hush muted, and (so a red button isn't a surprise) the channels you had muted already
            var already = eng.S.Channels.Where(c => Hush.Hushable(c.Id) && c.Muted && !eng.S.HushMuted.Contains(c.Id)).Select(c => c.Id).ToList();
            hushNoticeText.Text = "Hushed: " + (eng.S.HushMuted.Count == 0 ? "nothing needed muting" : Hush.Names(eng.S.HushMuted) + " muted")
                + (already.Count == 0 || eng.S.HushMuted.Count == 0 ? "" : " (" + Hush.Names(already) + (already.Count == 1 ? " was" : " were") + " already muted)")
                + " - Chat stays on. Ctrl+Alt+H brings it back.";
            if (trayHush != null) trayHush.Checked = eng.S.Hushed;
        }
        public string SetHush(bool on)
        {
            string msg;
            if (on == eng.S.Hushed) msg = on ? "Already hushed" : "Not hushed";
            else if (on)
            {
                eng.S.HushMuted = Hush.On(eng.S.Channels); eng.S.Hushed = true;
                msg = "Hushed: " + (eng.S.HushMuted.Count == 0 ? "everything but Chat was muted already" : Hush.Names(eng.S.HushMuted) + " muted") + " - Chat stays on";
            }
            else
            {
                var back = Hush.Off(eng.S.Channels, eng.S.HushMuted); eng.S.Hushed = false; eng.S.HushMuted = new List<string>();
                msg = back.Count == 0 ? "Hush off" : "Sound back: " + Hush.Names(back);
            }
            eng.Apply(); LoadValues(); eng.S.Save();
            UpdateHushNotice(); Status(msg + ".");
            return msg;
        }
        void ToggleHush()
        {
            SetHush(!eng.S.Hushed);
            Notice(eng.S.Hushed ? "Hushed  -  only Chat" : "Sound back", -1);
        }
        string ApiHush(Dictionary<string, string> q)
        {
            string v; q.TryGetValue("on", out v);
            return SetHush(v == "1" ? true : v == "0" ? false : !eng.S.Hushed);
        }

        // ---- family pipe: mute / unmute / level / mic / hush (the same commands as the local API and Stream Deck shortcuts)
        static readonly string[] ApiFailures = { "unknown channel", "missing v or d", "no mic" };
        public string FamilyControl(string verb, string arg)
        {
            string path; Dictionary<string, string> q;
            var err = PipeCommands.Parse(verb, arg, out path, out q);
            if (err != null) return "error " + err;
            var msg = ApiDo(path, q);
            if (msg == null || ApiFailures.Contains(msg)) return "error " + (msg ?? "unknown command");
            var ans = new Dictionary<string, object> { { "msg", msg }, { "hushed", eng.S.Hushed } };
            if (path == "/duck") { ans["duckOnChat"] = eng.S.DuckOnChat; ans["duckAmount"] = eng.S.DuckAmount; }   // v3.32
            return "ok " + new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(ans);
        }

        // ---- Settings > Mic: the mute sound and push-to-talk release delay (under the Mic mode row)
        UIElement BuildQuickMicSettings()
        {
            var sp = new StackPanel();
            var cue = new SwitchBox { Content = new TextBlock { Text = "Play a short sound when my mic mutes or unmutes (hotkey, tray, phone, the Mic strip - not push-to-talk)", TextWrapping = TextWrapping.Wrap },
                IsChecked = eng.S.MicSounds, Style = (Style)FindResource("Switch") };
            System.Windows.Automation.AutomationProperties.SetName(cue, "Mic mute sound");
            cue.Click += (s, e) => { eng.S.MicSounds = cue.IsChecked == true; eng.S.Save(); if (eng.S.MicSounds) MicCue.Play(false); };
            var row = new DockPanel { Margin = new Thickness(52, 2, 0, 6) };
            var lbl = new TextBlock { Width = 150, Foreground = Look.Muted, VerticalAlignment = VerticalAlignment.Center };
            var sl = new Slider { Style = (Style)FindResource("HFader"), Minimum = 0, Maximum = MicKeys.MaxTail, Value = MicKeys.Tail(eng.S.PttTailMs), Foreground = Accent.Brush, VerticalAlignment = VerticalAlignment.Center,
                ToolTip = "How long your mic stays on after you let go of the push-to-talk key, so your last word isn't cut off" };
            System.Windows.Automation.AutomationProperties.SetName(sl, "Push-to-talk release delay");
            Action upd = () => { lbl.Text = "Release delay " + eng.S.PttTailMs + " ms"; row.IsEnabled = (eng.S.MicMode ?? "off") == "ptt"; row.Opacity = row.IsEnabled ? 1 : 0.55; };
            sl.ValueChanged += (s, e) => { eng.S.PttTailMs = MicKeys.Tail((int)Math.Round(sl.Value / 50) * 50); upd(); dirty = true; };
            DockPanel.SetDock(lbl, Dock.Left); row.Children.Add(lbl); row.Children.Add(sl);
            pttDelayRow = upd;
            upd();
            sp.Children.Add(row);
            sp.Children.Add(cue);
            return sp;
        }
        Action pttDelayRow;   // greys the release delay out unless push-to-talk is on

        // ---- keyboard shortcuts sheet (F1, More menu): every hotkey and whether it works right now
        public Window ShortcutsWindow()
        {
            var w = new Window { Title = "Hallow Mixer - keyboard shortcuts", Width = 600, SizeToContent = SizeToContent.Height, MaxHeight = 680, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Look.Panel, Foreground = Look.Text, ResizeMode = ResizeMode.CanResize, FontFamily = FontFamily, FontSize = 12.5 };
            var sp = new StackPanel { Margin = new Thickness(20, 16, 20, 16) };
            sp.Children.Add(new TextBlock { Text = "Keyboard shortcuts", FontSize = 17, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
            sp.Children.Add(new TextBlock { Text = "They work everywhere - also inside a game - while Hallow Mixer runs (in the window or the tray).", Foreground = Look.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) });
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(170) }); g.ColumnDefinitions.Add(new ColumnDefinition());
            int r = 0;
            foreach (var row in Shortcuts.Rows(eng.S, KeysOff(), KeyName(eng.S.PttKey)))
            {
                g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var key = new Border { Background = Look.PanelHi, CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 2, 8, 3), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 12, 8),
                    Child = new TextBlock { Text = row.Keys, FontFamily = new FontFamily("Segoe UI Semibold"), FontSize = 12, Foreground = row.State == "on" ? Look.Text : Look.Muted } };
                Grid.SetRow(key, r); g.Children.Add(key);
                var what = new StackPanel { Margin = new Thickness(0, 2, 0, 8) };
                what.Children.Add(new TextBlock { Text = row.What, TextWrapping = TextWrapping.Wrap, Foreground = row.State == "on" ? Look.Text : Look.Muted });
                if (row.Note != null)
                    what.Children.Add(new TextBlock { Text = row.Note, TextWrapping = TextWrapping.Wrap, FontSize = 11.5, Margin = new Thickness(0, 1, 0, 0),
                        Foreground = row.State == "taken" ? Look.Ink(Color.FromRgb(0xF0, 0x78, 0x20)) : Look.Muted });
                Grid.SetRow(what, r); Grid.SetColumn(what, 1); g.Children.Add(what);
                r++;
            }
            sp.Children.Add(new ScrollViewer { Content = g, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 520 });
            sp.Children.Add(new TextBlock { Text = "Turn Ctrl+Alt+O, the preset keys and push-to-talk on or off in Settings. Hallow Keys, a Stream Deck or a script can do the same over the family pipe (mute, level, mic, hush).", Foreground = Look.Muted, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
            var close = new Button { Content = "Close", Style = (Style)FindResource("Btn"), HorizontalAlignment = HorizontalAlignment.Right, Padding = new Thickness(14, 3, 14, 4), Margin = new Thickness(0, 12, 0, 0), IsCancel = true };
            close.Click += (s, e) => w.Close(); sp.Children.Add(close);
            w.Content = sp;
            return w;
        }
        void ShowShortcuts() { var w = ShortcutsWindow(); try { w.Owner = this; } catch { } w.Show(); }
        void HookQuickKeys()
        {
            PreviewKeyDown += (s, e) => { if (e.Key == Key.F1 && Keyboard.Modifiers == ModifierKeys.None) { ShowShortcuts(); e.Handled = true; } };
        }
    }
}
