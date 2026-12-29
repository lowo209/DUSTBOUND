using UnityEngine;

namespace Dustbound
{
    // One skin can cover several types of incident. Tyre audio, spray and the
    // speedometer describe the material under the wheels, never the next hazard.
    public enum ContactLayer
    {
        Road,
        Water,
        Mud,
        Sand,
        Scree,
        Ice,
        Powder,
        Straw,
        Leaves,
        Ripples,
        Salt,
        Slush,
        Seed,
        Paper,
        Rubber,
    }

    public static class ContactLayers
    {
        public static ContactLayer Layer(this Incident kind) =>
            kind switch
            {
                Incident.Ford
                or Incident.Wadi
                or Incident.Sprinklers
                or Incident.Waterfall
                or Incident.Springs
                or Incident.Cloudbank => ContactLayer.Water,
                Incident.Timber or Incident.Ruts or Incident.BoomGate => ContactLayer.Mud,
                Incident.Sand or Incident.Whirlwind or Incident.Tumbleweeds => ContactLayer.Sand,
                Incident.Works or Incident.Rockfall or Incident.Shale or Incident.CableDrum => ContactLayer.Scree,
                Incident.Ice => ContactLayer.Ice,
                Incident.Squall or Incident.Cornice or Incident.Sled => ContactLayer.Powder,
                Incident.Harvest or Incident.Chaff or Incident.LogSpill => ContactLayer.Straw,
                Incident.Leaves => ContactLayer.Leaves,
                Incident.Washboard => ContactLayer.Ripples,
                Incident.Salt => ContactLayer.Salt,
                Incident.Slush => ContactLayer.Slush,
                Incident.Pumpkins or Incident.Flock => ContactLayer.Seed,
                Incident.Confetti or Incident.Banners => ContactLayer.Paper,
                Incident.Tyres or Incident.Flares => ContactLayer.Rubber,
                _ => ContactLayer.Road,
            };
    }

    public readonly partial struct Encounter
    {
        // Three pairs per landscape. Safe and major variants share a slot so a
        // bend or Relaxed setting can downgrade a deal without causing a repeat.
        static readonly Incident[,] packs =
        {
            { Incident.Ford, Incident.Leaves, Incident.Ruts },
            { Incident.Sand, Incident.Washboard, Incident.Salt },
            { Incident.Gust, Incident.Waterfall, Incident.Shale },
            { Incident.Ice, Incident.Slush, Incident.Springs },
            { Incident.Works, Incident.Sprinklers, Incident.Chaff },
        };

        static Incident Draw(Itinerary plan, Biome region, int block, bool strong)
        {
            var card = plan.card;
            uint key = card?.deck ?? Itinerary.Mash(unchecked((uint)(plan.seed * 1177 + 4035 * 191937)));
            int identity = card?.layout ?? 0;
            int order = (key & 16U) == 0 ? 1 : 2;
            int slot = ((int)(key % 3) + order * (block + identity)) % 3;
            // Each group of three comes back with opposite severity. Deal
            // different openers to stages in a region, even after reordering forks.
            bool major =
                card == null ? plan.Pick(block % 3 + block / 6 * 3, 4012) < .48f : ((key >> (slot + 9)) & 1U) != 0;
            if (((block / 3 + identity / 3) & 1) != 0)
                major = !major;
            Incident mild = packs[(int)region, slot];
            if (card?.Finale == true)
            {
                // Rally support equipment between the five landscape transitions.
                // Keep one slot regional so the ground still matches the scenery.
                mild =
                    slot == 0 ? Incident.Confetti
                    : slot == 1 ? Incident.Flares
                    : packs[(int)region, (int)(plan.Pick(block, 4182) * 3)];
            }
            return strong && major ? mild + 1 : mild;
        }

        public bool Suits(Biome region, bool traverse)
        {
            if (!Active)
                return true;
            Incident first = Major ? kind - 1 : kind;
            if (first is Incident.Confetti or Incident.Flares)
                return traverse;
            for (int i = 0; i < 3; i++)
                if (first == packs[(int)region, i])
                    return true;
            return false;
        }

        // Relative coefficient of friction, extra rolling resistance and
        // suspension texture. These only apply under a tyre inside the footprint.
        static (float grip, float drag, float texture) Coating(Incident kind) =>
            kind switch
            {
                Incident.Ford => (.71f, 2.45f, 0f),
                Incident.Timber => (.84f, .9f, .36f),
                Incident.Sand => (.76f, 2.15f, .35f),
                Incident.Whirlwind => (.86f, 1.1f, 0f),
                Incident.Rockfall => (.79f, .72f, .95f),
                Incident.Ice => (.46f, 0f, -.14f),
                Incident.Squall => (.83f, 1.7f, .48f),
                Incident.Works => (.78f, .78f, .81f),
                Incident.Harvest => (.86f, .64f, .3f),
                Incident.Leaves => (.74f, .44f, -.05f),
                Incident.LogSpill => (.87f, .56f, .39f),
                Incident.Ruts => (.77f, 1.92f, .63f),
                Incident.BoomGate => (.82f, .95f, .21f),
                Incident.Washboard => (.91f, .61f, 1.08f),
                Incident.Tumbleweeds => (.82f, 1.3f, .33f),
                Incident.Salt => (.73f, .33f, .14f),
                Incident.Wadi => (.66f, 2.53f, .17f),
                Incident.Waterfall => (.76f, .78f, .06f),
                Incident.CableDrum => (.8f, .67f, .54f),
                Incident.Shale => (.77f, 1.27f, .94f),
                Incident.Cloudbank => (.86f, .13f, -.04f),
                Incident.Slush => (.65f, 1.56f, .42f),
                Incident.Cornice => (.73f, 2.15f, .71f),
                Incident.Springs => (.74f, .73f, -.07f),
                Incident.Sled => (.78f, 1.12f, .22f),
                Incident.Sprinklers => (.8f, .55f, .03f),
                Incident.Pumpkins => (.75f, .65f, .37f),
                Incident.Chaff => (.82f, .81f, .29f),
                Incident.Flock => (.79f, .5f, .41f),
                Incident.Confetti => (.9f, .15f, -.02f),
                Incident.Tyres => (.85f, .32f, .28f),
                Incident.Flares => (.91f, .18f, .14f),
                Incident.Banners => (.87f, .21f, .06f),
                _ => (1f, 0f, 0f),
            };

        public bool Expanded => kind >= Incident.Leaves;
        public float Duration =>
            kind switch
            {
                Incident.LogSpill => 2.25f,
                Incident.BoomGate => 1.75f,
                Incident.Tumbleweeds => 2.32f,
                Incident.CableDrum => 2.28f,
                Incident.Cornice => 2.38f,
                Incident.Sled => 2.45f,
                Incident.Pumpkins => 2.15f,
                Incident.Flock => 4.8f,
                Incident.Tyres => 1.97f,
                Incident.Banners => 1.89f,
                _ => 0,
            };
    }
}
