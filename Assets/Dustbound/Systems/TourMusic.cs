using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One score per region in Championship order. Both decks stream. A map
    // selection, its stages, restarts and the podium share one playback position.
    public sealed class TourMusic
    {
        public static readonly string[] Titles =
        {
            "POSTMARKED GOLD",
            "UNDERSTORY",
            "SIROCCO",
            "THIN AIR",
            "POLAR HOURS",
            "REDLINE RETURN",
        };
        static readonly string[] Files =
        {
            "PostmarkedGold",
            "Understory",
            "Sirocco",
            "ThinAir",
            "PolarHours",
            "RedlineReturn",
            "Wayward",
        };
        const int Menu = Championship.Count;
        readonly AudioClip[] clips = new AudioClip[Menu + 1];
        readonly AudioSource[] decks;
        readonly int[] scores = { -1, -1 };
        float mix,
            level;

        public TourMusic(AudioSource primary, AudioSource secondary)
        {
            decks = new[] { primary, secondary };
            foreach (var source in decks)
                source.priority = 48;
            Play(0, Menu);
        }

        void Play(int deck, int index)
        {
            var voice = decks[deck];
            if (!clips[index])
                clips[index] = Resources.Load<AudioClip>("Sound/" + Files[index]);
            scores[deck] = index;
            voice.volume = 0;
            voice.clip = clips[index];
            voice.Play();
        }

        public void Update(DustGame game, float volume, float dt)
        {
            int track =
                game.stage != null ? game.stage.card.region
                : game.page == Page.Tour ? game.career.journey.current
                : Menu;
            int destination =
                track == scores[0] ? 0
                : track == scores[1] ? 1
                : -1;
            if (destination < 0 && (mix == 0 || mix == 1))
            {
                destination = mix == 0 ? 1 : 0;
                Play(destination, track);
            }
            // When a third region is selected mid-fade, first clear the quieter
            // deck. Reversing the fade never seeks or restarts either track.
            if (destination < 0)
                mix = MoveTowards(mix, Round(mix), dt * 3.8f);
            else
                mix = MoveTowards(mix, destination, dt / 1.45f);
            float target =
                game.page == Page.Race ? .71f
                : game.InRun ? .67f
                : .86f;
            level = Lerp(level, target, 1 - Exp(-dt * 2.7f));
            for (int i = 0; i < decks.Length; i++)
            {
                if (scores[i] < 0)
                    continue;
                float weight = i == 0 ? 1 - mix : mix;
                decks[i].volume = volume * level * Sin(weight * PI * .5f);
                if (weight == 0 && i != destination)
                {
                    decks[i].Stop();
                    decks[i].clip = null;
                    scores[i] = -1;
                }
            }
        }
    }
}
