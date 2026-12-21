using System;
using System.IO;
using System.Reflection;
using System.Text;
using Dustbound;
using UnityEngine;

// Run at Home in a muted batch editor. Use a throwaway championship and
// advance the real music bus, including while Time.timeScale is zero.
public static class MusicChecks
{
    static readonly string[] Titles =
    {
        "PostmarkedGold",
        "Understory",
        "Sirocco",
        "ThinAir",
        "PolarHours",
        "RedlineReturn",
        "Wayward",
    };

    public static string Tour()
    {
        var g = UnityEngine.Object.FindAnyObjectByType<DustGame>();
        if (!g || g.page != Page.Home || !Application.isBatchMode || AudioListener.volume != 0)
            throw new Exception("Use muted batch play at Home");
        var save = typeof(DustGame).GetField("saveFile", BindingFlags.Instance | BindingFlags.NonPublic);
        var original = save.GetValue(g);
        var temp = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N") + ".json");
        var journey = g.career.journey;
        var level = g.prefs.music;
        var mode = g.format;
        var skill = g.difficulty;
        var count = g.opponents;
        var report = new StringBuilder();
        var a = GameObject.Find("Rally radio/Score A").GetComponent<AudioSource>();
        var b = GameObject.Find("Rally radio/Score B").GetComponent<AudioSource>();
        void Require(bool good, string why)
        {
            if (!good)
                throw new Exception(why);
        }
        void Fade(int frames = 100)
        {
            for (int i = 0; i < frames; i++)
                g.sounds.Update(g, 1f / 60);
            Require(AudioListener.volume == 0, "Batch output");
        }
        AudioSource Verify(int track)
        {
            var voice = a.clip ? a : b;
            var silent = a.clip ? b : a;
            Require(
                voice.clip && voice.clip.name == Titles[track],
                $"Wrong score on {g.page}, expected {Titles[track]}"
            );
            Require(
                voice.clip.channels == 2
                    && voice.clip.frequency == 44100
                    && voice.clip.length > 100
                    && voice.clip.loadType == AudioClipLoadType.Streaming,
                "Clip settings"
            );
            Require(voice.isPlaying && voice.loop && voice.volume > 0, "Loop is inactive");
            Require(!silent.clip && !silent.isPlaying && silent.volume == 0, "Previous deck still active");
            return voice;
        }

        try
        {
            save.SetValue(g, temp);
            var j = g.career.journey = Championship.New(732771);
            j.secrets = 63;
            for (int i = 0; i < 6; i++)
                j.sheet[i] = j.wins[i] = 255;
            g.prefs.music = .42f;
            Fade();
            Verify(6);
            for (int r = 0; r < Championship.Count; r++)
            {
                g.Map(r);
                Fade(42);
                Require(a.clip && b.clip && a.volume > .11f && b.volume > .11f, "Crossfade " + r);
                Fade(56);
                var deck = Verify(r);
                report.AppendLine($"{Championship.Regions[r]} / {deck.clip.name} / {deck.clip.length:F2}s");
                foreach (int node in new[] { 0, 6, 7 })
                {
                    g.StartStage(node);
                    Require(g.stage?.card.region == r && g.stage.card.node == node, "Wrong stage");
                    Fade(2);
                    Require(deck == Verify(r), "Deck swapped on stage load");
                    g.Switch(Page.Pause);
                    Fade(2);
                    Verify(r);
                    g.Switch(Page.Photo);
                    Fade(2);
                    Verify(r);
                    g.Switch(Page.Results);
                    Fade(2);
                    Verify(r);
                    g.Map(r);
                    Fade(2);
                    Verify(r);
                }
            }
            for (int i = 0; i < 21; i++)
            {
                g.Map((i * 5) % 6);
                Fade(5);
                Require(a.volume + b.volume > .28f, "Gap changing regions");
            }
            Fade(120);
            Verify(4);
            g.prefs.music = 0;
            Fade(1);
            Require(a.volume == 0 && b.volume == 0, "Music slider at zero");
            g.prefs.music = .42f;
            g.Switch(Page.Home);
            Fade();
            Verify(6);
            g.StartRun();
            Fade(1);
            Verify(6);
            g.Switch(Page.Home);
            g.StartOffline(1, RaceMode.Standard, Pace.Rally);
            Fade(2);
            Verify(6);
            g.Switch(Page.Home);
            return report
                .Append("18 starts, pause, photo, results, rapid map changes, mute, free play and grid OK")
                .ToString();
        }
        finally
        {
            g.Switch(Page.Home);
            g.prefs.music = level;
            g.format = mode;
            g.difficulty = skill;
            g.opponents = count;
            g.career.journey = journey;
            save.SetValue(g, original);
            foreach (string extra in new[] { "", ".new", ".bak" })
                if (File.Exists(temp + extra))
                    File.Delete(temp + extra);
        }
    }
}
