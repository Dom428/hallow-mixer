HALLOW MIXER - one fader per kind of sound: Game, Chat, Music, Media, System, plus your mic

HOW TO INSTALL
1. Right-click the zip > Properties > tick "Unblock" > OK
2. Right-click the zip > Extract All
3. Double-click INSTALL.bat (no admin needed - it installs to your user folder)
If Windows shows "Windows protected your PC", click "More info" > "Run anyway".
Nothing else to install: it runs on the .NET Framework that comes with Windows 10 and 11.

WHAT IT DOES
- Every app that plays sound lands in a channel by itself: games (from your Steam, Xbox, Epic,
  Riot... folders), Discord/TeamSpeak in Chat, Spotify in Music, browsers and video players in Media.
  Right-click an app to move it - it's remembered.
- Each channel: a fader, mute, a live level meter, and which speakers/headset it plays on.
  Each app also has its own small slider inside the channel.
- Game / chat balance: drag toward CHAT to turn the game down while you talk.
- Mic: level, mute and live meter, and which mic Windows uses.
- Presets: click to use; right-click to save, rename or delete; + to add your own (up to 8).
- Push-to-talk / push-to-mute (Settings > Mic): hold a key or mouse side button - works for every app.
- Auto-ducking: when someone talks in Chat, game, music and media dip and fade back after.
  Optionally music dips while you talk. (Settings button, top right.)
- Levels per game: each game gets its own levels - they come back when it starts.
- Click an app's icon to mute just that app. Scroll over a channel to change it.
- Ctrl+Alt+Up / Down: volume of just the game or app you're in.
- Right-click an app > Play on: send one app somewhere other than its channel.
- Mic > Test mic: records 5 seconds and plays it back so you hear what others hear.
- Mini mixer (the ... More menu at the top, or the tray menu): small always-on-top panel with every channel.
- EQ (button at the top): 10-band EQ for each headset, speaker and mic, with presets (Bass boost,
  Footsteps, Voice clarity, Movie, Music; mic: Clear voice, Warm...). Needs the free Equalizer APO.
- Headset first (Settings): headset on = sound goes to it, headset off = your speakers.
- Hotkeys: Ctrl+Alt+PageUp / PageDown = game/chat balance, Ctrl+Alt+M = mute mic,
  with an on-screen pop-up that shows over borderless games.
- Mic > Get noise removal / Use NVIDIA Broadcast mic: noise removal with NVIDIA Broadcast (RTX cards).
- Mic > Discord-ready mic: one click for a good, steady level plus voice EQ and rumble cut.
- Settings > Keep my mic level: puts your mic level back if Discord or a game changes it.
- EQ > a mic > Low cut: removes rumble, desk bumps and fan hum.
- EQ > Parametric EQ: drag the dots on the curve; presets for many games and for mics (QuadCast 2S).
- Clean voices (Chat strip): with an RTX card, sends Chat through NVIDIA Broadcast to remove noise from your friends' voices.
- Setup: the first time it opens, pick With Sonar / Replacing Sonar / Just a mixer (Settings > Run setup again to redo it).
- Right-click an app > When I'm in another app: keep playing, turn down to 20% or mute.
- Settings > Loud-sound guard: sudden blasts are turned down for a moment.
- Talk while muted and a pop-up tells you (Settings to turn off).
- Stream Deck / shortcuts: HallowMixer.exe --preset Gaming, --toggle-mic, --channel game 60 (Settings > Shortcuts for Stream Deck).
- Settings > Quiet hours: a volume cap and quieter Windows sounds at night.
- Profiles (Settings or tray): whole setups for different people or uses on one PC.
- Split headset (Chat strip): A50 / Arctis game and chat sides, with a voice EQ for Chat.
- Mic strip > Set my level for me: talk for 5 s, your mic level is set for you.
- A bar at the top warns when your mic is muted in Windows (Unmute mic), or when Hallow Mixer doesn't start with Windows (one click to turn it on).
- Games (top bar) > Mic: a mic preset for each game; your own mic EQ comes back when it closes.
- One Hallow icon: with Hallow Hub 2.4 running, Mixer's menu is in Hub's tray icon (Settings > Use the Hallow icon).
- EQ > your mic > Mic chain: noise gate, compressor and limiter (Light / Streamer / Loud room).
- Hallow accent: the colour picked in Hallow Toolkit (Settings to turn off). Crash reports are kept on this PC only.
- Light and dark mode: follows the choice in Hallow Toolkit (Light / Dark / Same as Windows), or pick one in Settings > Look. 3.26: easier-to-read text and accent buttons in light mode.
- Settings > Mute Spotify ads (on by default): Spotify - only Spotify - is muted while an ad plays (or lowered to a level you pick)
  and comes back with the music. Only your own volume changes; Spotify itself isn't modified.
