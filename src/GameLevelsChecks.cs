// Hallow Mixer 3.33 - checks for GameLevels.cs, part of --snap's quick-checks.txt. Made-up games and streams, frozen settings, no audio.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls.Primitives;

namespace HallowMixer
{
    public partial class MixerWindow
    {
        void GameLevelsChecks(string dir, string tag, Action<bool, string> ok)
        {
            Func<int, int, int, Preset> lv = (game, music, mix) => { var p = new Preset { Name = "x", ChatMix = mix }; foreach (var id in Engine.ChannelIds) p.Volumes[id] = 100; p.Volumes["game"] = game; p.Volumes["music"] = music; return p; };
            var held = new List<string>();
            var r = Engine.NoLouder(lv(100, 100, 0), lv(100, 29, 0), null, held);
            ok(r.Volumes["music"] == 29 && held.Count == 1 && held[0] == "Music 29% (saved: 100%)", "saved Music 100%, playing at 29%: stays 29% - " + string.Join(", ", held));
            held.Clear(); r = Engine.NoLouder(lv(100, 14, 0), lv(100, 40, 0), null, held); ok(r.Volumes["music"] == 14 && held.Count == 0, "a quieter saved level comes back as before");
            held.Clear(); r = Engine.NoLouder(lv(100, 30, 0), lv(100, 14, 0), lv(100, 40, 0), held); ok(r.Volumes["music"] == 30 && held.Count == 0, "game to game: up to your normal level is fine");
            held.Clear(); r = Engine.NoLouder(lv(100, 29, 0), lv(100, 29, 60), null, held); ok(r.Volumes["game"] == 40 && held.Count == 1, "the game/chat balance counts too: Game stays as loud as it was (" + r.Volumes["game"] + "%)");
            held.Clear(); r = Engine.NoLouder(lv(100, 100, 0), lv(100, 0, 0), null, held); ok(r.Volumes["music"] == 0, "music at 0% stays silent");

            // the whole way: a made-up engine and made-up streams
            var e = new Engine(); e.S = new Settings { Channels = Engine.ChannelIds.Select(id => new ChannelState { Id = id, Volume = 100, OutputId = "" }).ToList() }; e.Apps.Clear(); bool fake0 = Engine.FakeApply; Engine.FakeApply = true;
            try
            {
                e.S.PerGame = true; e.S.EqPerGame = false; e.S.GameLevels["cs2"] = lv(100, 100, 0); e.S.GameLevels["quiet"] = lv(100, 10, 0);
                e.Chan("music").Volume = 29;
                var tune = new AppSession { FakeState = 1 }; e.Apps.Add(new MixApp { Key = "spotify", Name = "Spotify", Channel = "music", Sessions = new List<AppSession> { tune } });
                Action<string, string> start = (k, n) => { e.Apps.RemoveAll(a => a.Channel == "game"); if (k != null) e.Apps.Add(new MixApp { Key = k, Name = n, Channel = "game" }); e.CheckGame(); e.Apply(); };
                float loudest = 0; Action<int> ticks = n => { for (int i = 0; i < n; i++) { if (e.UpdateEase()) e.Apply(); loudest = Math.Max(loudest, tune.FakeVolume); } };
                e.Apply(); start("cs2", "Cs2"); ticks(100);
                ok(Math.Abs(tune.FakeVolume - 0.29f) < 0.01f && loudest < 0.295f, "CS2 starts: the song never goes over 29% (loudest " + Math.Round(loudest * 100) + "%)");
                ok(e.HeldLevels != null && e.LevelsNote.Contains("Music 29% (saved: 100%)"), "it says so: " + e.LevelsNote);
                ok(e.S.GameLevels["cs2"].Volumes["music"] == 100, "the saved level isn't thrown away");
                start(null, null); ok(e.HeldLevels == null && e.Chan("music").Volume == 29, "CS2 closes: 29% again, nothing left to use");
                start("cs2", "Cs2"); ok(e.UseHeldLevels() && e.Chan("music").Volume == 100, "Use saved levels: 100%");
                float first = tune.FakeVolume; ticks(10); float mid = tune.FakeVolume; ticks(60);
                ok(first < 0.31f && mid > first && mid < 0.6f && tune.FakeVolume > 0.99f, "... faded in: " + Math.Round(first * 100) + "%, " + Math.Round(mid * 100) + "% after half a second, then " + Math.Round(tune.FakeVolume * 100) + "%");
                start(null, null); ticks(1); ok(Math.Abs(tune.FakeVolume - 0.29f) < 0.01f, "closing it goes down at once");
                start("cs2", "Cs2"); ok(e.HeldLevels == null && e.Chan("music").Volume == 100 && tune.FakeVolume < 0.31f, "next time its levels come back without asking, fading in");
                start(null, null); start("quiet", "Quiet"); ticks(80); ok(Math.Abs(tune.FakeVolume - 0.10f) < 0.01f, "a quiet game turns it down");
                start(null, null); first = tune.FakeVolume; ticks(80); ok(first < 0.12f && Math.Abs(tune.FakeVolume - 0.29f) < 0.01f, "it closes: back up to 29%, fading in");
                e.S.GameLoud.Clear(); start("cs2", "Cs2"); e.Chan("music").Volume = 50; e.NoteLevelsChanged(); ok(e.HeldLevels == null && e.S.GameLevels["cs2"].Volumes["music"] == 50, "moving a fader yourself saves that and drops the offer");
                e.SetGameLevels("cs2", lv(100, 80, 0)); ok(e.S.GameLoud.Contains("cs2") && e.Chan("music").Volume == 80, "levels you set in the Games window count as yours");
                e.ForgetGame("cs2", true, false); ok(!e.S.GameLoud.Contains("cs2"), "Forget forgets that too");
            }
            finally { Engine.FakeApply = fake0; }

            // the button by the status line
            var note0 = eng.LevelsNote; var st0 = status.Text;
            try
            {
                eng.HeldLevels = lv(100, 100, 0); eng.HeldGame = "none"; eng.LevelsNote = "Cs2's saved levels were louder, so Mixer kept Music 29% (saved: 100%).";
                Status(eng.LevelsNote); ok(useHeld.Visibility == Visibility.Visible, "the line offers \"Use saved levels\"");
                Snap.Save(this, Path.Combine(dir, "main-held" + tag + ".png"), 974, 733); Snap.Save(this, Path.Combine(dir, "main-held-min" + tag + ".png"), 884, 561);
                Status("Something else."); ok(useHeld.Visibility == Visibility.Collapsed, "the button goes with the line");
                Status(eng.LevelsNote); useHeld.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); ok(useHeld.Visibility == Visibility.Collapsed && eng.HeldLevels == null, "pressed after the game closed: nothing changes, the button goes");
            }
            finally { eng.DropHeld(); eng.LevelsNote = note0; Status(st0); }
        }
    }
}
