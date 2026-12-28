namespace Dustbound
{
    public sealed partial class RoadLife
    {
        // Follow the named courses, including when a new championship
        // shuffles the forks. Leave some stretches of empty sky around
        // the bigger ground sequences, and keep the airstrip exclusive.
        static readonly Show[,] Airshows =
        {
            // Sunfields
            { Show.Tow, Show.Quiet, Show.Flock, Show.Kites, Show.Balloons },
            { Show.Flock, Show.Balloons, Show.Quiet, Show.Migration, Show.Quiet },
            { Show.Migration, Show.Plane, Show.Kites, Show.Quiet, Show.Wing },
            { Show.Balloons, Show.Quiet, Show.Patrol, Show.Flock, Show.Tow },
            { Show.Wing, Show.Kites, Show.Quiet, Show.Balloons, Show.Roll },
            { Show.Quiet, Show.Tow, Show.Flock, Show.Quiet, Show.Crossing },
            // Cedar Valley
            { Show.Migration, Show.Quiet, Show.Flock, Show.Kites, Show.Quiet },
            { Show.Load, Show.Flock, Show.Quiet, Show.Patrol, Show.Migration },
            { Show.Kites, Show.Migration, Show.Quiet, Show.Flock, Show.Wing },
            { Show.Flock, Show.Quiet, Show.Rescue, Show.Kites, Show.Load },
            { Show.Patrol, Show.Kites, Show.Migration, Show.Quiet, Show.Gliders },
            { Show.Quiet, Show.Load, Show.Flock, Show.Gliders, Show.Patrol },
            // Copper Sands
            { Show.Kites, Show.Quiet, Show.Plane, Show.Migration, Show.Balloons },
            { Show.Balloons, Show.Roll, Show.Quiet, Show.Kites, Show.Gliders },
            { Show.Patrol, Show.Quiet, Show.Kites, Show.Plane, Show.Quiet },
            { Show.Wing, Show.Kites, Show.Quiet, Show.Tow, Show.Flock },
            { Show.Plane, Show.Quiet, Show.Balloons, Show.Kites, Show.Crossing },
            { Show.Roll, Show.Quiet, Show.Patrol, Show.Quiet, Show.Skydivers },
            // High Pass
            { Show.Gliders, Show.Migration, Show.Quiet, Show.Kites, Show.Wing },
            { Show.Flock, Show.Quiet, Show.Wing, Show.Patrol, Show.Kites },
            { Show.Kites, Show.Gliders, Show.Quiet, Show.Migration, Show.Rescue },
            { Show.Rescue, Show.Wing, Show.Quiet, Show.Kites, Show.Gliders },
            { Show.Quiet, Show.Kites, Show.Quiet, Show.Rescue, Show.Wing },
            { Show.Wing, Show.Quiet, Show.Gliders, Show.Kites, Show.Skydivers },
            // Frostline
            { Show.Rescue, Show.Quiet, Show.Wing, Show.Migration, Show.Kites },
            { Show.Migration, Show.Wing, Show.Quiet, Show.Kites, Show.Flock },
            { Show.Quiet, Show.Rescue, Show.Quiet, Show.Gliders, Show.Wing },
            { Show.Gliders, Show.Quiet, Show.Migration, Show.Flock, Show.Rescue },
            { Show.Kites, Show.Flock, Show.Wing, Show.Quiet, Show.Gliders },
            { Show.Wing, Show.Quiet, Show.Quiet, Show.Rescue, Show.Migration },
            // The Traverse
            { Show.Tow, Show.Flock, Show.Skydivers, Show.Gliders, Show.Roll },
            { Show.Balloons, Show.Kites, Show.Quiet, Show.Wing, Show.Migration },
            { Show.Plane, Show.Quiet, Show.Kites, Show.Rescue, Show.Crossing },
            { Show.Migration, Show.Load, Show.Quiet, Show.Gliders, Show.Patrol },
            { Show.Flock, Show.Kites, Show.Quiet, Show.Wing, Show.Skydivers },
            { Show.Wing, Show.Quiet, Show.Quiet, Show.Rescue, Show.Team },
        };

        // Each slot stays between the corresponding gates. Offsets are
        // deterministic without touching the seeded hazard generator.
        static int FlightOffset(StageCard card, int index)
        {
            int k = (card.layout + 1) * 317 + card.region * 23 + index * 149;
            return (k * (k + 19) % 81) - 40;
        }
    }
}
