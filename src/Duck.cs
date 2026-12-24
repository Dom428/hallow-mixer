// Hallow Mixer 3.32 - turning "lower the sound when friends talk" off where you notice it, instead of digging in Settings:
//   - "Turn this off" next to the status line while it says ducking lowered something, and per line in the Why? window
//   - the tray menu, the ... (More) menu, Hallow Hub's menu, --duck / --duck-on / --duck-off, /duck and the pipe's "duck"
// Real use: in a game with friends in Discord the volume kept dropping, and the only way out was a switch behind the game.
//   SwitchBox / SwitchToggle: a switch that also works when something other than a mouse or key flips it (screen readers,
//   Voice access, automation). WPF's own only changes how it looks then: no Click, so the setting never changed.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using WF = System.Windows.Forms;

namespace HallowMixer
{
    public class SwitchBox : CheckBox
    {
        internal void Press() { OnClick(); }
        protected override AutomationPeer OnCreateAutomationPeer() { return new Peer(this); }
        class Peer : CheckBoxAutomationPeer, IToggleProvider
        {
            public Peer(SwitchBox o) : base(o) { }
            void IToggleProvider.Toggle() { if (!IsEnabled()) throw new ElementNotEnabledException(); ((SwitchBox)Owner).Press(); }
            ToggleState IToggleProvider.ToggleState { get { return SwitchToggle.StateOf((ToggleButton)Owner); } }
        }
    }
    public class SwitchToggle : ToggleButton
    {
        internal void Press() { OnClick(); }
        internal static ToggleState StateOf(ToggleButton b) { return b.IsChecked == true ? ToggleState.On : b.IsChecked == false ? ToggleState.Off : ToggleState.Indeterminate; }
        protected override AutomationPeer OnCreateAutomationPeer() { return new Peer(this); }
        class Peer : ToggleButtonAutomationPeer, IToggleProvider
        {
            public Peer(SwitchToggle o) : base(o) { }
            void IToggleProvider.Toggle() { if (!IsEnabled()) throw new ElementNotEnabledException(); ((SwitchToggle)Owner).Press(); }
            ToggleState IToggleProvider.ToggleState { get { return StateOf((ToggleButton)Owner); } }
        }
    }

    public partial class MixerWindow
    {
        public const string DuckLabel = "Lower sound when friends talk";
        Button duckOff; WF.ToolStripMenuItem trayDuck;

        // on / byPercent: null = leave it as it is
        public string SetDuck(bool? on, int? byPercent)
        {
            if (byPercent.HasValue) eng.S.DuckAmount = Math.Max(10, Math.Min(90, (int)Math.Round(byPercent.Value / 5.0) * 5));
            if (on.HasValue) eng.S.DuckOnChat = on.Value;
            if (on.HasValue || byPercent.HasValue) { eng.S.Save(); RebuildSettings(); }
            var msg = DuckText(); Status(msg + "."); UpdateDuckUi();
            return msg;
        }
        string DuckText() { return eng.S.DuckOnChat ? "Game, music and media go down " + eng.S.DuckAmount + "% when friends talk" : "Sound stays up when friends talk"; }
        void ToggleDuck() { SetDuck(!eng.S.DuckOnChat, null); Notice(eng.S.DuckOnChat ? "Lower when friends talk: on" : "Lower when friends talk: off", -1); }
        void DuckKindOff(string kind)
        {
            if (kind == "duck-chat") SetDuck(false, null);
            else if (kind == "duck-mic") { eng.S.DuckOnMic = false; eng.S.Save(); RebuildSettings(); Status("Music and media stay up when you talk."); }
        }
        bool DuckKindOn(string kind) { return kind == "duck-chat" ? eng.S.DuckOnChat : kind == "duck-mic" && eng.S.DuckOnMic; }
        void UpdateDuckUi() { if (trayDuck != null) trayDuck.Checked = eng.S.DuckOnChat; }

        // /duck?on=1|0|toggle, /duck?by=30 (percent, 10-90), /duck = just say how it is
        string ApiDuck(Dictionary<string, string> q)
        {
            string v, b; int n; q.TryGetValue("on", out v); q.TryGetValue("by", out b);
            if (v != null && v != "1" && v != "0" && v != "toggle") return "on must be 1, 0 or toggle";
            if (b != null && (!int.TryParse(b, out n) || n < 10 || n > 90)) return "by must be 10-90";
            if (v == null && b == null) return DuckText();
            return SetDuck(v == null ? (bool?)null : v == "1" ? true : v == "0" ? false : !eng.S.DuckOnChat, b == null ? (int?)null : int.Parse(b));
        }

        // the button by the status line: only while the line says ducking just lowered something
        string statusDuckKind;
        Button BuildDuckOffButton()
        {
            duckOff = new Button { Content = "Turn this off", Style = (Style)FindResource("Ghost"), Padding = new Thickness(8, 2, 8, 3), FontSize = 11.5, Margin = new Thickness(8, 6, 0, 0),
                VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed, ToolTip = "Stop lowering the sound for this - Settings turns it back on" };
            duckOff.Click += (s, e) => DuckKindOff(statusDuckKind);
            return duckOff;
        }
        void ShowDuckOff(string kind)
        {
            statusDuckKind = kind;
            if (duckOff != null) duckOff.Visibility = kind != null && DuckKindOn(kind) ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
