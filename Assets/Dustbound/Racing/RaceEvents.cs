using System.Collections.Generic;
using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One instance per pass, shared by the whole grid. A rockfall starts from
    // the leader's approach and runs on race time. It cannot rewind or restart
    // for a trailing player. The full opposite half of the carriageway is clear.
    public sealed class RaceEvents
    {
        public sealed class Site
        {
            public readonly Roadside props;
            public readonly int at,
                side,
                rocks;
            public float start = -1;
            public bool Active => side != 0 && props.Removed != ((1UL << props.Count) - 1);
            public bool Falling => rocks > 0 && props.Progress < 1;
            public string Label => rocks > 0 ? "ROCKSLIDE" : "ROADWORKS";

            public Site(RaceTrack track, Transform parent, Look look, int station, int edge, int fall, bool hard)
            {
                at = station;
                side = edge;
                rocks = fall;
                props = new Roadside(parent, look.paint);
                var b = props.art;
                var rng = new Dice(3013 + at);
                for (int n = 0; n < fall; n++)
                {
                    int s = at + (n % 3 - 1) * 16 + (n / 3) * 4;
                    var row = track.Main(s);
                    float radius = rng.R(1.13f, 1.58f);
                    float lane = (n % 3 == 1 ? 1.66f : 3.72f) + n / 3 * 2.83f;
                    var place = row.At(lane * side) + Vector3.up * (radius * .6f);
                    int first = b.Count;
                    b.Boulder(
                        place,
                        new(radius, radius * 1.14f, radius * .98f),
                        Hex(0x59606c) * rng.R(.76f, 1.39f),
                        8
                    );
                    b.Boulder(
                        place + Vector3.up * (radius * .64f),
                        new(radius * .64f, radius * .55f, radius * .53f),
                        Hex(0x8d99a2),
                        5
                    );
                    props.Add(
                        Prop.Scree,
                        first,
                        place,
                        new(radius * 1.79f, radius * 1.72f, radius * 1.78f),
                        track.Facing(s, Fork.Tunnel),
                        row.side * (side * (28 - lane)) + Vector3.up * rng.R(18, 28),
                        delay: rng.R(0, .35f)
                    );
                }
                for (int i = 0; i < 9; i++)
                {
                    int s = at + (i - 4) * 12;
                    var row = track.Main(s);
                    var q = track.Facing(s, Fork.Tunnel);
                    int sign = edge == 0 ? i % 2 * 2 - 1 : edge;
                    float encroach =
                        edge == 0 ? -.3f
                        : hard ? 3.92f
                        : 2.1f;
                    if (edge != 0 && fall == 0 && i == 4)
                        encroach = 6.83f;
                    float lane = row.half - Lerp(-.39f, encroach, 1 - Abs(i - 4) * .25f);
                    var place = row.At(sign * lane);
                    int first = b.Count;
                    if (i == 4 && edge != 0 && fall == 0)
                    {
                        b.Box(place + Vector3.up * .83f, new(4.34f, .78f, .24f), cream, q);
                        for (int j = -2; j <= 2; j++)
                            b.Box(
                                place + q * new Vector3(j * .82f, .83f, -.132f),
                                new(.43f, .78f, .05f),
                                signal,
                                q * Quaternion.Euler(0, 0, -18)
                            );
                        for (int k = -1; k <= 1; k += 2)
                            b.Box(place + q * new Vector3(k * 1.55f, .5f, 0), new(.21f, 1.14f, .38f), InkBlue, q);
                        props.Add(Prop.Barricade, first, place + Vector3.up * .63f, new(4.33f, 1.26f, .39f), q);
                    }
                    else if (hard && i % 3 == 1)
                    {
                        b.Tube(place, place + Vector3.up * 1.3f, .54f, .56f, signal, 8);
                        b.Tube(place + Vector3.up * .73f, place + Vector3.up * .97f, .57f, .57f, cream, 8, false);
                        b.Tube(place + Vector3.up * 1.27f, place + Vector3.up * 1.36f, .56f, .56f, InkBlue, 8);
                        props.Add(Prop.Barrel, first, place + Vector3.up * .68f, new(1.12f, 1.35f, 1.12f), q);
                    }
                    else
                    {
                        b.Box(place + Vector3.up * .089f, new(.75f, .15f, .75f), InkBlue, q);
                        b.Tube(place, place + Vector3.up * .97f, .35f, .078f, signal, 6);
                        b.Tube(
                            place + Vector3.up * .49f,
                            place + Vector3.up * .69f,
                            .228f,
                            .178f,
                            cream,
                            6,
                            false
                        );
                        props.Add(Prop.Cone, first, place + Vector3.up * .48f, new(.6f, .96f, .6f), q);
                    }
                }
                props.Build();
                props.Show(true);
            }

            public void Advance(DustGame game, float clock, float leader, float me, bool authority)
            {
                if (!Falling)
                    return;
                if (authority && start < 0 && leader >= at - 204)
                    start = clock;
                if (start >= 0)
                    props.Advance(game, Vector3.zero, (clock - start) / 2.14f, Abs(at - me) < 190);
            }
        }

        public readonly List<Site> sites = new(8);

        public RaceEvents(CourseArt art, Look look, RaceMode mode)
        {
            if (mode == RaceMode.TimeAttack)
                return;
            bool hard = mode == RaceMode.Chaos;
            void Add(int s, int side, int n = 0) =>
                sites.Add(new Site(art.road, art.root, look, s, side, n, hard));
            Add(156, hard ? -1 : 0);
            Add(520, 1, hard ? 8 : 5);
            Add(732, hard ? -1 : 0, hard ? 6 : 0);
            Add(1748, hard ? 1 : 0, hard ? 7 : 0);
            Add(1996, -1, hard ? 8 : 5);
            Add(2292, 1);
            Add(2496, hard ? -1 : 0, hard ? 7 : 0);
        }

        public Site Next(float s, float horizon = 208)
        {
            for (int i = 0; i < sites.Count; i++)
            {
                var site = sites[i];
                float distance = site.at - s;
                if (distance > horizon)
                    break;
                if (distance >= -28 && site.Active)
                    return site;
            }
            return null;
        }

        public void Advance(DustGame game, float clock, float leader, float me, bool authority)
        {
            for (int i = 0; i < sites.Count; i++)
                sites[i].Advance(game, clock, leader, me, authority);
        }

        public void Contacts(DustGame game, RallyCar car, float s, float dt)
        {
            for (int i = 0; i < sites.Count; i++)
            {
                var zone = sites[i];
                if (Abs(s - zone.at) > 62 || zone.Falling)
                    continue;
                zone.props.Interact(
                    game,
                    Vector3.zero,
                    car,
                    dt,
                    car == game.car || Abs(s - game.loc.distance) < 57
                );
            }
        }

        public void Release()
        {
            for (int i = 0; i < sites.Count; i++)
                sites[i].props.Release();
            sites.Clear();
        }
    }
}
