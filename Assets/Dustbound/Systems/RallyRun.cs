using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed class RallyRun
    {
        public readonly Itinerary plan;
        public readonly Career career;
        public readonly AirScore air = new();
        public readonly int id;
        public readonly string course;

        // Physics runs at 100 Hz. Accumulate in double precision so a long stage
        // does not drift away from its centisecond display or saved time.
        double clock;
        public float seconds
        {
            get => (float)clock;
            set => clock = value;
        }
        public float lastSplit { get; private set; }
        public double metres { get; private set; }
        public float progress,
            drift,
            chain,
            combo = 1,
            clean,
            style,
            points,
            bonus,
            bestSpeed,
            previousBest;
        public float pending,
            driftGrace,
            cleanMetres,
            checkpointClock,
            wrongWay,
            highestDrift;
        public int gates,
            crashes,
            recoveries,
            medal,
            banked,
            sector = 1,
            drifts;
        public bool done,
            personalBest,
            ready;
        public int Total => RoundToInt(points + bonus + style) + air.Points;
        public int Earned => career.earned - startFunds;
        public int blink;
        public int stageCredit;
        public string prize;
        public string note;
        public float noteTime;
        public const int DriftSeconds = 90;
        public static readonly string[] Medals = { "Finish", "Bronze", "Silver", "Gold" };
        int startFunds;
        float lastAt,
            driftSign;
        public float blocked { get; private set; }
        public float Gold =>
            plan.profile == Route.Scenic ? 75
            : plan.profile == Route.Extreme ? 119
            : 94;
        public float Silver => Gold * 1.24f;
        public float Bronze => Gold * 1.56f;
        public bool Timed => plan.mode == EventType.TimeAttack;
        public bool DriftMode => plan.mode == EventType.DriftChallenge;
        public bool Endless => plan.mode == EventType.EndlessRally;

        public RallyRun(Career c, Itinerary route, int car)
        {
            career = c;
            plan = route;
            id = car;
            course = Career.CourseKey(plan);
            previousBest = c.Best(plan)?.seconds ?? 0;
            startFunds = career.earned;
            ready = Timed || DriftMode;
        }

        public void Notice(string text, float time = 2.1f)
        {
            note = text;
            noteTime = time;
            blink++;
        }

        public void Impact(float impulse)
        {
            if (done || impulse < 2.8f)
                return;
            air.Cancel();
            crashes++;
            clean = cleanMetres = 0;
            combo = 1;
            Cancel();
            if (Timed)
            {
                clock += 2;
                Notice("IMPACT     +2.0 S");
            }
            else if (Endless || DriftMode)
            {
                points = Max(0, points - 180);
                Notice("IMPACT     COMBO LOST");
            }
        }

        public void Recover()
        {
            air.Reset();
            recoveries++;
            blocked = 0;
            Cancel();
            combo = 1;
            clean = cleanMetres = 0;
            if (Timed)
            {
                clock += 4;
                Notice("RECOVERY     +4.0 S");
            }
            else if (Endless || DriftMode)
                Notice("BACK ON TRACK");
        }

        void Cancel()
        {
            pending = drift = driftGrace = chain = driftSign = 0;
        }

        void CashSlide()
        {
            if (pending >= 28)
            {
                style += pending;
                drifts++;
                if (plan.mode != EventType.FreeDrive)
                    Notice("DRIFT     +" + RoundToInt(pending).ToString("N0"), 1.05f);
                career.Earn(Clamp((int)(pending * .026f), 2, 85));
            }
            Cancel();
        }

        public void Tick(float dt, RallyCar car, Location where, Highway road)
        {
            if (done)
                return;
            ready = false;
            air.Step(dt, car, where, career);
            // The engine serializes 0.01 s a few nanoseconds below 10 ms.
            // Quantize only the stopwatch so an event ends on the intended tick.
            clock += System.Math.Round((double)dt, 6);
            noteTime = Max(0, noteTime - dt);
            checkpointClock = Max(0, checkpointClock - dt);
            float speed = car.speed,
                kmh = speed * 3.6f;
            blocked =
                speed < 1.6f && car.throttle > .45f && car.hand < .15f && car.braking < .1f ? blocked + dt : 0;
            float ds = Min(1.4f, dt * speed);
            bool near = Abs(where.offset) < where.half + 2.6f;
            bool travelling = car.planted >= 2 && car.forward > 1;
            bestSpeed = Max(kmh, bestSpeed);
            if (car.planted >= 2)
                career.fastest = Max(career.fastest, kmh);
            wrongWay = where.distance < lastAt - .02f && speed > 3 ? wrongWay + dt : 0;
            lastAt = where.distance;
            if (speed > 1.3f && car.planted >= 2)
            {
                metres += ds;
                career.odometer += ds;
                career.driven[id] += ds;
                career.regions[(int)plan.Region((int)where.distance)] += ds;
                if (Endless)
                    career.endless += ds;
                int earned = (int)(metres / 25);
                if (earned > banked)
                {
                    career.Earn((earned - banked) * (Endless ? 5 : 3));
                    banked = earned;
                }
            }
            float next = Max(progress, where.distance);
            float credit = Min(next - progress, ds * 1.42f);
            progress = next;
            if (near && travelling)
            {
                clean += dt;
                cleanMetres += credit;
                if (Endless)
                {
                    var swift = Clamp01((kmh - 32) / 92);
                    var average = Clamp01((float)(metres / Max(1, seconds) / 30));
                    var value = credit * (1 + .87f * swift + .35f * average + Min(clean / 70, .44f));
                    points += value * combo;
                    if (speed > 14)
                        combo = Min(5, combo + dt * .044f);
                }
            }
            else
            {
                combo = Max(1, combo - dt * .17f);
                clean = 0;
            }
            if (where.distance >= sector * 500 && (Timed || Endless))
            {
                if (near && where.distance < sector * 500 + 8)
                {
                    gates++;
                    lastSplit = seconds;
                    checkpointClock = 1.8f;
                    if (Endless)
                    {
                        bonus += 400 * combo;
                        combo = Min(5, combo + .48f);
                        career.Earn(49);
                        Notice("CHECKPOINT  " + gates.ToString("00") + "     +49 CR");
                    }
                }
                else if (Timed)
                {
                    clock += 8;
                    Notice("MISSED GATE     +8.0 S");
                }
                sector++;
            }
            float yaw = Abs(car.angle);
            bool sliding = near && travelling && speed > 6.7f && car.forward > 3 && yaw > 10.5f && yaw < 77;
            if (sliding)
            {
                if (driftSign != 0 && Sign(car.angle) != driftSign && drift > .31f)
                    chain = Min(4, chain + 1);
                driftSign = Sign(car.angle);
                drift += dt;
                driftGrace = .51f;
                float angle = Clamp01((yaw - 6) / 31),
                    fast = Clamp(speed / 20, .4f, 2);
                pending +=
                    dt
                    * (56 + angle * 172)
                    * fast
                    * (1 + Min(.84f, drift * .14f) + chain * .31f)
                    * (Endless ? combo : 1);
                highestDrift = Max(highestDrift, drift);
                career.longest = Max(career.longest, drift);
            }
            else if (driftGrace > 0)
            {
                driftGrace -= dt;
                if (yaw > 86 || speed < 2)
                    Cancel();
                else if (driftGrace <= 0)
                    CashSlide();
            }
            if ((Timed && where.distance >= Itinerary.StageLength) || (DriftMode && seconds >= DriftSeconds))
            {
                CashSlide();
                done = true;
                if (Timed)
                {
                    int ticks = Hundredths(seconds);
                    medal =
                        ticks <= Hundredths(Gold) ? 3
                        : ticks <= Hundredths(Silver) ? 2
                        : ticks <= Hundredths(Bronze) ? 1
                        : 0;
                    seconds = ticks / 100f;
                    personalBest = career.Complete(
                        plan,
                        seconds,
                        medal,
                        crashes == 0 && recoveries == 0 && gates == 4
                    );
                    career.Earn(160 + medal * 155);
                    if (plan.card != null)
                        stageCredit = career.journey.Finish(career, plan.card, out prize);
                }
                else
                {
                    personalBest = Total > career.bestDriftScore;
                    career.bestDriftScore = Max(career.bestDriftScore, Total);
                    career.Earn(Min(620, Total / 16));
                }
            }
            if (Endless)
                career.bestScore = Max(career.bestScore, Total);
            int unlock = career.CheckGoals();
            if (unlock >= 0)
                Notice(Career.Titles[unlock].ToUpperInvariant() + "     +" + Career.Reward[unlock] + " CR", 3.1f);
        }

        public static int Hundredths(float t) => Max(0, RoundToInt(t * 100));

        public static string Clock(float t) => FormatClock(Hundredths(t));

        // The HUD can advance a hundred times per second. Write all three fields
        // directly into the final string, including the leading zeroes.
        public static string FormatClock(int ticks)
        {
            if (ticks >= 600000)
                return $"{ticks / 6000:00}:{ticks / 100 % 60:00}.{ticks % 100:00}";

            return string.Create(8, ticks, static (s, n) =>
            {
                (n / 6000).TryFormat(s, out _, "D2");
                s[2] = ':';
                (n / 100 % 60).TryFormat(s.Slice(3), out _, "D2");
                s[5] = '.';
                (n % 100).TryFormat(s.Slice(6), out _, "D2");
            });
        }
    }
}