- Settings > Sidetone: hear your own mic in your headset (off by default).
- EQ > Mine: save, export, import or paste presets (AutoEQ text works), A/B compare.
- Tray > Output or Ctrl+Alt+O: switch output; each output remembers its channel outputs.
- Settings > Smart Volume per channel; loudness meter (LUFS) bottom right.
- Apps (top bar): every app's channel, output and start level, also for apps that aren't running; right-click an app > When it starts.
- EQ > Headphone space: crossfeed for headphones (Light / Medium / Strong).
- Games (top bar): every game's saved levels and EQ - change them or forget a game.
- Ctrl+Alt+1 to 9 = your presets, Ctrl+Alt+0 = next preset.
- Ducking only reacts to real talking (Settings > "Only for real talking" to change it).
- Quick presets (3.28): Hallow Hub's menu ticks the preset you're using; Hub, Remote or a script can switch presets
- Why the volume changed (3.29): a Why? button by the status line lists what Mixer turned down by itself and which setting did it (Chat ducking, Smart Volume, background apps, game levels, quiet hours, Spotify ads).
  (HallowMixer.exe --cmd "preset next", or a name / number / prev).
- A cleaner, calmer look matching Hallow Hub (3.30): EQ, Games, Apps and Stream are text tabs at the top, Mini mixer is in the ... (More) menu, no outlines on the channels and app rows, slim scroll bars.
- Cleaner wording (3.30.1): Hallow's own names on everyday screens; the parts that power it are listed under Settings > About
- Update prompts show the full version number, e.g. v1.4.1 (3.30.2).
- Hallow Mixer's own dialogs (3.30.3): "Delete this profile?", "Forget this app?" and the update question open in Mixer's own look instead of a plain Windows box. The buttons say what they do, the risky one is red, Enter picks the safe choice and Esc steps back.
- Quick controls (3.31): Ctrl+Alt+H hushes everything but Chat (the doorbell, someone talking to you, a BRB on stream) -
  press it again and only what Hush muted comes back. Also in the tray menu, the ... (More) menu and HallowMixer.exe --hush.
  A short sound plays when your mic mutes or unmutes (like Discord's; not for push-to-talk) - Settings > Mic to turn it off.
  Settings > Mic > Release delay: how long push-to-talk stays on after you let go (0-1000 ms, 250 by default).
  F1 (or ... > Keyboard shortcuts) lists every hotkey and says which ones another app took.
- New look (3.36): neutral black or clean white, rounder corners, the pages as icons in a bar on the left (hover for the name),
  and wide volume bars with the live level inside. Drag the line or click anywhere in the bar.
- Clear mic (3.35): Mic > Discord-ready removes keyboard, fan and room noise, evens out your voice and softens sharp s sounds. The EQ engine
  (Equalizer APO) has to be ticked on your mic: EQ > Pick devices, then restart. Details per stage are in the EQ window under your mic.
- A sound for each game (3.34): the first time a game Mixer knows starts, a bar offers the EQ preset that fits. It is only on while that game
  runs. Games > Sound picks one for any game; Settings turns the offers off. Needs the EQ engine on your headset (see EQ).
- A game starting never turns anything up (3.33): saved levels louder than what you hear are held at your level. "Use saved levels" next to
  the line at the bottom allows them for that game. Sound that goes back up by itself fades in.
- Lower sound when friends talk (3.32): on by default. "Turn this off" shows next to the line at the bottom when it happens; also in the tray
  menu, the ... (More) menu, the Why? window and HallowMixer.exe --duck-off. Settings has the switch and how far down (10-90%).
- Now playing: the song or video that's playing appears as a small card in its channel (Spotify in Music, and in Mini) with play/pause and skip.
- Share: Hallow Toolkit's "Export my setup" includes your mixer presets, app choices and EQ; "Import a setup" brings a friend's in.
- Phone: Hallow Toolkit's phone dashboard shows Mixer controls while Hallow Mixer runs (turn it off in Settings if you like).
- Phone apps: Hallow Remote and Hallow Hub can change each app's level, mute it or move it to
  another channel, the same as its card in the window.
- Stream (top bar): link OBS (OBS > Tools > WebSocket Server Settings > Enable), then set each channel's stream level, or click Set up OBS for me. Pick a preset for each OBS scene.
- Settings > EQ follows the game: each game remembers its headset EQ.
- Settings > Even out Media: loud ads and explosions down, quiet talking up.
- Updates: it checks GitHub when it starts and asks first. Settings > Back up / Restore settings.
- Closing the window keeps it running by the clock (your levels stay on). Tray menu:
  presets, mute mic, Start with Windows, Exit.
- Exit puts every app back to full volume and its normal output.

USING STEELSERIES SONAR?
Hallow Mixer works alongside it: it controls each app's volume even when the app plays through
Sonar. EQ works through Equalizer APO instead of Sonar's own. Hallow Mixer can't make virtual
sound devices - it sends each channel to a real device instead.

UNINSTALL
Windows Settings > Apps > Hallow Mixer > Uninstall. Every app goes back to full volume and its
normal output first. You can keep or delete your settings.

CREDITS
Icons: Font Awesome Free 7.3.1 by Fonticons, Inc. (https://fontawesome.com), licensed CC BY 4.0 - see FontAwesome-LICENSE.txt.
