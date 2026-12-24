// Hallow Mixer 3.31 - quick controls for gaming and streaming, kept as pure logic so --snap can check them with made-up data:
//   MicCue        the short two-tone sound when your mic mutes / unmutes (like Discord's), made in memory - no sound files
//   MicKeys       push-to-talk with a release delay you pick (Discord's "PTT release delay")
//   Hush          Ctrl+Alt+H: everything but Chat goes quiet at once, and only what Hush muted comes back
//   PipeCommands  family pipe lines (Hallow Keys, Stream Deck scripts, Hub): mute / unmute / level / mic / hush
//   Shortcuts     the keyboard shortcuts sheet (F1): every hotkey, and which ones are off and why
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HallowMixer
{
    public static class MicCue
    {
        public const int Rate = 44100;
        public const double Level = 0.22;      // well under full scale: a cue, not a beep in your ear
        public const int ToneMs = 75, GapMs = 25, FadeMs = 8;
        // muted: high then low (falling), back on: low then high (rising)
        public static double[] Tones(bool muted) { return muted ? new[] { 660.0, 440.0 } : new[] { 440.0, 660.0 }; }
        public static short[] Samples(bool muted)
        {
            var f = Tones(muted);
            int tone = Rate * ToneMs / 1000, gap = Rate * GapMs / 1000, fade = Rate * FadeMs / 1000;
            var s = new short[tone * 2 + gap];
            for (int part = 0; part < 2; part++)
            {
                int start = part * (tone + gap);
                for (int i = 0; i < tone; i++)
                {
                    double env = Math.Min(1.0, Math.Min(i / (double)fade, (tone - 1 - i) / (double)fade));   // soft edges, no click
                    s[start + i] = (short)Math.Round(Math.Sin(2 * Math.PI * f[part] * i / Rate) * env * Level * short.MaxValue);
                }
            }
            return s;
        }
        // a plain 16-bit mono PCM .wav in memory
        public static byte[] Wav(bool muted)
        {
            var s = Samples(muted);
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' }); w.Write(36 + s.Length * 2);
                w.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E', (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' }); w.Write(s.Length * 2);
                foreach (var x in s) w.Write(x);
                w.Flush(); return ms.ToArray();
            }
        }
        // only for a real change, when the setting is on, and never for push-to-talk (cue = false)
        public static bool Wanted(bool cue, bool settingOn, bool wasMuted, bool muted) { return cue && settingOn && wasMuted != muted; }
        // plays on Windows' default output, on its own thread; never in --snap
        public static void Play(bool muted)
        {
            if (Snap.On) return;
            var wav = Wav(muted);
            var t = new System.Threading.Thread(() => { try { using (var p = new System.Media.SoundPlayer(new MemoryStream(wav))) p.PlaySync(); } catch { } }) { IsBackground = true };
            t.Start();
        }
    }

    public static class MicKeys
    {
        public const int DefaultTail = 250, MaxTail = 1000;
        public static int Tail(int ms) { return Math.Max(0, Math.Min(MaxTail, ms)); }
        // push-to-talk ("ptt"): muted unless the key is held, and for tailMs after you let go (so your last word isn't cut off)
        // push-to-mute ("ptm"): muted only while the key is held
        public static bool WantMute(string mode, bool held, DateTime now, ref DateTime release, int tailMs)
        {
            if (held) release = now.AddMilliseconds(Tail(tailMs));
            if (mode == "ptm") return held;
            return !held && now >= release;
        }
    }

    public static class Hush
    {
        public static readonly string[] Keep = { "chat" };   // Chat stays on: you still hear your friends
        public static bool Hushable(string id) { return !Keep.Contains(id); }
        // mutes every channel but Chat; returns the ones it muted (a channel you had muted already isn't Hush's to bring back)
        public static List<string> On(IEnumerable<ChannelState> chans)
        {
            var did = new List<string>();
            foreach (var c in chans) if (Hushable(c.Id) && !c.Muted) { c.Muted = true; did.Add(c.Id); }
            return did;
        }
        // unmutes only what Hush muted; returns the ones that came back
        public static List<string> Off(IEnumerable<ChannelState> chans, IEnumerable<string> hushed)
        {
            var set = new HashSet<string>(hushed ?? new string[0]); var back = new List<string>();
            foreach (var c in chans) if (set.Contains(c.Id) && c.Muted) { c.Muted = false; back.Add(c.Id); }
            return back;
        }
        public static string Names(IEnumerable<string> ids)
        {
            var n = ids.Where(Engine.ChannelNames.ContainsKey).Select(i => i == "other" ? "System" : Engine.ChannelNames[i]).ToList();
            if (n.Count == 0) return "nothing";
            if (n.Count == 1) return n[0];
            return string.Join(", ", n.Take(n.Count - 1)) + " and " + n[n.Count - 1];
        }
    }

    // One line from the family pipe -> the same /set /mute /mic /hush the local API and Stream Deck shortcuts use.
    //   mute <channel> [on|off|toggle]   unmute <channel>   level <channel> <0-100 | +n | -n>
    //   mic [mute|unmute|toggle]          hush [on|off|toggle]
    // <channel>: game, chat, music, media, other (or system), any case. Returns null and fills path / q, or the reason it can't.
    public static class PipeCommands
    {
        public static readonly string[] Verbs = { "mute", "unmute", "level", "mic", "hush", "duck" };
        public static string Channel(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            var k = s.Trim().ToLowerInvariant();
            if (k == "system" || k == "system & other" || k == "sys") k = "other";
            return Engine.ChannelIds.Contains(k) ? k : null;
        }
        static string Toggle(string s, string on, string off, out string v)
        {
            v = null; var k = (s ?? "").Trim().ToLowerInvariant();
            if (k == "" || k == "toggle") v = "toggle"; else if (k == on || k == "1" || k == "true") v = "1"; else if (k == off || k == "0" || k == "false") v = "0";
            return v == null ? "say " + on + ", " + off + " or toggle" : null;
        }
        public static string Parse(string verb, string arg, out string path, out Dictionary<string, string> q)
        {
            path = null; q = new Dictionary<string, string>();
            var parts = (arg ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string v, err;
            switch ((verb ?? "").ToLowerInvariant())
            {
                case "mute":
                case "unmute":
                {
                    if (parts.Length == 0) return "say which channel: game, chat, music, media or other";
                    var ch = Channel(parts[0]); if (ch == null) return "no channel called " + parts[0];
                    if (verb.ToLowerInvariant() == "unmute") { if (parts.Length > 1) return "unmute takes only a channel"; v = "0"; }
                    else { err = Toggle(parts.Length > 1 ? parts[1] : "", "on", "off", out v); if (err != null) return err; if (parts.Length > 2) return "too many words"; }
                    path = "/mute"; q["ch"] = ch; q["m"] = v; return null;
                }
                case "level":
                {
                    if (parts.Length != 2) return "say a channel and a level: level game 60 (or +10 / -10)";
                    var ch = Channel(parts[0]); if (ch == null) return "no channel called " + parts[0];
                    int n; var s = parts[1].TrimEnd('%');
                    if (!int.TryParse(s, out n)) return "the level must be a number: 0-100, +n or -n";
                    path = "/set"; q["ch"] = ch;
                    if (s.StartsWith("+") || s.StartsWith("-")) q["d"] = n.ToString(); else { if (n < 0 || n > 100) return "the level must be 0-100"; q["v"] = n.ToString(); }
                    return null;
                }
                case "mic":
                    if (parts.Length > 1) return "mic takes one word: mute, unmute or toggle";
                    err = Toggle(parts.Length > 0 ? parts[0] : "", "mute", "unmute", out v); if (err != null) return err;
                    path = "/mic"; q["mute"] = v; return null;
                case "hush":
                    if (parts.Length > 1) return "hush takes one word: on, off or toggle";
                    err = Toggle(parts.Length > 0 ? parts[0] : "", "on", "off", out v); if (err != null) return err;
                    path = "/hush"; q["on"] = v; return null;
                        // v3.32 duck [on|off|toggle|status], or duck <10-90> for how far down; "duck" alone only answers
                case "duck":
                    if (parts.Length > 1) return "duck takes one word: on, off, toggle, status or 10-90";
                    path = "/duck";
                    { int by; var one = parts.Length > 0 ? parts[0].ToLowerInvariant() : "status"; if (one == "status") return null;
                      if (one != "1" && one != "0" && int.TryParse(one.TrimEnd((char)37), out by)) { if (by < 10 || by > 90) return "duck: the amount must be 10-90"; q["by"] = by.ToString(); return null; }
                      err = Toggle(one, "on", "off", out v); if (err != null) return "duck: say on, off, toggle, status or 10-90"; q["on"] = v; return null; }
            }
            return "unknown command";
        }
    }

    public class ShortcutRow
    {
        public string Keys, What, State, Note;   // State: "on", "off" (turned off in Settings / not used), "taken" (another app has it)
    }
    public static class Shortcuts
    {
        // taken: hotkeys Windows wouldn't give Hallow Mixer (another app has them, or they type a character on this keyboard)
        public static List<ShortcutRow> Rows(Settings s, ICollection<string> taken, string pttKeyName)
        {
            var r = new List<ShortcutRow>();
            taken = taken ?? new List<string>();
            Action<string, string, bool, string> add = (keys, what, enabled, offNote) =>
            {
                var row = new ShortcutRow { Keys = keys, What = what };
                if (!enabled) { row.State = "off"; row.Note = offNote; }
                else if (taken.Contains(keys)) { row.State = "taken"; row.Note = "Another app uses it (or it types a character on your keyboard), so it's off"; }
                else row.State = "on";
                r.Add(row);
            };
            add("Ctrl+Alt+M", "Mute / unmute your mic", true, null);
            add("Ctrl+Alt+H", "Hush: everything but Chat goes quiet - press again to bring it back", true, null);
            add("Ctrl+Alt+PageUp", "Game / chat balance toward Game", true, null);
            add("Ctrl+Alt+PageDown", "Game / chat balance toward Chat", true, null);
            add("Ctrl+Alt+Up", "Volume up for the app in front", true, null);
            add("Ctrl+Alt+Down", "Volume down for the app in front", true, null);
            add("Ctrl+Alt+O", "Next output (headset, speakers...)", s.OutputKey, "Off in Settings");
            // preset keys: one row, with the ones that are taken listed
            var pk = Enumerable.Range(1, 9).Select(d => "Ctrl+Alt+" + d).Concat(new[] { "Ctrl+Alt+0" }).ToList();
            var pkTaken = pk.Where(taken.Contains).ToList();
            var pr = new ShortcutRow { Keys = "Ctrl+Alt+1 to 9, 0", What = "Your presets 1 to 9; 0 = the next preset" };
            if (!s.PresetKeys) { pr.State = "off"; pr.Note = "Off in Settings"; }
            else if (pkTaken.Count == pk.Count) { pr.State = "taken"; pr.Note = "All taken by another app or your keyboard"; }
            else if (pkTaken.Count > 0) { pr.State = "on"; pr.Note = "Not " + string.Join(", ", pkTaken.Select(x => x.Substring(9))) + " (taken by another app or your keyboard)"; }
            else pr.State = "on";
            r.Add(pr);
            var mode = s.MicMode ?? "off";
            var held = new ShortcutRow { Keys = string.IsNullOrEmpty(pttKeyName) ? "Push-to-talk key" : pttKeyName, What = mode == "ptm" ? "Hold to mute your mic" : "Hold to talk (" + MicKeys.Tail(s.PttTailMs) + " ms release delay)" };
            if (mode == "off") { held.State = "off"; held.Note = "Mic is always on (Settings > Mic)"; held.What = "Push to talk or push to mute"; } else held.State = "on";
            r.Add(held);
            r.Add(new ShortcutRow { Keys = "F1", What = "This list (in the mixer window)", State = "on" });
            return r;
        }
    }
}
