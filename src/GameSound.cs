// Hallow Mixer 3.34 - a sound for each game: the first time a game that has a fitting preset starts, a bar in the mixer offers it.
//   - nothing changes until you say yes; No thanks is remembered for that game, and the offer waits if you were busy playing
//   - yes gives the game its own headset EQ (EQ follows the game): it comes on when the game starts, your own EQ is back when it closes
//   - the Games window picks a sound for any game, any time
//   - your own EQ is kept in the settings while a game's is on, so it also comes back after a crash or a restart mid-game
// Matching goes by the game's process name (or the name its exe gives itself) - no game file is opened and nothing is sent anywhere.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace HallowMixer
{
    public static class GameSounds
    {
        // the EQ window's groups; every PEq.OutPresets name is in exactly one
        public static readonly Tuple<string, string, string[]>[] Groups = {
            Tuple.Create("Shooters", "lifts footsteps and reloads and trims boomy lows", new[] { "Valorant", "CS2", "Apex Legends", "Fortnite", "Call of Duty", "Battlefield", "Rainbow Six Siege", "Marvel Rivals", "Overwatch 2", "Delta Force", "THE FINALS", "ARC Raiders",
                "PUBG", "Tarkov", "Hunt: Showdown", "Rust & DayZ", "Halo", "Destiny 2", "Helldivers 2" }),
            Tuple.Create("Other games", "fits this kind of game", new[] { "MOBA", "MMO & RPG", "Story games", "Souls games", "Open world", "Horror", "Minecraft & building", "Co-op & party", "Racing", "Fighting games", "Sports" }),
            Tuple.Create("Music & film", "for listening", new[] { "Music V-shape", "Warm & easy", "Movie night", "Late night", "Voices & podcasts" }) };
        public static Tuple<string, string, string[]> GroupOf(string preset) { return Groups.FirstOrDefault(g => g.Item3.Contains(preset)) ?? Groups[0]; }

        // preset -> process names, letters and digits only; * at the end = starts with. Only names long enough to mean one game get a *.
        static readonly Dictionary<string, string> Games = new Dictionary<string, string> {
            { "Valorant", "valorantwin64shipping valorant" }, { "CS2", "cs2 csgo counterstrike2" }, { "Apex Legends", "r5apex r5apexdx12 apexlegends" }, { "Fortnite", "fortniteclient* fortnite" },
            { "Call of Duty", "cod cod22cod cod23cod cod24cod cod25cod modernwarfare blackops3 blackops4 blackopscoldwar callofduty*" }, { "Battlefield", "bf1 bf4 bfv bf6 bf2042 battlefield*" },
            { "Rainbow Six Siege", "rainbowsix* tomclancysrainbowsix*" }, { "Marvel Rivals", "marvelwin64shipping marvelrivals*" }, { "Overwatch 2", "overwatch overwatch2" }, { "Delta Force", "deltaforceclient* deltaforce" },
            { "THE FINALS", "discovery discoveryd thefinals" }, { "ARC Raiders", "pioneergame arcraiders" }, { "PUBG", "tslgame pubg pubgbattlegrounds" }, { "Tarkov", "escapefromtarkov*" }, { "Hunt: Showdown", "huntgame huntshowdown*" },
            { "Rust & DayZ", "rustclient dayz dayzx64" }, { "Halo", "haloinfinite mccwin64shipping halothemasterchiefcollection" }, { "Destiny 2", "destiny2" }, { "Helldivers 2", "helldivers2" },
            { "MOBA", "leagueoflegends dota2 smite smite2 deadlock" }, { "MMO & RPG", "wow wowclassic worldofwarcraft ffxivdx11 eso64 gw264 diabloiv bg3 bg3dx11 baldursgate3 pathofexile* lostark" },
            { "Story games", "witcher3 thewitcher3 cyberpunk2077 hogwartslegacy sottr rottr hades hades2 clairobscur*" }, { "Souls games", "eldenring nightreign eldenringnightreign darksoulsiii darksoulsii darksoulsremastered sekiro armoredcore6" },
            { "Open world", "gta5 gta5enhanced gtav grandtheftauto* rdr2 reddeadredemption2 fivem*" }, { "Horror", "phasmophobia deadbydaylight* lethalcompany repo totclientwin64shipping sonsoftheforest theforest contentwarning" },
            { "Minecraft & building", "minecraft minecraftwindows minecraftbedrock* terraria valheim palworld* satisfactory* factorio stardewvalley" },
            { "Co-op & party", "ittakestwo splitfiction awayout partyanimals pummelparty amongus fallguys* actnormal overcooked* humanfallflat" },
            { "Racing", "forzahorizon* forzamotorsport* assettocorsa* acs trackmania dirtrally*" }, { "Fighting games", "streetfighter* tekken* polariswin64shipping mortalkombat* guiltygear* brawlhalla" },
            { "Sports", "rocketleague fc24 fc25 fc26 nba2k* madden* easportsfc*" } };
        static string Plain(string s) { var b = new StringBuilder(); foreach (var c in (s ?? "").ToLowerInvariant()) if (char.IsLetterOrDigit(c)) b.Append(c); return b.ToString(); }
        static bool Fits(string plain, string pattern) { return pattern.EndsWith("*") ? plain.StartsWith(pattern.Substring(0, pattern.Length - 1), StringComparison.Ordinal) : plain == pattern; }
        // the preset for a game, null = none fits. The process name counts first, then the name the exe gives itself.
        public static string For(string key, string name)
        {
            foreach (var n in new[] { Plain(key), Plain(name) })
                if (n.Length > 0) foreach (var kv in Games) if (kv.Value.Split(' ').Any(p => Fits(n, p))) return kv.Key;
            return null;
        }
        public static IEnumerable<string> Matched { get { return Games.Keys; } }
    }

    public partial class Engine
    {
        public class SoundOffer { public string Key, Name, Preset; }
        public SoundOffer Offer;                              // waiting for your yes or no; stays after the game closes
        public Func<AudioDevice> GameDevice = RealGameDevice; // tests put a made-up one here
        public Func<string, bool> EqReady = Eq.Reaches;
        static AudioDevice RealGameDevice() { return null; }
        AudioDevice SoundDevice()
        {
            var fake = GameDevice != null ? GameDevice() : null; if (fake != null || Snap.On) return fake;
            try { var id = Chan("game").OutputId; if (string.IsNullOrEmpty(id)) id = CoreAudio.DefaultId(0); return id == null ? null : CoreAudio.Devices(0).FirstOrDefault(d => d.Id == id); } catch { return null; }
        }

        void OfferSound(string key, string name)
        {
            if (key == null) return;                          // closed: an unanswered offer waits
            Offer = null;
            if (!S.EqPerGame || !S.SuggestSound || S.GameEq.ContainsKey(key) || S.SoundAsked.Contains(key)) return;
            var p = GameSounds.For(key, name); if (p == null) return;
            var d = SoundDevice(); if (d == null || !EqReady(d.Id)) return;   // it wouldn't be heard
            Offer = new SoundOffer { Key = key, Name = name, Preset = p };
        }
        public void AnswerOffer(bool yes)
        {
            var o = Offer; Offer = null; if (o == null) return;
            if (!S.SoundAsked.Contains(o.Key)) S.SoundAsked.Add(o.Key);
            if (!yes || !SetGameSound(o.Key, o.Preset)) S.Save();
        }

        // Gives a game its own sound (null = your normal EQ again). If it's running, you hear it right away. False = no headset to put it on.
        public bool SetGameSound(string key, string preset)
        {
            if (Offer != null && Offer.Key == key) Offer = null;
            if (preset == null) { ForgetGame(key, false, true); return true; }
            PBand[] bands; var d = SoundDevice(); if (d == null || !PEq.OutPresets.TryGetValue(preset, out bands)) return false;
            Dictionary<string, EqState> own;
            var eq = (S.GameEq.TryGetValue(key, out own) && own != null ? own : eqNormal ?? OutputEq()).ToDictionary(kv => kv.Key, kv => CloneEq(kv.Value));
            EqState st; if (!eq.TryGetValue(d.Id, out st)) eq[d.Id] = st = new EqState { Name = d.Name };
            st.Param = true; st.PBands = PEq.Copy(bands); st.Preset = preset; st.On = true;
            S.GameEq[key] = eq;
            if (key == CurrentGame && S.EqPerGame) { if (eqNormal == null) eqNormal = OutputEq(); UseOutputEq(eq); Eq.Write(S.Eq); }
            S.Save(); return true;
        }
        // the preset a game's own EQ is, "" = its own but changed or not one of ours, null = your normal EQ
        public string GameSoundOf(string key)
        {
            Dictionary<string, EqState> own; if (!S.GameEq.TryGetValue(key, out own) || own == null || own.Count == 0) return null;
            var d = SoundDevice(); EqState st = null; if (d != null) own.TryGetValue(d.Id, out st);
            st = st ?? own.Values.FirstOrDefault(e => e.On && e.Param && PEq.OutPresets.ContainsKey(e.Preset ?? ""));
            return st != null && st.On && st.Param && PEq.OutPresets.ContainsKey(st.Preset ?? "") ? st.Preset : "";
        }

        // Your own EQ back on: when Mixer exits, when it starts after being cut off mid-game, and when "EQ follows the game" is turned off.
        public void EndGameEq()
        {
            if (eqNormal == null) return;
            UseOutputEq(eqNormal); eqNormal = null; Eq.Write(S.Eq); S.Save();
        }
        public void SetEqPerGame(bool on)
        {
            S.EqPerGame = on;
            if (!on) { Offer = null; EndGameEq(); return; }
            if (CurrentGame == null) return;
            eqNormal = OutputEq(); Dictionary<string, EqState> own;
            if (S.GameEq.TryGetValue(CurrentGame, out own)) { UseOutputEq(own); Eq.Write(S.Eq); }
        }
    }

    public partial class MixerWindow
    {
        Border soundNotice; TextBlock soundText; Button soundYes, soundNo;
        Border BuildSoundNotice()
        {
            soundYes = new Button { Style = (Style)FindResource("Accent"), ToolTip = "Only while this game runs - your own EQ comes back when it closes" };
            soundYes.Click += (s, e) =>
            {
                var o = eng.Offer; if (o == null) { UpdateSoundNotice(); return; }
                bool now = o.Key == eng.CurrentGame; eng.AnswerOffer(true); UpdateSoundNotice();
                bool ok = eng.S.GameEq.ContainsKey(o.Key);
                if (eqWin != null && eqWin.IsLoaded) eqWin.Reload(); if (gamesWin != null && gamesWin.IsLoaded) gamesWin.Fill();
                Status(!ok ? "Couldn't find the game's headset - pick a sound in the Games window instead." : "The " + o.Preset + " sound " + (now ? "is on for " : "comes on next time you start ") + o.Name + ". Change it in the Games window.");
            };
            soundNo = new Button { Content = "No thanks", Style = (Style)FindResource("Ghost"), ToolTip = "Don't ask again for this game - the Games window still has the sounds" };
            soundNo.Click += (s, e) => { var o = eng.Offer; eng.AnswerOffer(false); UpdateSoundNotice(); if (o != null) Status("OK - " + o.Name + " keeps your own EQ. The Games window has the sounds if you change your mind."); };
            soundText = new TextBlock();
            soundNotice = Notice("headphones", "#F07820", soundText, soundYes, soundNo);
            UpdateSoundNotice();
            return soundNotice;
        }
        void UpdateSoundNotice()
        {
            if (soundNotice == null) return;
            var o = eng.Offer; soundNotice.Visibility = o != null ? Visibility.Visible : Visibility.Collapsed; if (o == null) return;
            soundYes.Content = "Use it";
            soundText.Text = "Try the " + o.Preset + " sound for " + o.Name + "? It " + GameSounds.GroupOf(o.Preset).Item2 + ".";
            System.Windows.Automation.AutomationProperties.SetName(soundYes, "Use the " + o.Preset + " sound for " + o.Name);
        }
    }
}
