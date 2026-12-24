// Hallow Mixer 3.32 - checks for Duck.cs, part of --snap's quick-checks.txt. Made-up data, frozen settings, no audio.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace HallowMixer
{
    public partial class MixerWindow
    {
        static IToggleProvider Flip(UIElement e) { return (IToggleProvider)UIElementAutomationPeer.CreatePeerForElement(e).GetPattern(PatternInterface.Toggle); }
        void DuckChecks(string dir, string tag, Action<bool, string> ok)
        {
            bool chat0 = eng.S.DuckOnChat, mic0 = eng.S.DuckOnMic; int amt0 = eng.S.DuckAmount;
            Func<CheckBox> sw = () => Under<CheckBox>(settingsPanel).First(c => c.Content is TextBlock && ((TextBlock)c.Content).Text.StartsWith("Turn game, music and media down when"));
            try
            {
                // switches flipped by a screen reader / automation
                int clicks = 0; var plain = new CheckBox(); plain.Click += (s, e) => clicks++; Flip(plain).Toggle();
                ok(plain.IsChecked == true && clicks == 0, "WPF's own switch, flipped by automation, looks on but never says so (the bug)");
                clicks = 0; var box = new SwitchBox(); box.Click += (s, e) => clicks++; Flip(box).Toggle();
                ok(box.IsChecked == true && clicks == 1 && Flip(box).ToggleState == ToggleState.On, "SwitchBox: flips once and says so");
                clicks = 0; var tb = new SwitchToggle(); tb.Click += (s, e) => clicks++; Flip(tb).Toggle(); Flip(tb).Toggle();
                ok(tb.IsChecked == false && clicks == 2 && Flip(tb).ToggleState == ToggleState.Off, "SwitchToggle: on, then off again");
                bool threw = false; box.IsEnabled = false; try { Flip(box).Toggle(); } catch (ElementNotEnabledException) { threw = true; }
                ok(threw && box.IsChecked == true, "a greyed-out switch can't be flipped");
                var odd = Under<ToggleButton>(this).Where(t => t.GetType() == typeof(CheckBox) || t.GetType() == typeof(ToggleButton)).ToList();
                ok(odd.Count == 0, "every switch in the window is the working kind (" + odd.Count + " plain ones)");

                eng.S.DuckOnChat = true; eng.S.DuckAmount = 50; RebuildSettings();
                Flip(sw()).Toggle(); ok(!eng.S.DuckOnChat, "Settings: flipping the switch by automation turns lowering off");
                Flip(sw()).Toggle(); ok(eng.S.DuckOnChat, "... and on again");

                // pipe, API, command line
                var r = FamilyAnswer("duck"); ok(r.StartsWith("ok ") && r.Contains("\"duckOnChat\":true") && r.Contains("\"duckAmount\":50") && eng.S.DuckOnChat, "pipe \"duck\" only answers: " + r);
                r = FamilyAnswer("duck off"); ok(r.Contains("\"duckOnChat\":false") && !eng.S.DuckOnChat && sw().IsChecked == false, "pipe \"duck off\": off, and Settings shows it");
                FamilyAnswer("duck off"); ok(!eng.S.DuckOnChat, "\"duck off\" twice stays off");
                ok(FamilyAnswer("duck status").Contains("\"duckOnChat\":false") && ApiState().Contains("\"duckOnChat\":false") && ApiState().Contains("\"duckAmount\":50"), "status carries duckOnChat and duckAmount");
                FamilyAnswer("duck toggle"); ok(eng.S.DuckOnChat, "pipe \"duck toggle\"");
                FamilyAnswer("duck on"); FamilyAnswer("duck 20"); ok(eng.S.DuckOnChat && eng.S.DuckAmount == 20, "pipe \"duck 20\": down by 20%, still on");
                ok(FamilyAnswer("duck 95").StartsWith("error") && FamilyAnswer("duck maybe").StartsWith("error") && FamilyAnswer("duck on off").StartsWith("error") && eng.S.DuckAmount == 20 && eng.S.DuckOnChat, "95, \"maybe\" and two words: refused, nothing changes");
                ApiDo("/duck", new Dictionary<string, string> { { "on", "0" } }); ok(!eng.S.DuckOnChat, "local API /duck?on=0");
                var c = Cli.Parse(new[] { "--duck-off", "--duck-on", "--duck" }); ok(c.Count == 3 && c.All(x => x.Path == "/duck") && c[0].Query["on"] == "0" && c[1].Query["on"] == "1" && c[2].Query["on"] == "toggle", "--duck-off / --duck-on / --duck");
                eng.S.DuckAmount = 50; FamilyAnswer("duck on");
                var m = FamilyAnswer("menu"); ok(m.Contains("\"id\":\"duck\""), "Hub's menu has it");
                FamilyAnswer("invoke duck"); ok(!eng.S.DuckOnChat, "Hub \"invoke duck\" switches it");

                // the engine really stops
                var t0 = new DateTime(2026, 12, 23, 15, 46, 0, DateTimeKind.Utc); float d0 = eng.DuckChat; eng.DuckChat = 0.5f;
                for (int i = 0; i < 200; i++) eng.UpdateDuck(0f, 0f, t0.AddMilliseconds(i * 50));
                ok(eng.DuckChat == 1f, "with it off, sound that was down comes back up to full"); eng.DuckChat = d0;

                // the status line's button
                eng.S.DuckOnChat = true; Status("Game, music and media lowered 50% - someone talked in Chat (Discord)."); ShowDuckOff("duck-chat");
                ok(duckOff.Visibility == Visibility.Visible, "the status line offers \"Turn this off\" while it says why");
                Snap.Save(this, Path.Combine(dir, "main-duck-off" + tag + ".png"), 974, 733); Snap.Save(this, Path.Combine(dir, "main-duck-off-min" + tag + ".png"), 884, 561);
                duckOff.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                ok(!eng.S.DuckOnChat && duckOff.Visibility == Visibility.Collapsed && status.Text.StartsWith("Sound stays up"), "one click: off, the button goes, the line says so");
                ShowDuckOff("duck-chat"); ok(duckOff.Visibility == Visibility.Collapsed, "no button when it's off already");
                eng.S.DuckOnMic = true; ShowDuckOff("duck-mic"); ok(duckOff.Visibility == Visibility.Visible, "also for \"when I talk\"");
                duckOff.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); ok(!eng.S.DuckOnMic, "... and it turns that one off");
                ShowDuckOff("smart-volume"); ok(duckOff.Visibility == Visibility.Collapsed, "not for other reasons");

                // Why? window: one button per kind
                eng.S.DuckOnChat = true; AutoLog.Note("duck-chat", "Game, music and media lowered 50% - someone talked in Chat (Discord)."); AutoLog.Note("duck-chat", "Game, music and media lowered 50% - someone talked in Chat (Discord).");
                var w = WhyWindow(); var offs = Under<Button>(w).Where(x => (x.Content as string) == "Turn off").ToList();
                Snap.Save(w, Path.Combine(dir, "why-off" + tag + ".png"), 620, 0);
                ok(offs.Count == 1, "Why?: the newest line has Turn off, older ones don't repeat it (" + offs.Count + ")");
                offs[0].RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); ok(!eng.S.DuckOnChat && !offs[0].IsEnabled, "Why?: one click turns it off");
            }
            finally { eng.S.DuckOnChat = chat0; eng.S.DuckOnMic = mic0; eng.S.DuckAmount = amt0; RebuildSettings(); UpdateDuckUi(); ShowDuckOff(null); }
        }
    }
}
