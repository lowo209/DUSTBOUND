using System.Runtime.InteropServices;
using Unity.Netcode;
using UnityEngine;

namespace Dustbound
{
    // Fixed-size messages. Nothing from the connection is used as a path, rich
    // text, a prefab name, an arbitrary array size, or an index into a save.
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct DriverCard : INetworkSerializeByMemcpy
    {
        public const int Limit = 10;
        const string Letters = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-";
        public ulong tag;
        public byte car,
            paint,
            finish,
            wheel,
            rim,
            number,
            pattern,
            decal,
            spoiler,
            flap,
            lift,
            parts;

        public static ulong Encode(string name)
        {
            ulong result = 0;
            int n = 0;
            if (name != null)
                foreach (char c in name)
                {
                    int i = Letters.IndexOf(char.ToUpperInvariant(c));
                    if (i <= 0)
                        continue;
                    result |= (ulong)i << (n * 6);
                    if (++n == Limit)
                        break;
                }
            return result;
        }

        public string Name
        {
            get
            {
                var c = new char[Limit];
                int n = 0;
                for (ulong v = tag; v != 0 && n < Limit; v >>= 6)
                {
                    int i = (int)(v & 63);
                    if (i == 0 || i >= Letters.Length)
                        break;
                    c[n++] = Letters[i];
                }
                return new string(c, 0, n);
            }
        }

        public static DriverCard From(string name, int vehicle, Outfit o) =>
            new()
            {
                tag = Encode(name),
                car = (byte)vehicle,
                paint = (byte)o.paint,
                finish = (byte)o.finish,
                wheel = (byte)o.wheel,
                rim = (byte)o.rim,
                number = (byte)o.number,
                pattern = (byte)o.pattern,
                decal = (byte)o.decal,
                spoiler = (byte)o.spoiler,
                flap = (byte)o.flap,
                lift = (byte)o.lift,
                parts = (byte)(o.parts & 63),
            };

        public bool Valid =>
            tag != 0
            && Encode(Name) == tag
            && car < Career.Fleet
            && paint < Outfit.Colours.Length
            && finish < Outfit.Finishes.Length
            && wheel < Outfit.WheelNames.Length
            && rim < Outfit.RimNames.Length
            && number <= 99
            && pattern < Outfit.LiveryNames.Length
            && decal < Outfit.Decals.Length
            && spoiler < Outfit.Wings.Length
            && flap < Outfit.Flaps.Length
            && lift < Outfit.Heights.Length
            && parts < 64;

        public Seat Seat(string name) =>
            new(
                name,
                car,
                new Outfit
                {
                    paint = paint,
                    finish = finish,
                    wheel = wheel,
                    rim = rim,
                    number = number,
                    pattern = pattern,
                    decal = decal,
                    spoiler = spoiler,
                    flap = flap,
                    lift = lift,
                    parts = parts,
                }
            );
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct GridEntry : INetworkSerializeByMemcpy
    {
        public ulong owner;
        public DriverCard driver;
        public byte flags;
        public bool Ready => (flags & 1) != 0;
        public bool Loaded => (flags & 2) != 0;
        public bool Gone => (flags & 4) != 0;
    }

    public enum RoundState : byte
    {
        Open,
        Loading,
        Running,
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct Lineup : INetworkSerializeByMemcpy
    {
        public const int Capacity = 4;
        public RoundState state;
        public RaceMode mode;
        public Sun light;
        public byte count;
        public int revision,
            heat;
        public double green;
        GridEntry a,
            b,
            c,
            d;

        public GridEntry this[int slot]
        {
            get =>
                slot switch
                {
                    0 => a,
                    1 => b,
                    2 => c,
                    3 => d,
                    _ => default,
                };
            set
            {
                switch (slot)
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
                }
            }
        }

        public int Slot(ulong owner)
        {
            for (int i = 0; i < count; i++)
                if (this[i].owner == owner)
                    return i;
            return -1;
        }

        public bool CanLaunch
        {
            get
            {
                if (state != RoundState.Open || count < 2 || count > Capacity)
                    return false;
                for (int i = 0; i < count; i++)
                    if (this[i].driver.tag == 0 || this[i].Gone || i > 0 && !this[i].Ready)
                        return false;
                return true;
            }
        }

        public string Display(int i)
        {
            var info = this[i].driver;
            if (info.tag == 0)
                return "Joining";
            string text = info.Name;
            for (int k = 0; k < count; k++)
            {
                if (i == k || info.tag != this[k].driver.tag)
                    continue;
                return text.Substring(0, Mathf.Min(text.Length, DriverCard.Limit - 2)) + "-" + (i + 1);
            }
            return text;
        }

        public Seat[] Seats()
        {
            var seats = new Seat[count];
            for (int i = 0; i < count; i++)
                seats[i] = this[i].driver.Seat(Display(i));
            return seats;
        }

        public void Remove(int slot)
        {
            if (slot < 0 || slot >= count)
                return;
            for (int i = slot; i < count - 1; i++)
                this[i] = this[i + 1];
            this[--count] = default;
        }

        public void ResetReady()
        {
            revision++;
            for (int i = 0; i < count; i++)
            {
                var e = this[i];
                e.flags = 0;
                this[i] = e;
            }
        }
    }
}
