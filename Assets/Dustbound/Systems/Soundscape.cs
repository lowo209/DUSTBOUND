using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One persistent voice per layer, crossfaded by throttle and actual contact mix.
    public sealed class Soundscape
    {
        readonly GameObject root;
        readonly TourMusic music;
        readonly AudioSource coast,
            pull,
            wind,
            rain,
            skid,
            ford,
            sheet,
            gust,
            fx;
        readonly AudioSource[] traffic;
        readonly AudioSource[] tyres = new AudioSource[7];
        readonly AudioSource[] rivals = new AudioSource[8];
        readonly AudioClip[] engines = new AudioClip[12];
        readonly AudioClip click,
            select,
            impact,
            goal,
            shift,
            relief,
            advisory,
            warning,
            timber,
            brush,
            drum,
            stone,
            service,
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

        // Batch players and automated editor runs should never use the speakers.
        readonly bool silent = Application.isBatchMode;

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
            if (silent)
                AudioListener.volume = 0;
            root = new GameObject("Rally radio");
            music = new TourMusic(Voice("Score A", null), Voice("Score B", null));
            traffic = new[] { Voice("Propeller", null), Voice("Rotor", null), Voice("Diesel", null) };
            foreach (var voice in traffic)
                voice.clip = Load(voice.name);
            coast = Voice("Exhaust", null);
            pull = Voice("Intake", null);
            wind = Voice("Air", "Air");
            rain = Voice("Weather", "Rain");
            skid = Voice("Scrub", "Slip");
            ford = Voice("Shallow water", "Water");
            sheet = Voice("Glaze", "Ice");
            gust = Voice("Crosswind", "Gust");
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
            advisory = Load("Advisory");
            warning = Load("Warning");
            timber = Load("Timber");
            brush = Load("Brush");
            drum = Load("Drum");
            stone = Load("Rockfall");
            service = Load("Service");
        }

        public void Alert(bool major) =>
            fx.PlayOneShot(major ? warning : advisory, prefs.effects * (major ? .39f : .34f));

        public void Restored() => fx.PlayOneShot(service, prefs.effects * .39f);

        float nextLand;

        public void Falling(bool tree, float energy)
        {
            if (Time.time < nextLand)
                return;
            nextLand = Time.time + (tree ? .47f : .19f);
            fx.PlayOneShot(tree ? timber : stone, prefs.effects * (tree ? .42f : .29f) * energy);
        }

        float nextProp;

        public void PropHit(Prop prop, float speed)
        {
            if (Time.time < nextProp || prop == Prop.Shrub && speed < 4)
                return;
            nextProp = Time.time + .085f;
            var clip = prop switch
            {
                Prop.Shrub
                or Prop.Cactus
                or Prop.Bale
                or Prop.Brush
                or Prop.Gourd
                or Prop.Pennant
                or Prop.SnowBlock => brush,
                Prop.Cone or Prop.Barrel or Prop.Marker or Prop.Sign or Prop.Arm or Prop.Reel => drum,
                Prop.Stone or Prop.Scree => stone,
                Prop.Timber or Prop.Fence or Prop.Crate or Prop.Barricade or Prop.Sawlog or Prop.Sledge => timber,
                _ => impact,
            };
            float peak =
                clip == brush ? .33f
                : clip == stone ? .19f
                : clip == drum ? .3f
                : .46f;
            fx.PlayOneShot(clip, prefs.effects * Clamp(speed * .019f, .075f, peak));
        }

        public void Tap() => fx.PlayOneShot(click, prefs.effects * .21f);

        public void Select() => fx.PlayOneShot(select, prefs.effects * .34f);

        public void Crash(float strength) =>
            fx.PlayOneShot(impact, prefs.effects * Clamp(strength * .074f, .17f, .94f));

        static int Bank(int id) =>
            id switch
            {
                6 => 3,
                7 => 2,
                _ => id,
            };

        void Field(RaceHeat race, float gain, float t)
        {
            for (int i = 0; i < rivals.Length; i++)
            {
                var voice = rivals[i];
                var who = race != null && i < race.Count ? race.grid[i] : null;
                float mix = 0;
                if (gain > 0 && who != null && !who.local && who.Racing)
                {
                    var car = who.car;
                    var delta = car.transform.position - race.Subject.car.transform.position;
                    float distance = delta.magnitude;
                    if (distance < 56)
                    {
                        if (voice == null)
                            rivals[i] = voice = Voice("Rival " + i, null);
                        int type = Bank(who.entry.model);
                        var sound = engines[6 + type];
                        if (voice.clip != sound)
                            voice.clip = sound;
                        if (!voice.isPlaying)
                            voice.Play();
                        voice.pitch = Lerp(voice.pitch, Clamp(car.rpm / PulseRate[type], .32f, 2.4f), t);
                        voice.panStereo = Lerp(
                            voice.panStereo,
                            Vector3.Dot(race.Subject.car.transform.right, delta) / Max(7, distance) * .88f,
                            t
                        );
                        float rolloff = 1 - SmoothStep(0, 1, distance / 56);
                        mix = gain * rolloff * rolloff * Lerp(.038f, .137f, Abs(car.throttle));
                    }
                }
                if (voice == null)
                    continue;
                voice.volume = Lerp(voice.volume, mix, t);
                if (mix <= 0 && voice.volume < .001f && voice.isPlaying)
                    voice.Stop();
            }
        }

        // Use the nearest audible mechanism. Only keep another voice live
        // briefly while the previous loop is fading away.
        void Passing(RoadLife scenery, float gain, float t)
        {
            for (int i = 0; i < traffic.Length; i++)
            {
                var voice = traffic[i];
                float level = (int)scenery.engine == i + 1 ? Min(.34f, scenery.volume * .54f) * gain : 0;
                if (level > .001f)
                {
                    bool fresh = !voice.isPlaying;
                    voice.pitch = Lerp(voice.pitch, scenery.pitch, fresh ? 1 : t);
                    voice.panStereo = Lerp(voice.panStereo, scenery.pan, fresh ? 1 : t);
                    if (fresh)
                        voice.Play();
                }
                else if (!voice.isPlaying)
                    continue;
                voice.volume = gain > 0 ? Lerp(voice.volume, level, t) : 0;
                if (level <= .001f && voice.volume <= .001f)
                {
                    voice.volume = 0;
                    voice.Stop();
                }
            }
        }

        public void Update(DustGame game, float dt)
        {
            var car = game.car;
            bool driving = game.page == Page.Race;
            float t = 1 - Exp(-dt * 12);
            float gain = driving ? prefs.effects : 0;
            AudioListener.volume = silent ? 0f : prefs.volume;
            Field(game.race, gain, t);
            Passing(game.life, gain, t);
            if (last != game.page)
            {
                if (game.page == Page.Results)
                    fx.PlayOneShot(goal, prefs.effects * .51f);
                last = game.page;
            }
            music.Update(game, prefs.music, dt);
            rain.volume = Lerp(rain.volume, game.lightRig.wet * prefs.effects * (game.InBay ? .03f : .24f), t);
            float water = 0,
                ice = 0,
                localWind = 0;
            float air = 0,
                under = 0,
                slide = 0,
                gas = 0,
                level = 0;
            for (int i = 0; i < 7; i++)
                amount[i] = 0;
            if (car && game.InRun && game.race?.me.Finished != true)
            {
                int bank = Bank(game.run.id);
                if (vehicle != bank)
                {
                    vehicle = bank;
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
                    float cover = .25f * w.coverage;
                    switch (w.patch.Layer())
                    {
                        case ContactLayer.Water:
                            water += cover;
                            break;
                        case ContactLayer.Ice:
                            ice += cover;
                            break;
                        case ContactLayer.Sand:
                        case ContactLayer.Ripples:
                            amount[(int)Surface.Sand] += cover;
                            break;
                        case ContactLayer.Scree:
                        case ContactLayer.Salt:
                        case ContactLayer.Seed:
                            amount[(int)Surface.Gravel] += cover;
                            break;
                        case ContactLayer.Mud:
                            amount[(int)Surface.Mud] += cover;
                            break;
                        case ContactLayer.Straw:
                        case ContactLayer.Paper:
                        case ContactLayer.Leaves:
                            amount[(int)Surface.Grass] += cover;
                            break;
                        case ContactLayer.Powder:
                        case ContactLayer.Slush:
                            amount[(int)Surface.Snow] += cover;
                            break;
                        case ContactLayer.Rubber:
                            amount[(int)Surface.Asphalt] += cover;
                            break;
                        default:
                            cover = 0;
                            break;
                    }
                    amount[(int)w.surface] += .25f - cover;
                    slide = Max(slide, w.slip * (w.surface == Surface.Asphalt ? 1 : .24f) * (1 - cover * 2));
                }
                var e = game.warning;
                if (
                    e.kind
                    is Incident.Whirlwind
                        or Incident.Squall
                        or Incident.Gust
                        or Incident.Cloudbank
                        or Incident.Tumbleweeds
                        or Incident.Chaff
                        or Incident.Banners
                )
                {
                    float offset = e.at - game.loc.distance;
                    localWind =
                        SmoothStep(0, 1, InverseLerp(82, 14, offset))
                        * SmoothStep(0, 1, InverseLerp(-e.Radius, -5, offset));
                    gust.panStereo = e.side * .37f;
                    gust.pitch =
                        e.kind == Incident.Squall ? 1.18f
                        : e.kind == Incident.Whirlwind ? .86f
                        : 1;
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
            gust.volume = Lerp(gust.volume, gain * localWind * .339f, t);
            ford.volume = Lerp(ford.volume, gain * Sqrt(water) * Min(1, under * 1.6f) * .48f, t);
            ford.pitch = .78f + .37f * under;
            sheet.volume = Lerp(sheet.volume, gain * ice * (.26f * under + .22f * slide), t);
            sheet.pitch = .68f + under * .61f;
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
