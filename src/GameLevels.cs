// Hallow Mixer 3.33 - a game starting never makes anything louder than it was. Real use (2026-12-26): CS2 started, its old saved
// levels had Music at 100%, and the song that was playing jumped to full volume in the headset.
//   - a saved level that would be louder than what you hear now is held at what you hear now; quieter ones come back as before
//   - the status line says what was held, with a "Use saved levels" button; pressing it (or setting levels in the Games window)
//     marks the game, and from then on its louder levels come back too
//   - whatever goes back up by itself (those games, and your normal levels when a game closes) fades in over 3 seconds
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace HallowMixer
{
    public partial class Engine
    {
        // ch -> how much of its new level a channel plays at while it fades in (missing = all of it)
        readonly Dictionary<string, float> easing = new Dictionary<string, float>();
        readonly Dictionary<string, float> easeStep = new Dictionary<string, float>();
        const int EaseTicks = 60;   // 3 seconds at 20 a second
        public Preset HeldLevels; public string HeldGame;   // what the game's saved levels were, while something is held back

        static float MixFactor(string ch, int mix) { return ch == "game" && mix > 0 ? 1f - mix / 100f : ch == "chat" && mix < 0 ? 1f + mix / 100f : 1f; }
        // how loud a channel is with these levels, 0-100 (its fader and the game/chat balance)
        public static float Loud(Preset p, string ch) { int v; return (p.Volumes.TryGetValue(ch, out v) ? v : 100) * MixFactor(ch, p.ChatMix); }

        // The saved levels with everything louder than `now` brought down to it. held = "Music 29% (saved: 100%)" per channel; empty = nothing held.
        // before = your normal levels when going straight from one game to the next: those are fine to go back up to.
        public static Preset NoLouder(Preset saved, Preset now, Preset before, List<string> held)
        {
            var p = new Preset { Name = saved.Name, ChatMix = saved.ChatMix };
            foreach (var kv in saved.Volumes)
            {
                float top = Loud(now, kv.Key); if (before != null) top = Math.Max(top, Loud(before, kv.Key));
                int v = kv.Value; float f = MixFactor(kv.Key, saved.ChatMix);
                if (f > 0 && v * f > top + 0.5f)
                {
                    v = Math.Max(0, Math.Min(v, (int)Math.Round(top / f)));
                    string n; held.Add((kv.Key == "other" ? "System" : ChannelNames.TryGetValue(kv.Key, out n) ? n : kv.Key) + " " + v + "% (saved: " + kv.Value + "%)");
                }
                p.Volumes[kv.Key] = v;
            }
            return p;
        }

        // Loads levels Mixer picked by itself: channels that get louder fade in.
        void LoadGently(Preset p)
        {
            var was = Snapshot("was"); LoadLevels(p); var now = Snapshot("now");
            foreach (var id in ChannelIds)
            {
                float a = Loud(was, id) * EaseOf(id), b = Loud(now, id);
                easing.Remove(id); easeStep.Remove(id);
                if (b > a + 0.5f) { easing[id] = a / b; easeStep[id] = (1f - a / b) / EaseTicks; }
            }
        }
        public float EaseOf(string ch) { float f; return easing.TryGetValue(ch, out f) ? f : 1f; }
        // 20 times a second; true = something moved (the window then applies the volumes)
        public bool UpdateEase()
        {
            if (easing.Count == 0) return false;
            foreach (var id in easing.Keys.ToList())
            {
                float f = easing[id] + easeStep[id];
                if (f >= 0.999f) { easing.Remove(id); easeStep.Remove(id); } else easing[id] = f;
            }
            return true;
        }

        void LoadGameLevels(string key, string name, Preset saved)
        {
            LevelsNote = "Your " + name + " levels are back.";
            if (S.GameLoud.Contains(key)) { LoadGently(saved); return; }
            var held = new List<string>();
            var p = NoLouder(saved, Snapshot("now"), beforeGame, held);
            LoadGently(p);
            if (held.Count == 0) return;
            HeldLevels = saved; HeldGame = key;
            LevelsNote = name + "'s saved levels were louder, so Mixer kept " + string.Join(", ", held) + ".";
        }
        // "Use saved levels": the game's own levels after all, now and every time it starts
        public bool UseHeldLevels()
        {
            var p = HeldLevels; var key = HeldGame; DropHeld();
            if (p == null || key == null || key != CurrentGame) return false;
            if (!S.GameLoud.Contains(key)) S.GameLoud.Add(key);
            S.GameLevels[key] = p; LoadGently(p); Apply(); S.Save();
            return true;
        }
        public void DropHeld() { HeldLevels = null; HeldGame = null; }
    }

    public partial class MixerWindow
    {
        Button useHeld;
        Button BuildUseHeldButton()
        {
            useHeld = new Button { Content = "Use saved levels", Style = (Style)FindResource("Ghost"), Padding = new Thickness(8, 2, 8, 3), FontSize = 11.5, Margin = new Thickness(8, 6, 0, 0),
                VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed, ToolTip = "Turn up to this game's saved levels - now, and every time it starts" };
            useHeld.Click += (s, e) => { var n = eng.CurrentGameName; if (eng.UseHeldLevels()) { LoadValues(); Status(n + "'s saved levels are on, and come back every time it starts."); } else ShowUseHeld(); };
            return useHeld;
        }
        // only while the line says something was held back
        void ShowUseHeld() { if (useHeld != null) useHeld.Visibility = eng.HeldLevels != null && status != null && status.Text == eng.LevelsNote ? Visibility.Visible : Visibility.Collapsed; }
    }
}
