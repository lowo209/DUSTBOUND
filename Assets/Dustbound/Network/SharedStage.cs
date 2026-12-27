using System.Runtime.InteropServices;
using Unity.Netcode;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Every site on Summit Divide has at most 17 objects. Two bits per prop
    // identify the driver to charge, even if several hits share a network tick.
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct SiteState : INetworkSerializeByMemcpy
    {
        public float start;
        public uint gone;
        public ulong struckBy;

        public void Add(uint mask, int driver)
        {
            mask &= ~gone;
            gone |= mask;
            for (int j = 0; mask != 0; mask >>= 1, j++)
                if ((mask & 1) != 0)
                    struckBy |= (ulong)driver << (j * 2);
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct IncidentSheet : INetworkSerializeByMemcpy
    {
        public int heat;
        SiteState a,
            b,
            c,
            d,
            e,
            f,
            g;
        public SiteState this[int i]
        {
            get =>
                i switch
                {
                    0 => a,
                    1 => b,
                    2 => c,
                    3 => d,
                    4 => e,
                    5 => f,
                    6 => g,
                    _ => default,
                };
            set
            {
                switch (i)
                {
                    case 0:
                        a = value;
                        break;
                    case 1:
                        b = value;
                        break;
                    case 2:
                        c = value;
                        break;
                    case 3:
                        d = value;
                        break;
                    case 4:
                        e = value;
                        break;
                    case 5:
                        f = value;
                        break;
                    case 6:
                        g = value;
                        break;
                }
            }
        }
    }

    public sealed partial class RaceWire
    {
        // Authorization is based on the car envelope at the host's accepted
        // samples. No client RPC can request the removal of a specific obstacle.
        void Strike(Racer driver, in CarFrame pose, float distance)
        {
            if (pose.velocity.sqrMagnitude < .43f)
                return;
            var sheet = Incidents.Value;
            var sites = active.events.sites;
            for (int i = 0; i < sites.Count; i++)
            {
                var site = sites[i];
                if (Abs(distance - site.at) > 62 || site.Falling)
                    continue;
                uint hit = site.props.SharedContact(pose.position, pose.rotation, driver.car.spec);
                if (hit == 0)
                    continue;
                var state = sheet[i];
                state.Add(hit, driver.slot);
                sheet[i] = state;
                site.props.ApplyShared(active.game, state.gone, state.struckBy, active.me.slot);
                Incidents.Value = sheet;
            }
        }

        void StageClock(RaceHeat race)
        {
            var sheet = Incidents.Value;
            if (sheet.heat != race.round)
                return;
            var sites = race.events.sites;
            bool changed = false;
            for (int i = 0; i < sites.Count; i++)
            {
                var site = sites[i];
                var state = sheet[i];
                if (IsServer && site.Falling && site.start < 0 && site.WithinReach(race, race.Leader))
                {
                    state.start = Max(.001f, race.seconds);
                    sheet[i] = state;
                    changed = true;
                }
                if (state.start > 0)
                    site.start = state.start;
                site.Advance(race.game, race.seconds, race.Leader, race.me.Distance, false);
                if (!IsServer && state.gone != site.props.Removed)
                    site.props.ApplyShared(race.game, state.gone, state.struckBy, race.me.slot);
            }
            if (changed)
                Incidents.Value = sheet;
        }
    }
}
