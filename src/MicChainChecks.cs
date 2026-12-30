// Hallow Mixer 3.35 - checks for the mic chain's new stages, part of --snap's quick-checks.txt. Text and settings only: no mic, no EQ file.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;

namespace HallowMixer
{
    public partial class MixerWindow
    {
        void MicChainChecks(Action<bool, string> ok)
        {
            Func<string, float[]> read = line => { var b = Convert.FromBase64String(line.Split('"').Reverse().Skip(1).First()); return Enumerable.Range(0, (b.Length - 12) / 4).Select(i => BitConverter.ToSingle(b, 12 + i * 4)).ToArray(); };
            var c = MicChain.Make("Clear voice"); var n = read(c.NoiseLine()); var r = read(c.ConfigLine());
            ok(n.Length == 20 && n[16] == 1 && n[17] == 90 && n[0] == 0 && n[6] == 0 && n[13] == 0 && n[18] == 0, "Clear voice: the first plugin line is noise removal and nothing else");
            ok(r[16] == 0 && r[0] == 1 && r[6] == 1 && r[13] == 1 && r[18] == 1 && r[19] == 5, "... the second is the gate, de-esser, compressor and limiter");
            var eq = new Dictionary<string, EqState> { { "{0.0.1.00000000}.{mic}", new EqState { Name = "Mic: Test", Capture = true, On = true, Preset = "Natural HD", Param = true, PBands = PEq.Copy(PEq.MicPresets["Natural HD"]), Chain = c } } };
            var t = Eq.Text(eq); int a = t.IndexOf("VSTPlugin"), p = t.IndexOf("Preamp"), f = t.IndexOf("Filter: ON"), z = t.LastIndexOf("VSTPlugin"); ok(a > 0 && a < p && p < f && f < z, "noise removal before the EQ, the rest after it");
            eq.Values.First().On = false; t = Eq.Text(eq); ok(t.Split(new[] { "VSTPlugin" }, StringSplitOptions.None).Length == 3 && !t.Contains("Preamp"), "with the EQ off the chain still runs");
            c.GateOn = c.CompOn = c.LimOn = c.DsOn = false; t = Eq.Text(eq); ok(t.Split(new[] { "VSTPlugin" }, StringSplitOptions.None).Length == 2, "only noise removal: one line");
            c.NsOn = false; ok(!Eq.Text(eq).Contains("VSTPlugin"), "everything off: no line"); c.NsOn = true; c.On = false; ok(!Eq.Text(eq).Contains("VSTPlugin"), "chain off: no line");
            var light = MicChain.Make("Light"); ok(light.NoiseLine() == null && read(light.ConfigLine())[18] == 0, "Light is as it was");
            ok(MicChain.PresetNames.All(x => MicChain.Make(x).Preset == x) && MicChain.IsPreset("Clear voice"), "every chain preset exists");
            using (var ms = new MemoryStream(Encoding.UTF8.GetBytes("{\"On\":true,\"Preset\":\"Streamer\",\"GateOn\":true,\"GateThr\":-50}")))
            { var old = (MicChain)new DataContractJsonSerializer(typeof(MicChain)).ReadObject(ms); ok(old.On && !old.NsOn && !old.DsOn && old.NsAmt == 90 && old.DsAmt == 5, "a chain saved by 3.34 sounds the same: the new stages are off, their sliders ready"); }
            var bad = new MicChain { NsAmt = float.NaN, DsAmt = 99 }.Clean(); ok(bad.NsAmt == 90 && bad.DsAmt == 12, "values from a shared file are kept in range");
            Func<string, byte[]> hex = s => Enumerable.Range(0, s.Length / 2).Select(i => Convert.ToByte(s.Substring(i * 2, 2), 16)).ToArray();
            ok(Eq.RateOf(hex("4100000001000000FEFF020080BB000000DC0500080020001600")) == 48000 && Eq.RateOf(new byte[3]) == 0 && Eq.RateOf(null) == 0, "the mic's sample rate is read from Windows' own setting");
            var one = new Dictionary<string, EqState>(); var d = Eq.MakeDiscordReady(one, "x", "Test"); ok(d.Param && d.Preset == "Natural HD" && d.On && d.Chain.Preset == "Clear voice" && d.Chain.On && PEq.MaxBoost(d.PBands) < 4, "Discord-ready: Natural HD and Clear voice");
        }
    }
}
