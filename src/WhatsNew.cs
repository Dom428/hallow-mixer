// Hallow Mixer - "What's new": shown once after an update, with the versions you skipped.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace HallowMixer
{
    public static class WhatsNew
    {
        // Newest first. One or two short lines per version.
        public static readonly Tuple<string, string[]>[] Notes = {
            Tuple.Create("3.36", new[] { "A new look: neutral black (or clean white in light mode), rounder corners, and EQ, Games, Apps and Stream as icons in a slim bar on the left - hover one for its name", "Wide volume bars with the live level inside them; drag the line or click anywhere in the bar" }),
            Tuple.Create("3.35", new[] { "Mic noise removal: keyboard, fan and room noise taken out while you talk, on your own PC - no RTX card or SteelSeries needed", "Discord-ready now gives a clear, natural voice in one click: noise removal, a new Natural HD voice EQ, softer s sounds and an even level, on your real mic" }),
            Tuple.Create("3.34", new[] { "Start a game Mixer knows and it offers a sound that fits (footsteps up for shooters, bass for racing...) - only while that game runs, your own EQ comes back after. Pick one for any game in the Games window", "21 new sounds in the EQ window (35 now), in groups: shooters, other games, music and film", "The EQ window now says when the EQ engine isn't on a device (then EQ does nothing there), and Pick devices works with the newest Equalizer APO", "Your own EQ also comes back if the PC crashes while a game's sound is on" }),
            Tuple.Create("3.33", new[] { "A game starting never turns anything up: if its saved levels are louder than what you hear, Mixer keeps yours and shows \"Use saved levels\" (before, music could jump to 100%)", "Sound that goes back up by itself, like when a game closes, fades in over 3 seconds" }),
            Tuple.Create("3.32", new[] { "Sound dropping when friends talk? The line at the bottom now has \"Turn this off\" right there - also in the tray menu, the ... menu and the Why? window", "Every switch also works with a screen reader or Voice access (before, it only looked switched)" }),
            Tuple.Create("3.31", new[] { "Ctrl+Alt+H hushes everything but Chat (doorbell, someone talking to you, a BRB on stream) - press again and only what it muted comes back", "A short sound when your mic mutes or unmutes, like Discord's (not for push-to-talk); push-to-talk release delay you pick (Settings > Mic); F1 lists every shortcut and which ones another app took" }),
            Tuple.Create("3.30.3", new[] { "Questions (delete a profile, forget an app or a game, install an update) open in Hallow Mixer's own dialog instead of a plain Windows box - buttons that say what they do, the safe choice ready for Enter, Esc to step back" }),
            Tuple.Create("3.30.2", new[] { "Update prompts show the full version number (e.g. v1.4.1)" }),
            Tuple.Create("3.30.1", new[] { "Cleaner wording: Hallow's own names on everyday screens; the parts that power it are listed under Settings > About" }),
            Tuple.Create("3.30", new[] { "A cleaner, calmer look matching Hallow Hub: EQ, Games, Apps and Stream are text tabs at the top, Mini mixer moved into the ... (More) menu, and the channels, app rows and buttons lose their outlines", "Slim scroll bars everywhere, quieter buttons, and the accent kept for the one thing to click" }),
            Tuple.Create("3.28", new[] { "Quick presets: Hallow Hub's menu ticks the preset you're using, and Hub, Remote or a Stream Deck can switch presets by name, number, next or previous", "The game's mic preset that's on right now is shared with the other Hallow apps" }),
            Tuple.Create("3.27", new[] { "Spotify ads are muted - on by default (Settings > Mute Spotify ads, or lower them to a level you pick). Spotify's card says \"Ad muted\" while one plays", "Only Spotify's own volume changes: nothing else, and Spotify itself isn't touched" }),
            Tuple.Create("3.26", new[] { "Light mode readability fixes: green and amber status text, accent-coloured text and filled accent buttons (e.g. violet) are easier to read", "Windows that are already open switch look and accent right away" }),
            Tuple.Create("3.25", new[] { "Light and dark mode: Hallow Mixer follows the Light / Dark / Same as Windows choice in Hallow Toolkit, live - or pick its own in Settings > Look", "Tooltips, right-click menus, scrollbars and the title bar follow too" }),
            Tuple.Create("3.24", new[] { "Hallow Remote and Hallow Hub can show every app that's playing and change its level, mute it or move it to another channel - from your phone" }),
            Tuple.Create("3.23", new[] { "A cleaner mixer: every channel always shows its apps, with their real names (\"Delta Force\", not the program file) and a slim slider each", "The song that's playing sits in its channel with play/pause and skip; Chat's and the mic's extra buttons never get cut off" }),
            Tuple.Create("3.22", new[] { "Apps (top bar): every app's channel, output and rules in one place - also apps that aren't running, or add one by name", "Right-click an app > When it starts: it always starts at the level you pick" }),
            Tuple.Create("3.21", new[] { "Smart Volume for Game, Chat and Music too, not only Media (Settings)", "A loudness meter (LUFS) under the mixer" }),
            Tuple.Create("3.20", new[] { "Switch the output from the tray menu or with Ctrl+Alt+O", "Each headset and speaker remembers which output every channel plays on" }),
            Tuple.Create("3.19", new[] { "EQ window: save your own presets, export them for a friend, import or paste AutoEQ / Equalizer APO text", "A/B: switch between your changes and how the EQ was before" }),
            Tuple.Create("3.18", new[] { "Settings > Sidetone: hear your own mic in your headset (about 25 ms behind, silent while muted)" }),
            Tuple.Create("3.17", new[] { "The Hallow accent: pick a colour in Hallow Toolkit and Hallow Mixer's buttons and highlights follow (Settings to turn off)", "If Hallow Mixer ever closes unexpectedly, a crash report is kept on this PC and you're told next time" }),
            Tuple.Create("3.16", new[] { "Mic chain (EQ window > your mic): noise gate, compressor and limiter - Light, Streamer or Loud room, with simple sliders", "Games window: a mic chain for each game, next to its mic preset" }),
            Tuple.Create("3.15", new[] { "One Hallow icon: with Hallow Hub 2.4 running, Hallow Mixer's menu is in Hub's tray icon and its own icon hides (Settings > Use the Hallow icon)" }),
            Tuple.Create("3.14", new[] { "Games window: pick a mic preset for each game - it goes on when the game starts, your own mic EQ comes back when it closes", "Hallow Overlay and Hallow Remote hear about mic, preset and profile changes right away" }),
            Tuple.Create("3.13", new[] { "A clear warning at the top of the mixer when your mic is muted in Windows, with one click to unmute", "If Hallow Mixer isn't set to start with Windows, it says so - one click turns it on" }),
            Tuple.Create("3.12", new[] { "A modern look: Font Awesome icons on every button, icon badges on each channel, rounder cards", "Header buttons are icons now - hover one to see what it does" }),
            Tuple.Create("3.11", new[] { "Settings > Keep my headset and mic: if Windows moves your sound or mic to something else (like a monitor waking up), it's moved straight back" }),
            Tuple.Create("3.10", new[] { "A new icon: three channel faders instead of the plain H" }),
            Tuple.Create("3.9", new[] { "This window - what's new after every update", "Switch profiles from your phone (Hallow Toolkit 4.9 dashboard)" }),
            Tuple.Create("3.8", new[] { "Mic strip > Set my level for me: talk for 5 seconds, your mic level is set for you" }),
            Tuple.Create("3.7", new[] { "Split headset (Chat strip): A50 / Arctis game and chat sides, with a voice EQ for Chat" }),
            Tuple.Create("3.6", new[] { "Profiles: whole mixer setups for different people or uses (Settings, tray, --profile)" }),
            Tuple.Create("3.5", new[] { "Quiet hours: a volume cap and quieter Windows sounds at night (Settings)" }),
            Tuple.Create("3.4", new[] { "Stream Deck and shortcuts: --preset, --toggle-mic, --channel game 60 (Settings > Shortcuts)" }),
            Tuple.Create("3.3", new[] { "A pop-up when you talk while your mic is muted" }),
            Tuple.Create("3.2", new[] { "Loud-sound guard: sudden blasts are turned down for a moment (Settings)" }),
            Tuple.Create("3.1", new[] { "Right-click an app > When I'm in another app: mute it or turn it down when you alt-tab" }),
            Tuple.Create("3.0", new[] { "EQ > Headphone space: crossfeed so headphones sound like speakers in a room" }),
            Tuple.Create("2.9", new[] { "Games (top bar): every game's saved levels and EQ" }),
            Tuple.Create("2.8", new[] { "Ctrl+Alt+1 to 9 = your presets, Ctrl+Alt+0 = next preset" }),
            Tuple.Create("2.7", new[] { "Hallow Toolkit can post what you're listening to and your mic status to Discord (opt-in)" }),
            Tuple.Create("2.6", new[] { "Smarter ducking: only real talking turns your game down" }),
            Tuple.Create("2.5", new[] { "Now playing: song or video with play/pause and skip" }),
        };

        static int Cmp(string a, string b) { Version x, y; return Version.TryParse(a, out x) && Version.TryParse(b, out y) ? x.CompareTo(y) : string.CompareOrdinal(a, b); }

        // The versions newer than `seen` (at most 6). Empty for a fresh install or no update.
        public static List<Tuple<string, string[]>> Since(string seen)
        {
            if (string.IsNullOrEmpty(seen)) return new List<Tuple<string, string[]>>();
            return Notes.Where(n => Cmp(n.Item1, seen) > 0 && Cmp(n.Item1, Program.Version) <= 0).Take(6).ToList();
        }
    }

    public class WhatsNewWindow : Window
    {
        static SolidColorBrush B(string hex) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); }
        public WhatsNewWindow(List<Tuple<string, string[]>> items)
        {
            Title = "What's new in Hallow Mixer"; Width = 560; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.NoResize;
            Background = Look.Bg; Foreground = Look.Text;
            FontFamily = new FontFamily("Segoe UI"); FontSize = 12.5; WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var sp = new StackPanel { Margin = new Thickness(26, 20, 26, 20) };
            sp.Children.Add(new TextBlock { Text = "What's new in Hallow Mixer " + Program.Version, FontSize = 20, FontWeight = FontWeights.Bold, Foreground = Accent.Ink, Margin = new Thickness(0, 0, 0, 12) });
            foreach (var v in items)
            {
                sp.Children.Add(new TextBlock { Text = v.Item1, FontWeight = FontWeights.Bold, Foreground = Look.Lilac, Margin = new Thickness(0, 6, 0, 3) });
                foreach (var line in v.Item2)
                {
                    var d = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
                    var dot = new TextBlock { Text = "\u2022", Foreground = Accent.Ink, Width = 16, FontWeight = FontWeights.Bold }; DockPanel.SetDock(dot, Dock.Left);
                    d.Children.Add(dot); d.Children.Add(new TextBlock { Text = line, TextWrapping = TextWrapping.Wrap });
                    sp.Children.Add(d);
                }
            }
            var foot = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            var all = new Button { Content = "All release notes", Style = (Style)FindResource("Ghost"), Margin = new Thickness(0, 0, 8, 0) };
            all.Click += (s, e) => { try { Process.Start(new ProcessStartInfo("https://github.com/Dom428/hallow-mixer/releases") { UseShellExecute = true }); } catch { } };
            var ok = new Button { Content = "Got it", Style = (Style)FindResource("Accent"), MinWidth = 90 };
            ok.Click += (s, e) => Close();
            foot.Children.Add(all); foot.Children.Add(ok); sp.Children.Add(foot);
            Content = sp;
        }
    }
}
