// Hallow Mixer 3.34 - checks for GameSound.cs, part of --snap's quick-checks.txt. Made-up games and headset, frozen settings, no audio, no EQ file.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Windows;
using System.Windows.Controls.Primitives;

namespace HallowMixer
{
    public partial class MixerWindow
    {
        void GameSoundChecks(string dir, string tag, Action<bool, string> ok)
        {
            // the presets
            var all = GameSounds.Groups.SelectMany(g => g.Item3).ToList();
            ok(all.Count == PEq.OutPresets.Count && all.Distinct().Count() == all.Count && all.All(PEq.OutPresets.ContainsKey), all.Count + " presets, each in one group");
            ok(PEq.OutPresets.All(p => p.Value.Length <= 10 && p.Value.All(b => b.Freq >= 20 && b.Freq <= 20000 && Math.Abs(b.Gain) <= 6 && b.Q >= 0.3 && b.Q <= 10)), "no extreme boosts or cuts");
            var loud = PEq.OutPresets.Where(p => PEq.MaxBoost(p.Value) > 8).Select(p => p.Key).ToList(); ok(loud.Count == 0, "no curve goes over +8 dB " + string.Join(", ", loud));
            ok(PEq.OutPresets.Select(p => string.Join("/", p.Value.Select(PEq.Line))).Distinct().Count() == PEq.OutPresets.Count, "no two presets are the same");
            ok(GameSounds.Matched.All(PEq.OutPresets.ContainsKey), "every matched preset exists");

            // names
            Action<string, string, string> m = (k, n, want) => ok(GameSounds.For(k, n) == want, k + " -> " + (want ?? "nothing") + (GameSounds.For(k, n) == want ? "" : " but got " + GameSounds.For(k, n)));
            m("cs2", "Cs2", "CS2"); m("deltaforceclient-win64-shipping", "Delta Force", "Delta Force"); m("discovery-d", "THE FINALS", "THE FINALS"); m("overwatch", "Overwatch", "Overwatch 2"); m("lethal company", "Lethal Company", "Horror");
            m("stardew valley", "Stardew Valley", "Minecraft & building"); m("splitfiction", "Split Fiction", "Co-op & party"); m("rainbowsix_vulkan", null, "Rainbow Six Siege"); m("javaw", "Minecraft", "Minecraft & building"); m("r5apex_dx12", "", "Apex Legends"); m("forzahorizon5", null, "Racing");
            m("code", "Visual Studio Code", null); m("tbs_browser", "Tbs_browser", null); m("reports", "Reports", null); m("wowza", "Wowza", null); m("", "", null); m("unknowngame", "Some Game", null);

            // the whole way, on a made-up engine and headset
            var e = new Engine(); var dev = new AudioDevice { Id = "{0.0.0.00000000}.{test}", Name = "Test headset" }; bool reach = true;
            e.S = new Settings { Channels = Engine.ChannelIds.Select(id => new ChannelState { Id = id, Volume = 100, OutputId = "" }).ToList(), PerGame = false, EqPerGame = true };
            e.Apps.Clear(); e.GameDevice = () => dev; e.EqReady = id => reach;
            e.S.Eq[dev.Id] = new EqState { Name = dev.Name, On = true, Preset = "Voice clarity", Gains = (int[])Eq.OutPresets["Voice clarity"].Clone(), Space = 2 };
            e.S.Eq["mic"] = new EqState { Name = "Mic", Capture = true, On = true, Preset = "Warm" };
            Func<EqState> on = () => e.S.Eq[dev.Id];
            Action<string, string> start = (k, n) => { e.Apps.RemoveAll(a => a.Channel == "game"); if (k != null) e.Apps.Add(new MixApp { Key = k, Name = n, Channel = "game" }); e.CheckGame(); };
            start("cs2", "Cs2"); ok(e.Offer != null && e.Offer.Preset == "CS2" && on().Preset == "Voice clarity" && e.S.GameEq.Count == 0, "CS2 starts: offered, nothing changed yet");
            start(null, null); ok(e.Offer != null, "closed without an answer: the offer waits");
            e.AnswerOffer(true); ok(e.S.GameEq.ContainsKey("cs2") && on().Preset == "Voice clarity" && e.Offer == null, "yes after it closed: saved for next time, your EQ stays on");
            start("cs2", "Cs2"); ok(on().Preset == "CS2" && on().Param && on().Space == 2 && e.Offer == null && e.S.Eq["mic"].Preset == "Warm", "next start: the CS2 sound is on, headphone space and the mic untouched, not asked again");
            ok(e.S.EqNormal != null && e.S.EqNormal[dev.Id].Preset == "Voice clarity", "your own EQ is in the settings meanwhile");
            start(null, null); ok(on().Preset == "Voice clarity" && !on().Param && e.S.EqNormal == null, "closed: yours is back");
            start("deltaforceclient-win64-shipping", "Delta Force"); e.AnswerOffer(true); ok(on().Preset == "Delta Force", "yes while it runs: heard at once");
            start("cs2", "Cs2"); ok(on().Preset == "CS2", "game to game: the other sound"); start("overwatch", "Overwatch"); ok(on().Preset == "Voice clarity" && e.Offer != null, "a game without its own: your EQ, and an offer");
            e.AnswerOffer(false); start(null, null); start("overwatch", "Overwatch"); ok(e.Offer == null && !e.S.GameEq.ContainsKey("overwatch"), "No thanks is remembered");
            ok(e.SetGameSound("overwatch", "Horror") && on().Preset == "Horror" && e.GameSoundOf("overwatch") == "Horror", "the Games window can still give it one");
            on().PBands[0].Gain = 1; on().Preset = "Custom"; e.NoteEqChanged(); ok(e.GameSoundOf("overwatch") == "", "changed by hand: its own EQ");
            e.SetGameSound("overwatch", null); ok(on().Preset == "Voice clarity" && e.GameSoundOf("overwatch") == null, "back to your normal EQ");
            ok(PEq.OutPresets["Horror"][0].Gain == 2, "changing it by hand leaves the preset alone");
            start(null, null);

            // cut off mid-game
            start("cs2", "Cs2"); Settings again;
            using (var ms = new MemoryStream()) { var js = new DataContractJsonSerializer(typeof(Settings)); js.WriteObject(ms, e.S); ms.Position = 0; again = (Settings)js.ReadObject(ms); }
            var e2 = new Engine { S = again, GameDevice = () => dev, EqReady = id => true }; ok(e2.S.Eq[dev.Id].Preset == "CS2", "a crash mid-game leaves the game's sound in the settings");
            e2.EndGameEq(); ok(e2.S.Eq[dev.Id].Preset == "Voice clarity" && e2.S.EqNormal == null && e2.S.Eq["mic"].Preset == "Warm", "... the next start puts yours back");
            e.SetEqPerGame(false); ok(on().Preset == "Voice clarity" && e.S.EqNormal == null, "\"EQ follows the game\" off mid-game: yours is back"); e.SetEqPerGame(true); ok(on().Preset == "CS2", "... on again: the game's"); start(null, null); ok(on().Preset == "Voice clarity", "... closed: yours");

            ok(Eq.HasApo(new object[] { 5, "x", "{EACD2258-FCAC-4FF4-B36D-419E924A6D79}" }) && Eq.HasApo(new object[] { new[] { "{a}", "{ec1cc9ce-faed-4822-828a-82a81a6f018f}" } }) && !Eq.HasApo(new object[] { null, "{C18E2F7E-933D-4965-B7D1-1EEF228D2AF3}", new string[0] }), "Equalizer APO is recognised in a device's effect list");

            // when not to ask
            reach = false; start("r5apex", "Apex Legends"); ok(e.Offer == null, "EQ engine not on this headset: no offer"); reach = true; start(null, null);
            e.S.SuggestSound = false; start("r5apex", "Apex Legends"); ok(e.Offer == null, "offers off: no offer"); e.S.SuggestSound = true; start(null, null);
            e.GameDevice = () => null; start("r5apex", "Apex Legends"); ok(e.Offer == null && !e.SetGameSound("r5apex", "Apex Legends"), "no headset: no offer, and it says so"); start(null, null);
            var old = new Settings(); ok(old.SuggestSound && old.SoundAsked != null && old.EqNormal == null, "offers are on by default");
            using (var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("{\"ChatMix\":10}"))) old = (Settings)new DataContractJsonSerializer(typeof(Settings)).ReadObject(ms); ok(old.SuggestSound && old.SoundAsked != null, "a 3.33 settings file reads with the same defaults");

