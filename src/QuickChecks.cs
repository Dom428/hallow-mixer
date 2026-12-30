// Hallow Mixer 3.31 - checks for the quick controls (QuickKeys.cs / QuickUi.cs), run by --snap into quick-checks.txt ("ok" / "FAIL"
// per line, the count at the end), plus their pictures. Made-up data only: snap mode never touches audio devices, volumes or the
// mic's mute (CoreAudio's setters return early), Settings are frozen, and no sound is played (MicCue.Play returns in snap mode).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace HallowMixer
{
    public partial class MixerWindow
    {
        public string QuickChecks(string dir)
        {
            var lines = new List<string>(); int pass = 0, fail = 0;
            Action<bool, string> ok = (cond, name) => { if (cond) pass++; else fail++; lines.Add((cond ? "ok   " : "FAIL ") + name); };
            Action<string, Action> sect = (name, body) => { lines.Add("-- " + name); try { body(); } catch (Exception e) { fail++; lines.Add("FAIL exception: " + e); } };
            var tag = Look.IsLight ? "-light" : "-dark";

            sect("mic mute sound", () =>
            {
                foreach (var muted in new[] { true, false })
                {
                    var w = MicCue.Wav(muted); var s = MicCue.Samples(muted);
                    Func<int, string> four = o => Encoding.ASCII.GetString(w, o, 4);
                    ok(four(0) == "RIFF" && four(8) == "WAVE" && four(12) == "fmt " && four(36) == "data", (muted ? "muted" : "on") + ": a plain .wav (RIFF / WAVE / fmt / data)");
                    ok(BitConverter.ToInt16(w, 20) == 1 && BitConverter.ToInt16(w, 22) == 1 && BitConverter.ToInt32(w, 24) == 44100 && BitConverter.ToInt16(w, 34) == 16, "PCM, mono, 44.1 kHz, 16-bit");
                    ok(BitConverter.ToInt32(w, 4) == w.Length - 8 && BitConverter.ToInt32(w, 40) == s.Length * 2 && w.Length == 44 + s.Length * 2, "the sizes in the header match the file (" + w.Length + " bytes)");
                    double ms = s.Length * 1000.0 / MicCue.Rate;
                    ok(ms > 150 && ms < 200, "short: " + Math.Round(ms) + " ms");
                    double peak = s.Max(x => Math.Abs((int)x)) / 32767.0;
                    ok(peak > 0.15 && peak <= MicCue.Level + 0.001, "quiet enough for a headset: peak " + Math.Round(peak * 100) + "% of full scale");
                    int tone = MicCue.Rate * MicCue.ToneMs / 1000, gap = MicCue.Rate * MicCue.GapMs / 1000;
                    var edges = new[] { 0, tone - 1, tone + gap, s.Length - 1 };
                    ok(edges.All(i => Math.Abs((int)s[i]) < 330), "soft edges, no click (every tone starts and ends near silence)");
                    Func<int, int, int> cross = (a, b) => { int n = 0; for (int i = a + 1; i < b; i++) if ((s[i - 1] < 0) != (s[i] < 0)) n++; return n; };
                    int c1 = cross(0, tone), c2 = cross(tone + gap, s.Length);
                    ok(muted ? c1 > c2 * 1.3 : c2 > c1 * 1.3, (muted ? "muted falls (high, then low)" : "back on rises (low, then high)") + ": " + c1 + " / " + c2 + " zero crossings");
                }
                ok(MicCue.Wanted(true, true, false, true) && MicCue.Wanted(true, true, true, false), "plays when the mute really changes (hotkey, tray, phone, Mic strip)");
                ok(!MicCue.Wanted(true, true, true, true) && !MicCue.Wanted(true, true, false, false), "no sound when it was already that way");
                ok(!MicCue.Wanted(true, false, false, true), "no sound with the setting off");
                ok(!MicCue.Wanted(false, true, false, true), "no sound for push-to-talk");
            });

            sect("push-to-talk release delay", () =>
            {
                var t0 = new DateTime(2026, 12, 22, 20, 0, 0); var rel = DateTime.MinValue;
                ok(MicKeys.WantMute("ptt", false, t0, ref rel, 250), "push to talk: muted before you press");
                ok(!MicKeys.WantMute("ptt", true, t0, ref rel, 250), "on while held");
                ok(!MicKeys.WantMute("ptt", false, t0.AddMilliseconds(200), ref rel, 250), "still on 200 ms after letting go (250 ms delay)");
                ok(MicKeys.WantMute("ptt", false, t0.AddMilliseconds(260), ref rel, 250), "muted once the 250 ms are over");
                rel = DateTime.MinValue;
                ok(!MicKeys.WantMute("ptt", true, t0, ref rel, 0), "0 ms delay: on while held");
                ok(MicKeys.WantMute("ptt", false, t0, ref rel, 0), "0 ms delay: muted the moment you let go");
                rel = DateTime.MinValue; MicKeys.WantMute("ptt", true, t0, ref rel, 1000);
                ok(!MicKeys.WantMute("ptt", false, t0.AddMilliseconds(900), ref rel, 1000) && MicKeys.WantMute("ptt", false, t0.AddMilliseconds(1001), ref rel, 1000), "1000 ms delay: on at 900 ms, muted after 1 s");
                rel = DateTime.MinValue;
                ok(MicKeys.WantMute("ptm", true, t0, ref rel, 800) && !MicKeys.WantMute("ptm", false, t0.AddMilliseconds(1), ref rel, 800), "push to mute: muted only while held (no delay)");
                ok(MicKeys.Tail(5000) == 1000 && MicKeys.Tail(-5) == 0 && MicKeys.Tail(400) == 400, "delay kept between 0 and 1000 ms");
            });

            sect("settings: safe defaults, old files load", () =>
            {
                var n = new Settings();
                ok(n.MicSounds && n.PttTailMs == 250 && !n.Hushed && n.HushMuted != null && n.HushMuted.Count == 0, "new install: mute sound on, 250 ms delay, not hushed");
                Settings old;
                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes("{\"ChatMix\":10,\"MicMode\":\"ptt\",\"PttKey\":5}")))
                    old = (Settings)new DataContractJsonSerializer(typeof(Settings)).ReadObject(ms);
                ok(old.MicSounds && old.PttTailMs == 250 && !old.Hushed && old.HushMuted != null && old.ChatMix == 10 && old.MicMode == "ptt", "a 3.30 settings file (no new fields) reads with the same defaults and keeps its own values");
                var keep = Program.DataDir; var keepFirst = Settings.FirstRun;
                try
                {
                    Program.DataDir = Path.Combine(dir, "quick-settings-test"); Directory.CreateDirectory(Program.DataDir);
                    File.WriteAllText(Path.Combine(Program.DataDir, "settings.json"), "{\"PttTailMs\":4000,\"HushMuted\":null,\"Hushed\":true,\"MicSounds\":false}");
                    var l = Settings.Load();
                    ok(l.PttTailMs == 1000 && l.HushMuted != null && l.Hushed && !l.MicSounds, "Load: a too-long delay is cut to 1000 ms, a missing list is made, your choices stay");
                }
                finally { Program.DataDir = keep; Settings.FirstRun = keepFirst; }
            });

            sect("hush (made-up channels)", () =>
            {
                Func<List<ChannelState>> mk = () => Engine.ChannelIds.Select(id => new ChannelState { Id = id, Volume = 80, Muted = id == "music" }).ToList();
                var ch = mk();
                var did = Hush.On(ch);
                ok(did.SequenceEqual(new[] { "game", "media", "other" }), "Hush mutes Game, Media and System - not Music (you muted it) and never Chat: " + string.Join(",", did));
                ok(ch.Where(c => c.Id != "chat").All(c => c.Muted) && !ch.First(c => c.Id == "chat").Muted, "everything but Chat is quiet");
                ok(ch.All(c => c.Volume == 80), "levels aren't touched - only mute");
                var back = Hush.Off(ch, did);
                ok(back.SequenceEqual(did) && ch.First(c => c.Id == "music").Muted && ch.Where(c => c.Id != "music").All(c => !c.Muted), "Off brings back only what Hush muted; your own Music mute stays");
                ch = mk(); did = Hush.On(ch); ch.First(c => c.Id == "game").Muted = false;
                ok(Hush.Off(ch, did).SequenceEqual(new[] { "media", "other" }), "a channel you unmuted by hand meanwhile isn't counted twice");
                ok(Hush.Names(new[] { "game", "media", "other" }) == "Game, Media and System" && Hush.Names(new[] { "game" }) == "Game" && Hush.Names(new string[0]) == "nothing", "names read well: " + Hush.Names(new[] { "game", "media", "other" }));
            });

            sect("pipe lines", () =>
            {
                Func<string, string, string> P = (verb, arg) => { string path; Dictionary<string, string> q; var e = PipeCommands.Parse(verb, arg, out path, out q); return e != null ? "!" + e : path + "?" + string.Join("&", q.OrderBy(k => k.Key).Select(k => k.Key + "=" + k.Value)); };
                var cases = new[] {
                    Tuple.Create("mute", "game", "/mute?ch=game&m=toggle"), Tuple.Create("mute", "Music off", "/mute?ch=music&m=0"), Tuple.Create("mute", "chat on", "/mute?ch=chat&m=1"),
                    Tuple.Create("unmute", "system", "/mute?ch=other&m=0"), Tuple.Create("level", "chat 60", "/set?ch=chat&v=60"), Tuple.Create("level", "game -10", "/set?ch=game&d=-10"),
                    Tuple.Create("level", "media +5", "/set?ch=media&d=5"), Tuple.Create("level", "GAME 60%", "/set?ch=game&v=60"), Tuple.Create("mic", "", "/mic?mute=toggle"),
                    Tuple.Create("mic", "mute", "/mic?mute=1"), Tuple.Create("mic", "unmute", "/mic?mute=0"), Tuple.Create("hush", "", "/hush?on=toggle"), Tuple.Create("hush", "on", "/hush?on=1"), Tuple.Create("hush", "off", "/hush?on=0") };
                foreach (var c in cases) { var got = P(c.Item1, c.Item2); ok(got == c.Item3, "\"" + (c.Item1 + " " + c.Item2).Trim() + "\" -> " + got); }
                foreach (var bad in new[] { Tuple.Create("mute", ""), Tuple.Create("mute", "xbox"), Tuple.Create("mute", "game maybe"), Tuple.Create("level", "game 150"), Tuple.Create("level", "game loud"), Tuple.Create("level", "game"), Tuple.Create("mic", "maybe"), Tuple.Create("hush", "now"), Tuple.Create("unmute", "game off") })
                { var got = P(bad.Item1, bad.Item2); ok(got.StartsWith("!"), "\"" + bad.Item1 + " " + bad.Item2 + "\" is refused: " + got.TrimStart('!')); }
            });

            sect("hush and pipe in the window (snap: made-up apps, settings frozen)", () =>
            {
                var before = eng.S.Channels.ToDictionary(c => c.Id, c => c.Muted);
                var volBefore = eng.Chan("game").Volume;
                // (a) nothing muted before: every channel but Chat goes quiet (Music with its now-playing card too), and the bar names exactly those
                foreach (var c in eng.S.Channels) c.Muted = false; LoadValues();
                var r = FamilyAnswer("hush on");
                var others = eng.S.Channels.Where(c => Hush.Hushable(c.Id)).Select(c => c.Id).ToList();
                ok(r.StartsWith("ok ") && eng.S.Hushed && eng.S.Channels.Where(c => c.Id != "chat").All(c => c.Muted) && !eng.Chan("chat").Muted, "hush on: every channel but Chat is muted (" + string.Join(", ", others) + ")");
                ok(strips.Values.All(s => (s.Mute.IsChecked == true) == (s.Id != "chat")), "every non-Chat mute button is on (Music too), Chat's isn't");
                ok(eng.S.HushMuted.SequenceEqual(others), "Hush remembers exactly what it muted: " + string.Join(",", eng.S.HushMuted));
                ok(hushNoticeText.Text == "Hushed: " + Hush.Names(others) + " muted - Chat stays on. Ctrl+Alt+H brings it back." && hushNoticeText.Text.Contains("Game, Music, Media and System"), "the bar lists exactly what it muted: \"" + hushNoticeText.Text + "\"");
                foreach (var w in new[] { 974.0, 884.0 })
                    Snap.Save(this, Path.Combine(dir, (w == 974 ? "main-hush" : "main-hush-min") + ".png"), w, w == 974 ? 733 : 561);
                FamilyAnswer("hush off");
                ok(eng.S.Channels.All(c => !c.Muted) && strips.Values.All(s => s.Mute.IsChecked != true), "hush off: every channel back on");
                // (b) Music muted by you first: Hush mutes the rest, the bar says Music was already muted, and Music stays muted after
                eng.Chan("music").Muted = true; LoadValues();
                r = FamilyAnswer("hush on");
                ok(r.StartsWith("ok ") && r.Contains("\"hushed\":true") && eng.S.Hushed, "pipe \"hush on\": " + r);
                ok(eng.S.Channels.Where(c => c.Id != "chat").All(c => c.Muted) && strips["chat"].Mute.IsChecked != true && hushNotice.Visibility == Visibility.Visible, "every non-Chat channel is muted, Chat isn't, and the Hushed bar shows");
                ok(hushNoticeText.Text.Contains("Game, Media and System muted") && hushNoticeText.Text.Contains("Music was already muted") && hushNoticeText.Text.Contains("Chat stays on"), "the bar says what Hush muted and what was muted already: \"" + hushNoticeText.Text + "\"");
                Snap.Save(this, Path.Combine(dir, "main-hush-premuted.png"), 974, 733);
                var st = ApiState();
                var keysWanted = new[] { "\"version\"", "\"channels\"", "\"mic\"", "\"chatMix\"", "\"presets\"", "\"preset\"", "\"game\"", "\"obs\"", "\"nowPlaying\"", "\"profile\"", "\"profiles\"", "\"apps\"", "\"gameMic\"", "\"gameMicChain\"", "\"spotifyAdMuted\"", "\"adsMutedToday\"" };
                var missing = keysWanted.Where(k => !st.Contains(k + ":")).ToList();
                ok(missing.Count == 0, "status keeps every 3.30 field (" + (missing.Count == 0 ? "all " + keysWanted.Length : "missing " + string.Join(" ", missing)) + ")");
                ok(st.Contains("\"hushed\":true") && st.Contains("\"hushedChannels\":[\"game\",\"media\",\"other\"]") && st.Contains("\"micSounds\":") && st.Contains("\"pttDelayMs\":") && st.Contains("\"hotkeysOff\":["), "status adds hushed, hushedChannels, micSounds, pttDelayMs, hotkeysOff");
                ok(StatusJson(st).Contains("\"autoRecent\":") && StatusJson(st).StartsWith("{\"app\":\"Mixer\""), "status.json / pipe status shape unchanged (app first, autoRecent last)");
                ok(FamilyAnswer("hush on").Contains("Already hushed"), "hush on twice: \"Already hushed\", nothing changes");
                var m = FamilyAnswer("menu");
                ok(m.Contains("\"id\":\"hush\"") && m.Contains("\"checked\":true"), "Hub's menu has Hush, ticked while hushed");
                r = FamilyAnswer("invoke hush");
                ok(r == "ok" && !eng.S.Hushed && eng.Chan("music").Muted && !eng.Chan("game").Muted && !eng.Chan("media").Muted && !eng.Chan("other").Muted && hushNotice.Visibility == Visibility.Collapsed, "Hub \"invoke hush\" brings sound back; your own Music mute stays; the bar goes away");
                ok(ApiDo("/hush", new Dictionary<string, string> { { "on", "toggle" } }).StartsWith("Hushed") && ApiDo("/hush", new Dictionary<string, string> { { "on", "0" } }).StartsWith("Sound back"), "local API /hush?on=toggle, then on=0");
                r = FamilyAnswer("level game 40");
                ok(r.StartsWith("ok ") && eng.Chan("game").Volume == 40 && r.Contains("Game 40%"), "pipe \"level game 40\": " + r);
                FamilyAnswer("level game +5"); ok(eng.Chan("game").Volume == 45, "pipe \"level game +5\" -> 45");
                r = FamilyAnswer("mute chat on"); ok(eng.Chan("chat").Muted && r.Contains("Chat muted"), "pipe \"mute chat on\": " + r);
                r = FamilyAnswer("unmute chat"); ok(!eng.Chan("chat").Muted && r.Contains("Chat on"), "pipe \"unmute chat\": " + r);
                ok(FamilyAnswer("level xbox 10").StartsWith("error no channel"), "pipe \"level xbox 10\" -> error, nothing changes");
                ok(FamilyAnswer("frobnicate") == "error unknown command" && FamilyAnswer("ping").StartsWith("ok {\"app\":\"Mixer\",\"version\":\"3.35\""), "old pipe answers unchanged (ping, unknown)");
                FamilyAnswer("level game " + volBefore);
                foreach (var kv in before) eng.Chan(kv.Key).Muted = kv.Value;
                LoadValues();
                ok(eng.Chan("game").Volume == volBefore, "made-up levels put back as they were");
            });

            sect("shortcuts sheet", () =>
            {
                var s = new Settings();
                var rows = Shortcuts.Rows(s, new List<string>(), "Mouse back button");
                ok(rows.Any(x => x.Keys == "Ctrl+Alt+H" && x.State == "on") && rows.Any(x => x.Keys == "Ctrl+Alt+M") && rows.Any(x => x.Keys == "F1"), rows.Count + " rows, Ctrl+Alt+H and F1 among them");
                ok(rows.Where(x => x.Keys != "Mouse back button").All(x => x.State == "on"), "nothing taken: all on (push-to-talk off with the mic always on)");
                ok(rows.First(x => x.Keys == "Mouse back button").State == "off", "push-to-talk row says it's off while the mic is always on");
                s.OutputKey = false; s.MicMode = "ptt"; s.PttTailMs = 400;
                rows = Shortcuts.Rows(s, new List<string> { "Ctrl+Alt+M", "Ctrl+Alt+3" }, "Mouse back button");
                ok(rows.First(x => x.Keys == "Ctrl+Alt+M").State == "taken", "a hotkey another app has is marked taken");
                var pr = rows.First(x => x.Keys.StartsWith("Ctrl+Alt+1"));
                ok(pr.State == "on" && pr.Note != null && pr.Note.StartsWith("Not 3"), "preset keys: on, \"" + pr.Note + "\"");
                ok(rows.First(x => x.Keys == "Ctrl+Alt+O").State == "off", "Ctrl+Alt+O off in Settings");
                ok(rows.First(x => x.Keys == "Mouse back button").What.Contains("400 ms"), "push-to-talk row shows the 400 ms delay");
                ok(KeysOff() != null, "the window's list of taken keys (" + string.Join(", ", KeysOff()) + ")");
                var sw = ShortcutsWindow();
                Snap.Save(sw, Path.Combine(dir, "shortcuts" + tag + ".png"), 600, 0);
                Snap.Save(sw, Path.Combine(dir, "shortcuts-narrow" + tag + ".png"), 420, 0);
                var keep = keysTaken; var keepMode = eng.S.MicMode; var keepPk = PresetKeysSkipped;
                keysTaken = new List<string> { "Ctrl+Alt+H" }; PresetKeysSkipped = new List<string> { "Ctrl+Alt+7 (another app uses it)" }; eng.S.MicMode = "ptt";
                Snap.Save(ShortcutsWindow(), Path.Combine(dir, "shortcuts-taken" + tag + ".png"), 600, 0);
                ok(ApiState().Contains("\"hotkeysOff\":[\"Ctrl+Alt+H\",\"Ctrl+Alt+7\"]"), "status hotkeysOff lists plain names");
                keysTaken = keep; eng.S.MicMode = keepMode; PresetKeysSkipped = keepPk;
            });

            sect("lower sound when friends talk (3.32)", () => DuckChecks(dir, tag, ok));
            sect("a game starting never makes it louder (3.33)", () => GameLevelsChecks(dir, tag, ok));
            sect("mic: noise removal, de-esser, Discord-ready (3.35)", () => MicChainChecks(ok));
            sect("a sound for each game (3.34)", () => GameSoundChecks(dir, tag, ok));

            sect("command line", () =>
            {
                var c = Cli.Parse(new[] { "--hush" }); ok(c.Count == 1 && c[0].Path == "/hush" && c[0].Query["on"] == "toggle", "--hush -> /hush?on=toggle");
                c = Cli.Parse(new[] { "--hush-on", "--hush-off" }); ok(c.Count == 2 && c[0].Query["on"] == "1" && c[1].Query["on"] == "0", "--hush-on / --hush-off");
                ok(Cli.Parse(new[] { "--toggle-mic", "--channel", "game", "60" }).Count == 2, "old options still parse");
            });

            sect("pictures: Settings > Mic, the More menu", () =>
            {
                var keepMode = eng.S.MicMode; var keepRow = pttDelayRow;
                foreach (var mode in new[] { "ptt", "off" })
                {
                    eng.S.MicMode = mode;
                    var w = new Window { Background = Look.Field, Foreground = Foreground, FontFamily = FontFamily, FontSize = FontSize,
                        Content = new Border { Background = Look.Field, Padding = new Thickness(18, 12, 18, 4), Child = BuildQuickMicSettings() } };
                    Snap.Save(w, Path.Combine(dir, "settings-mic-" + mode + tag + ".png"), 440, 0);
                }
                eng.S.MicMode = keepMode; pttDelayRow = keepRow;
                foreach (var hushed in new[] { false, true })
                {
                    eng.S.Hushed = hushed;
                    var cm = MoreMenu(); var items = cm.Items.Cast<object>().ToList(); cm.Items.Clear();
                    var ms = new StackPanel(); foreach (var it in items) ms.Children.Add((UIElement)it);
                    var mw = new Window { Background = Look.Bg, Foreground = Look.Text, FontFamily = FontFamily, FontSize = 12,
                        Content = new Border { Margin = new Thickness(16), Background = Look.Field, BorderBrush = Look.Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(4), Child = ms, HorizontalAlignment = HorizontalAlignment.Left } };
                    Snap.Save(mw, Path.Combine(dir, "more-menu" + (hushed ? "-hushed" : "") + tag + ".png"), 360, 0);
                    ok(items.OfType<MenuItem>().Any(x => (x.Header as string ?? "").StartsWith(hushed ? "Bring sound back" : "Hush everything")) && items.OfType<MenuItem>().Any(x => (x.Header as string ?? "").StartsWith("Keyboard shortcuts")), "More menu: " + (hushed ? "Bring sound back" : "Hush") + " and Keyboard shortcuts");
                }
                eng.S.Hushed = false;
            });

            lines.Add(""); lines.Add(pass + " passed, " + fail + " failed");
            return string.Join("\r\n", lines);
        }
    }
}
