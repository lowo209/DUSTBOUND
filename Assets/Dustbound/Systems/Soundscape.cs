using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One persistent voice per layer, crossfaded by throttle and actual contact mix.
    public sealed class Soundscape
    {
        readonly GameObject root;
        readonly AudioSource music,
            coast,
            pull,
            wind,
            rain,
            skid,
            fx;
        readonly AudioSource[] tyres = new AudioSource[7];
        readonly AudioClip[] engines = new AudioClip[12];
        readonly AudioClip click,
            select,
            impact,
            goal,
            shift,
            relief,
            burble;
        static readonly float[] PulseRate = { 3190, 3770, 3560, 3130, 3960, 3090 };
        static readonly float[] ExhaustMix = { .81f, .94f, .91f, .80f, 1, .76f };
        readonly float[] amount = new float[7];
        float prevLanding,
            lastGas,
            loaded,
            popDelay;
        int gear,
            vehicle = -1,
            notice;
        Page last;
        readonly Preferences prefs;

        AudioClip Load(string name) => Resources.Load<AudioClip>("Sound/" + name);

        AudioSource Voice(string name, string clip)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(root.transform, false);
            var src = obj.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0;
            src.volume = 0;
            if (clip != null)
            {
                src.clip = Load(clip);
                src.Play();
            }
            return src;
        }

        public Soundscape(Preferences options)
        {
            prefs = options;
            root = new GameObject("Rally radio");
            music = Voice("Wayward", "Wayward");
            coast = Voice("Exhaust", null);
            pull = Voice("Intake", null);
            wind = Voice("Air", "Air");
            rain = Voice("Weather", "Rain");
            skid = Voice("Scrub", "Slip");
            for (int i = 0; i < 7; i++)
                tyres[i] = Voice(((Surface)i).ToString(), "Surface" + i);
            for (int i = 0; i < 6; i++)
            {
                engines[i] = Load("Coast" + i);
                engines[6 + i] = Load("Pull" + i);
            }
            fx = Voice("Punctuation", null);
            fx.loop = false;
            fx.volume = 1;
            click = Load("Tap");
            select = Load("Select");
            impact = Load("Impact");
            goal = Load("Goal");
            shift = Load("Shift");
            relief = Load("Relief");
            burble = Load("Burble");
        }

        public void Alert(bool major) =>
            fx.PlayOneShot(major ? goal : select, prefs.effects * (major ? .43f : .32f));

        float nextProp;

        public void PropHit(Prop prop, float speed)
        {
            if (Time.time < nextProp || prop == Prop.Shrub && speed < 4)
                return;
            nextProp = Time.time + .085f;
            bool light = prop == Prop.Shrub || prop == Prop.Marker;
            fx.PlayOneShot(
                light ? click : impact,
                prefs.effects * Clamp(speed * .019f, .07f, light ? .16f : .46f)
            );
        }

        public void Tap() => fx.PlayOneShot(click, prefs.effects * .21f);

        public void Select() => fx.PlayOneShot(select, prefs.effects * .34f);

        public void Crash(float strength) =>
            fx.PlayOneShot(impact, prefs.effects * Clamp(strength * .074f, .17f, .94f));

        public void Update(DustGame game, float dt)
        {
            var car = game.car;
            bool driving = game.page == Page.Race;
            float t = 1 - Exp(-dt * 12);
            float gain = driving ? prefs.effects : 0;
            AudioListener.volume = prefs.volume;
            if (last != game.page)
            {
                if (game.page == Page.Results)
                    fx.PlayOneShot(goal, prefs.effects * .51f);
                last = game.page;
            }
            music.volume = Lerp(
                music.volume,
                prefs.music
                    * (
                        driving ? .71f
                        : game.InRun ? .67f
                        : .86f
                    ),
                1 - Exp(-dt * 2.7f)
            );
            rain.volume = Lerp(rain.volume, game.lightRig.wet * prefs.effects * (game.InBay ? .03f : .24f), t);
            float air = 0,
                under = 0,
                slide = 0,
                gas = 0,
                level = 0;
            for (int i = 0; i < 7; i++)
                amount[i] = 0;
            if (car && game.InRun)
            {
                if (vehicle != game.run.id)
                {
                    vehicle = game.run.id;
                    coast.clip = engines[vehicle];
                    pull.clip = engines[6 + vehicle];
                    coast.Play();
                    pull.Play();
                    gear = car.gear;
                    popDelay = lastGas = loaded = 0;
                }
                if (driving && gear != car.gear && car.speed > 5)
                {
                    fx.PlayOneShot(shift, prefs.effects * .46f);
                    if (car.gear > gear && car.spec.boost > .10f && loaded > .45f)
                        fx.PlayOneShot(relief, prefs.effects * (.16f + .53f * car.spec.boost));
                }
                gear = car.gear;
                if (prevLanding < .12f && car.landing > .23f)
                    fx.PlayOneShot(impact, prefs.effects * car.landing * .31f);
                prevLanding = car.landing;
                gas = Abs(car.throttle);
                if (driving && lastGas > .6f && gas < .23f && loaded > .55f && car.rpm > 4850 && popDelay <= 0)
                {
                    popDelay = 1.44f;
                    fx.PlayOneShot(burble, prefs.effects * (car.spec.boost > .12f ? .26f : .16f));
                }
                popDelay -= dt;
                lastGas = gas;
                loaded = MoveTowards(loaded, gas, dt * (gas < loaded ? 4 : 1.55f));
                level = Clamp01(.38f + car.rpm / 12000f) * ExhaustMix[vehicle];
                if (car.shift > .07f)
                    level *= .39f;
                air = InverseLerp(6, 47, car.speed);
                under = InverseLerp(0, 21, car.speed);
                for (int i = 0; i < 4; i++)
                {
                    ref var w = ref car.wheels[i];
                    if (!w.grounded)
                        continue;
                    amount[(int)w.surface] += .25f;
                    slide = Max(slide, w.slip * (w.surface == Surface.Asphalt ? 1 : .24f));
                }
                coast.pitch = Lerp(coast.pitch, Clamp(car.rpm / PulseRate[vehicle], .31f, 2.52f), t);
                pull.pitch = coast.pitch * 1.001f;
                skid.pitch = 1.09f - .24f * slide;
                if (notice != game.run.blink)
                {
                    notice = game.run.blink;
                    if (game.run.noteTime > 0 && game.run.note.Contains("CR"))
                        fx.PlayOneShot(goal, prefs.effects * .36f);
                }
            }
            coast.volume = Lerp(coast.volume, gain * level * (.375f - .252f * gas), t);
            pull.volume = Lerp(pull.volume, gain * level * gas * .418f, t);
            wind.volume = Lerp(wind.volume, gain * air * .33f, t);
            skid.volume = Lerp(skid.volume, gain * InverseLerp(.16f, .82f, slide) * Min(1, under * 3) * .26f, t);
            for (int i = 0; i < 7; i++)
            {
                tyres[i].volume = Lerp(tyres[i].volume, gain * amount[i] * (.254f * under + .23f * slide), t);
                tyres[i].pitch = .71f + under * .55f;
            }
        }

        public void Release()
        {
            if (root)
                Object.Destroy(root);
        }
    }
}