            // the bar, the Games window and the EQ window
            var st0 = status.Text; var gd = eng.GameDevice; bool pg = eng.S.EqPerGame; var lv0 = eng.S.GameLevels; var eq0 = eng.S.GameEq; var asked0 = eng.S.SoundAsked; var cg = eng.CurrentGame;
            try
            {
                eng.GameDevice = () => dev; eng.S.EqPerGame = true; eng.S.GameEq = new Dictionary<string, Dictionary<string, EqState>>(); eng.S.SoundAsked = new List<string>(); eng.S.GameLevels = new Dictionary<string, Preset> { { "cs2", eng.CurrentLevels("Cs2") }, { "ittakestwo", eng.CurrentLevels("It Takes Two") }, { "somegame", eng.CurrentLevels("Some Game") } };
                eng.Offer = new Engine.SoundOffer { Key = "cs2", Name = "Cs2", Preset = "CS2" }; UpdateSoundNotice(); ok(soundNotice.Visibility == Visibility.Visible && soundText.Text.Contains("CS2 sound for Cs2"), "the bar: " + soundText.Text);
                Snap.Save(this, Path.Combine(dir, "main-sound" + tag + ".png"), 974, 733); Snap.Save(this, Path.Combine(dir, "main-sound-min" + tag + ".png"), 884, 561);
                soundYes.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); ok(eng.S.GameEq.ContainsKey("cs2") && soundNotice.Visibility == Visibility.Collapsed && status.Text.StartsWith("The CS2 sound"), "Use it: " + status.Text);
                Snap.Save(new GamesWindow(eng, () => { }), Path.Combine(dir, "games-sound" + tag + ".png"), 760, 640);
                eng.Offer = new Engine.SoundOffer { Key = "somegame", Name = "Some Game", Preset = "Racing" }; UpdateSoundNotice(); soundNo.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); ok(eng.S.SoundAsked.Contains("somegame") && !eng.S.GameEq.ContainsKey("somegame"), "No thanks: " + status.Text);
            }
            finally { eng.Offer = null; eng.GameDevice = gd; eng.S.EqPerGame = pg; eng.S.GameLevels = lv0; eng.S.GameEq = eq0; eng.S.SoundAsked = asked0; UpdateSoundNotice(); Status(st0); }
            var eqs = new Settings();
            { var w = new EqWindow(eqs); try { w.ShowApo(true, true, "Headphones (A50 Game)"); Snap.Save(w, Path.Combine(dir, "eq-missing" + tag + ".png"), 640, 0); } finally { w.Close(); } }
            foreach (var g in GameSounds.Groups) { var w = new EqWindow(eqs); try { w.SnapGroup(g.Item1); Snap.Save(w, Path.Combine(dir, "eq-" + g.Item1.Split(' ')[0].ToLowerInvariant() + tag + ".png"), 640, 0); } finally { w.Close(); } }
        }
    }
}
