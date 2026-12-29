// Desktop dragons. Builds with the C# compiler that ships with Windows (see build.ps1), so C# 5 syntax only.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WF = System.Windows.Forms;

// ---------- The world the dragon can stand on ----------

public class Perch { public IntPtr Id; public Rect R; }

public abstract class Desk
{
    public abstract Rect Work { get; }
    public abstract Point Cursor { get; }
    public abstract double UserIdleSeconds { get; }
    public abstract int Hour { get; }
    public abstract List<Perch> Windows();      // front to back

    // The window is there and its top edge is not covered at x.
    public Perch Visible(IntPtr id, double x)
    {
        foreach (Perch p in Windows())
        {
            if (p.Id == id) return p;
            if (p.R.Contains(new Point(x, TopOf(id) + 4))) return null;
        }
        return null;
    }
    double TopOf(IntPtr id)
    {
        foreach (Perch p in Windows()) if (p.Id == id) return p.R.Top;
        return double.NaN;
    }
}

// ---------- Who they are ----------

public class Kind
{
    public string Id, Name, Him, Mood, Land;
    public double Size, Pace = 1, Top;                  // Top: where words start, above the horns
    public Point Mouth, Fire, Eat, Nap;                 // where the mouth is in the pictures: standing, breathing fire, eating, asleep
    public bool Flames = true, Clingy;
    public double[] Days;                               // chance to walk, stand, lie down, fly, breathe fire; the rest is sleep
    public Color Ink, Words;
    public string[] Grab, Poke, Wake, Pet, Feed, Late, Hungry, Moved, Smoke, Cheeky;

    public static readonly Kind Tairn = new Kind {
        Id = "tairn", Name = "Tairn", Him = "him", Mood = " tolerates you", Size = 0.8, Top = -196,
        Mouth = new Point(116, -104), Fire = new Point(106, -46), Eat = new Point(116, -68), Nap = new Point(120, 3),
        Days = new double[] { 0.32, 0.20, 0.16, 0.18, 0.06 }, Ink = Color.FromRgb(10, 11, 16), Words = Color.FromRgb(243, 231, 196),
        Land = "I will land first.",
        Grab = new string[] { "Unhand me.", "You DARE?", "Put. Me. Down.", "The wingleader will hear of this." },
        Poke = new string[] { "What.", "Do that again. I dare you.", "I am not a pet.", "Hmph.", "Poke the dragon. Clever.", "I bite. Ask the last one.", "Do I look clickable to you?" },
        Wake = new string[] { "This had better be important." },
        Pet = new string[] { "Tell no one of this.", "...Lower. There.", "Acceptable.", "The wingleader never does this.", "I am allowing it. Briefly." },
        Feed = new string[] { "Finally. Sheep.", "Adequate.", "Was this fresh?", "You may live." },
        Late = new string[] { "You should be asleep.", "Even dragons rest.", "Bed. Or should I get the wingleader?", "Nothing good is typed at this hour.", "Close the laptop, or I will close it." },
        Hungry = new string[] { "Bring me a sheep.", "I hunger. You look slow.", "That cursor looks edible.", "Feed me, or I start with the icons." },
        Moved = new string[] { "WHO MOVED THAT?", "Insolence." },
        Cheeky = new string[] {
            "Focus. Or should I get the wingleader?",
            "Focus.",
            "The wingleader would be finished by now.",
            "That tab again? Really?",
            "You call that work?",
            "Procrastinating? Bold, for someone so flammable.",
            "Shall I burn your to-do list? Quicker.",
            "I have eaten people for less.",
            "Is that a break? How human.",
            "Sit up straight. You are embarrassing me.",
            "I could help. But this is funnier.",
            "Stop staring at me and type.",
            "Three hundred emails? Coward. Open one.",
            "The wingleader is watching. So am I.",
            "Drink water. I refuse to carry you.",
            "Impressive. For a small, soft creature.",
            "Get on with it. I am very old and very bored.",
            "Do not make me come up there.",
            "I am not proud of you. I am... less annoyed." } };

    public static readonly Kind Sgaeyl = new Kind {
        Id = "sgaeyl", Name = "Sgaeyl", Him = "her", Mood = " is judging you", Size = 0.72, Top = -196,
        Mouth = new Point(120, -113), Fire = new Point(113, -54), Eat = new Point(121, -75), Nap = new Point(125, 3),
        Days = new double[] { 0.28, 0.26, 0.18, 0.16, 0.07 }, Ink = Color.FromRgb(7, 14, 36), Words = Color.FromRgb(220, 232, 255),
        Land = "I do not eat in the air. I have manners.",
        Grab = new string[] { "Remove your hand while you still have it.", "Brave. And brief.", "I will remember this.", "No." },
        Poke = new string[] { "Once is a mistake.", "I have burned people for blinking.", "You are not my rider.", "Try that with the wingleader watching.", "Charming. Stop.", "I am choosing not to bite you." },
        Wake = new string[] { "Someone had better be on fire.", "You woke me. Interesting choice." },
        Pet = new string[] { "Hm. You may continue.", "If Tairn asks, this never happened.", "Behind the horns. Properly.", "You are braver than you look." },
        Feed = new string[] { "At last, some respect.", "I prefer to catch my own.", "One goat? For me?", "Good. You are learning." },
        Late = new string[] { "The wingleader sleeps. So should you.", "Night is for hunting. You are typing.", "Go to bed before I make it an order." },
        Hungry = new string[] { "I am hungry. That is your problem now.", "Feed me. I will not ask nicely.", "Something small is going missing soon." },
        Moved = new string[] { "I was sitting there.", "Move that again. I dare you." },
        Cheeky = new string[] {
            "The wingleader is mine. Get your own.",
            "He would have done that in half the time.",
            "I have seen fledglings focus better.",
            "Back straight. Eyes forward. Work.",
            "I am not angry. This is my face.",
            "You missed a comma. I noticed.",
            "Fear is a fine reason to finish early.",
            "Another meeting? Shall I burn it down?",
            "I like you. Do not make it strange.",
            "Impress me. It has been a slow century.",
            "That excuse was weak. Try another.",
            "Someone has to be the pretty one." } };

    public static readonly Kind Andarna = new Kind {
        Id = "andarna", Name = "Andarna", Him = "her", Mood = " adores you", Size = 0.46, Pace = 1.5, Top = -167, Flames = false, Clingy = true,
        Mouth = new Point(96, -86), Fire = new Point(83, -39), Eat = new Point(92, -57), Nap = new Point(96, 4),
        Days = new double[] { 0.34, 0.12, 0.10, 0.22, 0.09 }, Ink = Color.FromRgb(44, 25, 6), Words = Color.FromRgb(255, 235, 178),
        Land = "Wait, wait, I'm coming down!",
        Grab = new string[] { "Wheee!", "Higher! Higher!", "Are we flying? Is this flying?", "Throw me! Throw me!" },
        Poke = new string[] { "Hi!", "That tickles!", "Do it again!", "Boop!", "Are we playing? I love playing!", "I poked you back. In my head." },
        Wake = new string[] { "Is it morning? Is it snacks?", "Five more minutes..." },
        Pet = new string[] { "You're my favourite.", "Don't stop, don't stop!", "I'm purring. Dragons can purr.", "Tairn says he hates this. He's lying." },
        Feed = new string[] { "Snack! Snack! Snack!", "Is there another one?", "I shared! With myself.", "Mmmf. Thank you!" },
        Late = new string[] { "I'm not sleepy. You're sleepy.", "Can we have a bedtime story?", "It's dark out. Stay with me?" },
        Hungry = new string[] { "Is it snack time? It feels like snack time.", "My tummy is roaring. Better than I do.", "Can I eat the bin? It's full of things." },
        Moved = new string[] { "Whoa! Do that again!", "Hey! I was napping there!" },
        Smoke = new string[] { "Almost!", "Did you see that? Smoke!", "Soon. Really soon.", "That was basically fire." },
        Cheeky = new string[] {
            "Whatcha doing?",
            "Can I press a key? Just one?",
            "I helped! I watched the whole time.",
            "You're doing great. I don't know what it is, but great!",
            "When I'm big I'll be even bigger than Tairn.",
            "Is that the important tab or the fun tab?",
            "I counted your icons. There are lots.",
            "Take a break! With me! Right now!",
            "I won't tell Tairn you stopped working.",
            "Did you drink water? I drank a puddle.",
            "Sgaeyl smiled at me once. I think.",
            "I like it when you laugh at the screen." } };

    public static readonly Kind[] All = { Tairn, Sgaeyl, Andarna };
}

// ---------- Conversations between them ----------

public class Company
{
    public readonly List<Dragon> Here = new List<Dragon>(); public int Scenes;
    readonly Random rng; string[] talk; int line; double wait = 25;
    public Company(Random r) { rng = r; }

    static readonly string[][] Talks = {
        new string[] { "tairn:Focus. Or should I get the wingleader?", "sgaeyl:The wingleader is busy. I am not." },
        new string[] { "andarna:Can I breathe fire now?", "tairn:No.", "andarna:...Now?" },
        new string[] { "andarna:I caught the mouse!", "tairn:That was the cursor." },
        new string[] { "sgaeyl:You slept all morning.", "tairn:I was guarding the taskbar.", "sgaeyl:With your eyes closed." },
        new string[] { "andarna:Are we there yet?", "sgaeyl:We live here." },
        new string[] { "sgaeyl:Your human is slouching.", "tairn:I have mentioned it. Twice." },
        new string[] { "andarna:Tairn, watch this!", "tairn:I am watching.", "andarna:You blinked!" },
        new string[] { "tairn:This side of the screen is mine.", "sgaeyl:Is it.", "tairn:...It is ours." },
        new string[] { "andarna:What does this button do?", "sgaeyl:Nothing good.", "tairn:Do not touch the button." },
        new string[] { "sgaeyl:That tab is open again.", "tairn:I saw. I am choosing peace." },
        new string[] { "andarna:I ate an icon!", "sgaeyl:Spit it out.", "andarna:It was only a small one." },
        new string[] { "tairn:Who left gold feathers on my window?", "andarna:...Sgaeyl." , "sgaeyl:Try again, little one." } };

    Dragon Find(string who) { foreach (Dragon d in Here) if (d.Kind.Id == who.Substring(0, who.IndexOf(':'))) return d; return null; }

    public void Step(double dt)
    {
        wait -= dt; if (wait > 0) return;
        if (talk == null)
        {
            string[] t = Talks[rng.Next(Talks.Length)];
            foreach (string l in t) { Dragon who = Find(l); if (who == null || !who.CanTalk || who.Say != null) { wait = 4; return; } }
            talk = t; line = 0; Scenes++;
        }
        Dragon d = Find(talk[line]);
        if (d == null || !d.CanTalk) { talk = null; wait = 60; return; }
        Dragon to = Find(talk[line > 0 ? line - 1 : 1]);
        if (to != null) d.LookAt(to);
        d.Speak(talk[line].Substring(talk[line].IndexOf(':') + 1)); foreach (Dragon o in Here) o.Hush();
        wait = d.Talking + 0.4; line++;
        if (line == talk.Length) { talk = null; wait = 90 + rng.NextDouble() * 110; }
    }
}

// ---------- Brain and body ----------

public enum S { Idle, Loaf, Walk, Fly, Fall, Drag, Sleep, Fire, Eat, Follow }

public class Bit { public double X, Y, VX, VY, Age, Life, Size; public int Type; } // 0 fire 1 smoke 3 zzz 4 crumb

public class Dragon
{
    public const double W = 480, H = 400, FootX = 240, FootY = 330;

    public Desk Desk;
    public Random Rng;
    public readonly Kind Kind; public string Name; public double Size;
    public List<Dragon> Others = new List<Dragon>();       // everyone here, including this one
    readonly Frames frames;
    public bool FollowMouse = false;

    public S State = S.Idle;
    public double X, Y, VX, VY;
    public int Face = 1;
    public double Hunger = 0.2;
    public string Say = null; double sayAge;

    IntPtr surface = IntPtr.Zero;
    double surfaceLeft;
    double t, stateT, stateLen = 2, sayT, checkT, petT, spawnT, chatT = 20;
    double tx, ty; IntPtr tSurface;
    double lie, doze, spread, nuzzle, squash, turn = 1, walk, flap, pitch, happy;
    double lookX, lookY;
    List<Bit> bits = new List<Bit>();

    public Dragon(Desk d, Random r, Kind k)
    {
        Desk = d; Rng = r; Kind = k; Name = k.Name; Size = k.Size; frames = Frames.Of(k.Id);
        X = d.Work.Left + d.Work.Width * (k == Kind.Tairn ? 0.72 : k == Kind.Sgaeyl ? 0.3 : 0.52); Y = d.Work.Top - 20;
        Go(S.Fall, 9);
    }

    double Rand(double a, double b) { return a + Rng.NextDouble() * (b - a); }
    static double Clamp(double v, double a, double b) { return v < a ? a : v > b ? b : v; }
    static double Ease(double v, double target, double rate, double dt) { return v + (target - v) * (1 - Math.Exp(-rate * dt)); }

    // The window he is drawn in, and where his feet are in it. Small dragons get extra room for their words.
    public double ViewW { get { return Math.Max(W * Size, 400); } }
    public double ViewH { get { return H * Size + Math.Max(0, (0.8 - Size) * 190); } }
    public double FeetX { get { return ViewW / 2; } }
    public double FeetY { get { return ViewH - (H - FootY) * Size; } }

    // ----- the others -----
    public bool CanTalk { get { return Grounded() && State != S.Sleep && State != S.Eat && State != S.Fire; } }
    public double Talking { get { return sayT; } }
    public void Hush() { chatT = Math.Max(chatT, 15); }
    public void LookAt(Dragon o) { if (State == S.Idle || State == S.Loaf || State == S.Walk) { Go(S.Idle, 5); if (Math.Abs(o.X - X) > 20) Face = o.X > X ? 1 : -1; } }
    static double Room(Dragon a, Dragon b) { return (a.Size + b.Size) * 95; }
    Dragon Crowding()
    {
        foreach (Dragon o in Others) if (o != this && o.Grounded() && Math.Abs(o.Y - Y) < 90 && Math.Abs(o.X - X) < Room(this, o)) return o;
        return null;
    }
    void MakeRoom(Dragon o)
    {
        int away = X > o.X || (X == o.X && Kind.Size > o.Kind.Size) ? 1 : -1; double edge = away > 0 ? Desk.Work.Right - X : X - Desk.Work.Left;
        if (surface != IntPtr.Zero || edge < 60 + Room(this, o)) { PickFlight(); return; }
        Face = away; Go(S.Walk, Rand(2.5, 5));
    }
    bool Visit()       // the little one likes to land next to somebody big
    {
        foreach (Dragon o in Others)
        {
            if (o == this || !o.Grounded() || o.surface != IntPtr.Zero || Rng.Next(2) == 0) continue;
            double side = X < o.X ? -1 : 1, x = o.X + side * (Room(this, o) + 15);
            if (x < Desk.Work.Left + 80 || x > Desk.Work.Right - 80) x = o.X - side * (Room(this, o) + 15);
            if (x < Desk.Work.Left + 80 || x > Desk.Work.Right - 80 || Math.Abs(x - X) < 120) continue;
            FlyTo(x, Desk.Work.Bottom, IntPtr.Zero); return true;
        }
        return false;
    }

    public void Go(S s, double len) { State = s; stateT = 0; stateLen = len; }
    public void Speak(string s) { if (Say == null) sayAge = 0; Say = s; sayT = 2.2 + s.Length * 0.055; }
    public bool Resting { get { return State == S.Sleep && bits.Count < 6; } }

    public bool Calm { get { return (State == S.Idle || State == S.Loaf || State == S.Sleep) && spread == 0 && Ready(lie) && Ready(doze) && Math.Abs(turn) == 1 && squash < 0.05 && fade >= 1; } }

    static bool Ready(double v) { return v == 0 || v == 1; }
    bool Upright { get { return lie == 0 && doze == 0 && spread == 0 && Math.Abs(turn) == 1; } }
    static double Toward(double v, double goal, double step) { return v < goal ? Math.Min(goal, v + step) : Math.Max(goal, v - step); }

    // ----- things the user does -----

    public void Grab() { surface = IntPtr.Zero; VX = VY = 0; Go(S.Drag, 1e9); if (Rng.NextDouble() < 0.4) Speak(Pick(Kind.Grab)); }
    public void DragTo(double x, double y) { X = x; Y = y; }
    public void Release(double vx, double vy)
    {
        VX = Clamp(vx, -900, 900); VY = Clamp(vy, -900, 900); Go(S.Fall, 9);
    }
    public void Poke()
    {
        if (State == S.Sleep) { Speak(Pick(Kind.Wake)); Go(S.Idle, 3); return; }
        Puff(3);
        if (Rng.NextDouble() < 0.35) BreatheFire(); else Speak(Pick(Kind.Poke));
    }
    public void Pet(double amount)
    {
        petT += amount;
        if (petT > 160) { petT = 0; happy = 1; Puff(2); if (Say == null && Rng.NextDouble() < 0.4) Speak(Pick(Kind.Pet)); if (State == S.Walk) Go(S.Idle, 3); }
    }
    public void Feed()
    {
        if (!Grounded()) { Speak(Kind.Land); FlyTo(X, Desk.Work.Bottom, IntPtr.Zero); return; }
        Go(S.Eat, 2.6); Hunger = 0; Speak(Pick(Kind.Feed));
    }
    public void BreatheFire() { if (State != S.Drag && State != S.Fall) Go(S.Fire, 2.0); }
    public void Nap() { if (Grounded()) Go(S.Sleep, 60); else FlyTo(X, Desk.Work.Bottom, IntPtr.Zero); }
    public void FlyAround() { PickFlight(); }

    public bool Grounded() { return State != S.Fly && State != S.Fall && State != S.Drag && State != S.Follow; }
    string Pick(params string[] a) { return a[Rng.Next(a.Length)]; }

    void Puff(int n)   // smoke from the nostrils: as close to affection as he gets
    {
        for (int i = 0; i < n; i++)
            bits.Add(new Bit { X = Face * (Kind.Mouth.X + 3), Y = Kind.Mouth.Y - 10 + lie * 36, VX = Face * Rand(12, 40), VY = Rand(-26, -8), Life = Rand(0.8, 1.4), Size = Rand(4, 7), Type = 1 });
    }

    void FlyTo(double x, double y, IntPtr id)
    {
        tx = x; ty = y; tSurface = id; surface = IntPtr.Zero;
        VY = Math.Min(VY, -170); Go(S.Fly, 14);
    }

    void PickFlight()
    {
        List<Perch> ok = new List<Perch>();
        List<Perch> all = Desk.Windows();
        foreach (Perch p in all)
        {
            if (p.R.Top < Desk.Work.Top + 165 * Size || p.R.Width < 200) continue;
            if (p.R.Top > Desk.Work.Bottom - 60) continue;
            ok.Add(p);
        }
        if (ok.Count > 0 && Rng.NextDouble() < 0.7)
        {
            Perch p = ok[Rng.Next(ok.Count)];
            double a = Math.Max(p.R.Left + 45, Desk.Work.Left + 70), b = Math.Min(p.R.Right - 45, Desk.Work.Right - 70);
            if (b > a)
            {
                double x = Rand(a, b);
                if (Desk.Visible(p.Id, x) != null) { FlyTo(x, p.R.Top, p.Id); return; }
            }
        }
        FlyTo(Rand(Desk.Work.Left + 80, Desk.Work.Right - 80), Desk.Work.Bottom, IntPtr.Zero);
    }

    void Decide()
    {
        bool late = Desk.Hour >= 23 || Desk.Hour < 5;
        if (FollowMouse) { surface = IntPtr.Zero; VY = -120; Go(S.Follow, 1e9); return; }
        Dragon near = Crowding(); if (near != null && Rng.NextDouble() < 0.8) { MakeRoom(near); return; }
        if (Desk.UserIdleSeconds > 240) { Go(S.Sleep, 40); return; }
        double r = Rng.NextDouble();
        if (late && r < 0.45) { Go(S.Sleep, Rand(25, 60)); return; }
        if (Kind.Clingy && Rng.NextDouble() < 0.25 && Visit()) return;
        int what = 0; while (what < 5 && r >= Kind.Days[what]) r -= Kind.Days[what++];
        if (what == 0) { Face = Rng.Next(2) == 0 ? -1 : 1; Go(S.Walk, Rand(2, 6)); }
        else if (what == 1) Go(S.Idle, Rand(2, 5));
        else if (what == 2) Go(S.Loaf, Rand(6, 14));
        else if (what == 3) PickFlight();
        else if (what == 4) BreatheFire();
        else Go(S.Sleep, Rand(15, 35));
    }

    void Chatter(double dt)
    {
        chatT -= dt;
        if (chatT > 0 || State == S.Sleep || State == S.Drag) return;
        chatT = Rand(50, 120) * Math.Max(1, Others.Count);
        bool late = Desk.Hour >= 23 || Desk.Hour < 5;
        if (late) Speak(Pick(Kind.Late));
        else if (Hunger > 0.75) Speak(Pick(Kind.Hungry));
        else SayCheeky();
    }
    int lastLine = -1;
    public void SayCheeky()
    {
        int k; do k = Rng.Next(Kind.Cheeky.Length); while (k == lastLine);
        lastLine = k; Speak(Kind.Cheeky[k]);
    }

    // ----- one frame -----

    public void Step(double dt)
    {
        t += dt; stateT += dt;
        Rect wk = Desk.Work;
        Hunger = Math.Min(1, Hunger + dt / 3600);
        if (sayT > 0) { sayAge += dt; sayT -= dt; if (sayT <= 0) Say = null; }
        petT = Math.Max(0, petT - 25 * dt);
        happy = Math.Max(0, happy - dt / 2);
        Chatter(dt);

        Point c = Desk.Cursor;
        double lx = c.X - (X + Face * Kind.Mouth.X * 0.7 * Size), ly = c.Y - (Y + (Kind.Mouth.Y - 14) * Size), ll = Math.Sqrt(lx * lx + ly * ly) + 60;
        lookX = Ease(lookX, lx / ll, 8, dt); lookY = Ease(lookY, ly / ll, 8, dt);

        // stay on the window we are sitting on
        if (surface != IntPtr.Zero && Grounded())
        {
            checkT -= dt;
            if (checkT <= 0)
            {
                checkT = 0.06;
                Perch p = Desk.Visible(surface, X);
                if (p == null || p.R.Top < wk.Top + 60)
                {
                    surface = IntPtr.Zero; VX = 0; VY = 0; Speak(Pick(Kind.Moved)); Go(S.Fall, 9);
                }
                else
                {
                    X += p.R.Left - surfaceLeft; surfaceLeft = p.R.Left; Y = p.R.Top;
                    X = Clamp(X, p.R.Left + 20, p.R.Right - 20);
                }
            }
        }
        else if (Grounded()) Y = wk.Bottom;

        switch (State)
        {
            case S.Walk: StepWalk(dt); break;
            case S.Fly: StepFly(dt); break;
            case S.Follow: StepFollow(dt); break;
            case S.Fall: StepFall(dt); break;
            case S.Fire:
                if (!Upright) { stateT = 0; break; }
                if (stateT > 0.58 && stateT < 1.6) Flames(dt);
                if (stateT > stateLen) { if (!Kind.Flames) Speak(Pick(Kind.Smoke)); Go(S.Idle, 2); }
                break;
            case S.Eat:
                if (!Upright) { stateT = 0; break; }
                spawnT -= dt;
                if (spawnT < 0) { spawnT = 0.12; bits.Add(new Bit { X = Face * (Kind.Eat.X - 3), Y = Kind.Eat.Y - 4, VX = Rand(-30, 30), VY = Rand(-40, 0), Life = 0.6, Size = 2, Type = 4 }); }
                if (stateT > stateLen) { happy = 1; Puff(3); Go(S.Idle, 3); }
                break;
            case S.Sleep:
                spawnT -= dt;
                if (spawnT < 0) { spawnT = 1.5; bits.Add(new Bit { X = Face * (Kind.Nap.X + 2), Y = Kind.Nap.Y - 47, VX = Face * 9, VY = -20, Life = 2.8, Size = 11, Type = 3 }); }
                if (stateT > stateLen) Decide();
                break;
            case S.Drag: break;
            default:
                if (stateT > stateLen || FollowMouse) Decide();
                break;
        }
        if (State != S.Drag) X = Clamp(X, wk.Left + 40, wk.Right - 40);

        // ease the body toward the pose this state wants
        bool air = State == S.Fly || State == S.Follow || State == S.Fall || State == S.Drag;
        bool rest = State == S.Sleep || State == S.Loaf;
        double hurry = air ? 4 : 1;
        if (State != S.Sleep) doze = Toward(doze, 0, dt * hurry / 0.8); else if (lie == 1) doze = Toward(doze, 1, dt / 1.3);
        if (rest) { if (spread == 0 && Math.Abs(turn) == 1) lie = Toward(lie, 1, dt / 0.9); } else if (doze == 0) lie = Toward(lie, 0, dt * hurry / 0.8);
        if (State == S.Drag) { lie = doze = 0; spread = 0.5; }
        else if (air) { if (lie == 0) { if (spread == 0) flap = 0; spread = Toward(spread, 1, dt / 0.28); } }
        else spread = Toward(spread, 0, dt / 0.4);
        // turning is a real turn: he swings round through facing you, and waits until he is up or fully airborne
        if (lie == 0 && (spread == 0 || spread > 0.6)) turn = Toward(turn, Face, dt * (air ? 3.4 : 2.3));
        nuzzle = Toward(nuzzle, State == S.Idle && happy > 0.15 ? 1 : 0, dt / 0.35);
        squash = Ease(squash, 0, 7, dt);
        if (spread == 1) flap += dt * (State == S.Fall ? 1.7 : VY < -30 ? 1.45 : 1.05);
        pitch = Ease(pitch, State == S.Fly || State == S.Follow ? Clamp(VY / 16, -12, 13) : 0, 6, dt);
        Choose(dt);

        for (int i = bits.Count - 1; i >= 0; i--)
        {
            Bit b = bits[i];
            b.Age += dt; b.X += b.VX * dt; b.Y += b.VY * dt;
            if (b.Type == 4) b.VY += 260 * dt;
            if (b.Age > b.Life)
            {
                bits.RemoveAt(i);
                if (b.Type == 0 && Rng.NextDouble() < 0.25)
                    bits.Add(new Bit { X = b.X, Y = b.Y, VX = b.VX * 0.1, VY = -22, Life = 0.7, Size = 6, Type = 1 });
            }
        }
    }

    void Flames(double dt)
    {
        spawnT -= dt;
        while (spawnT < 0)
        {
            spawnT += Kind.Flames ? 0.008 : 0.05;
            if (!Kind.Flames) { bits.Add(new Bit { X = Face * (Kind.Fire.X - 2), Y = Kind.Fire.Y - 14 + Rand(-3, 3), VX = Face * Rand(50, 110), VY = Rand(-30, 20), Life = Rand(0.6, 1.1), Size = Rand(6, 10), Type = 1 }); continue; }
            bits.Add(new Bit { X = Face * (Kind.Fire.X - 2), Y = Kind.Fire.Y - 16 + Rand(-3, 3), VX = Face * Rand(140, 215), VY = Rand(20, 75), Life = Rand(0.3, 0.52), Size = Rand(6, 11), Type = 0 });
        }
    }

    void StepWalk(double dt)
    {
        double left = Desk.Work.Left + 60, right = Desk.Work.Right - 60;
        if (surface != IntPtr.Zero)
        {
            Perch p = Desk.Visible(surface, X);
            if (p != null) { left = Math.Max(left, p.R.Left + 40); right = Math.Min(right, p.R.Right - 40); }
        }
        if (!Upright) { stateT = 0; return; }     // get up and turn round first
        X += Face * 47 * Size * Kind.Pace * dt; walk += dt * 0.95 * Kind.Pace;
        if (X < left) { X = Math.Max(X, left - 1); Face = 1; }
        else if (X > right) { X = Math.Min(X, right + 1); Face = -1; }
        if (stateT > stateLen) Decide();
    }

    void Steer(double gx, double gy, double max, double dt)
    {
        double dx = gx - X, dy = gy - Y, d = Math.Sqrt(dx * dx + dy * dy) + 0.001;
        double sp = Math.Min(max, d * 2.6 + 30);
        VX = Ease(VX, dx / d * sp, 3.5, dt); VY = Ease(VY, dy / d * sp, 3.5, dt);
        X += VX * dt; Y += VY * dt;
        if (Math.Abs(dx) > 25) Face = dx > 0 ? 1 : -1;
    }

    void StepFly(double dt)
    {
        if (tSurface != IntPtr.Zero)
        {
            Perch p = Desk.Visible(tSurface, tx);
            if (p == null || tx < p.R.Left + 20 || tx > p.R.Right - 20) { PickFlight(); return; }
            ty = p.R.Top;
        }
        else ty = Desk.Work.Bottom;
        // come in from above so it lands instead of rising through the edge
        double off = Math.Abs(tx - X);
        Steer(tx, ty - Math.Min(110, off * 0.6), 290, dt);
        if (off < 14 && Math.Abs(ty - Y) < 9) { X = tx; Land(tSurface, ty); return; }
        if (stateT > stateLen) Go(S.Fall, 9);
    }

    void StepFollow(double dt)
    {
        if (!FollowMouse) { Go(S.Fall, 9); return; }
        Point c = Desk.Cursor;
        double side = X < c.X ? -1 : 1;
        double gx = Clamp(c.X + side * 170 * Size, Desk.Work.Left + 60, Desk.Work.Right - 60);
        double gy = Clamp(c.Y + 110 * Size + Math.Sin(t * 2.4) * 8, Desk.Work.Top + 185 * Size, Desk.Work.Bottom);
        Steer(gx, gy, 420, dt);
        Y = Math.Min(Y, Desk.Work.Bottom);
        if (Math.Abs(c.X - X) > 20) Face = c.X > X ? 1 : -1;
    }

    void StepFall(double dt)
    {
        double old = Y;
        VY += 950 * dt;
        if (stateT > 0.35 && VY > 240) VY = Ease(VY, 240, 9, dt);   // wings catch the air
        VX *= Math.Exp(-0.9 * dt);
        X += VX * dt; Y += VY * dt;
        if (Math.Abs(VX) > 40) Face = VX > 0 ? 1 : -1;
        if (X < Desk.Work.Left + 41 || X > Desk.Work.Right - 41) VX = -VX * 0.6;
        if (VY <= 0) return;
        if (Y >= Desk.Work.Bottom) { Land(IntPtr.Zero, Desk.Work.Bottom); return; }
        foreach (Perch p in Desk.Windows())
        {
            if (p.R.Top < Desk.Work.Top + 100 || X < p.R.Left + 20 || X > p.R.Right - 20) continue;
            if (old <= p.R.Top && Y >= p.R.Top && Desk.Visible(p.Id, X) != null) { Land(p.Id, p.R.Top); return; }
        }
    }

    void Land(IntPtr id, double y)
    {
        surface = id; Y = y; squash = Clamp(VY / 260, 0.4, 1); VX = VY = 0; checkT = 0;
        if (id != IntPtr.Zero) foreach (Perch p in Desk.Windows()) if (p.Id == id) surfaceLeft = p.R.Left;
        Go(S.Idle, Rand(1, 3));
    }

    // ---------- Drawing: plays the pictures rendered from the 3D model (dragon_model.py) ----------

    static Color C(uint v) { return Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v); }
    static readonly Dictionary<Color, Brush> brushes = new Dictionary<Color, Brush>();
    static Brush B(Color c)
    {
        Brush got; if (brushes.TryGetValue(c, out got)) return got;
        SolidColorBrush b = new SolidColorBrush(c); b.Freeze(); brushes[c] = b; return b;
    }
    static Brush B(byte a, Color c) { return B(Color.FromArgb(a, c.R, c.G, c.B)); }
    static Brush Soft(Color a, Color b)
    {
        RadialGradientBrush g = new RadialGradientBrush(); g.GradientStops.Add(new GradientStop(a, 0)); g.GradientStops.Add(new GradientStop(b, 0.45));
        g.GradientStops.Add(new GradientStop(Color.FromArgb(0, b.R, b.G, b.B), 1)); g.Freeze(); return g;
    }
    static readonly Brush Shade = Soft(Color.FromArgb(120, 0, 0, 0), Color.FromArgb(70, 0, 0, 0));
    static readonly Brush[] Flame = {
        Soft(Color.FromArgb(255, 255, 255, 225), Color.FromArgb(235, 255, 214, 90)), Soft(Color.FromArgb(245, 255, 226, 120), Color.FromArgb(215, 255, 150, 30)),
        Soft(Color.FromArgb(225, 255, 160, 50), Color.FromArgb(170, 235, 80, 20)), Soft(Color.FromArgb(170, 220, 80, 25), Color.FromArgb(95, 120, 40, 25)) };
    static readonly Brush Smoke = Soft(Color.FromArgb(95, 120, 120, 128), Color.FromArgb(60, 110, 110, 118));

    string clip = "look", oldClip; int frame, oldFrame; double fade = 1; bool flip, oldFlip;
    int lookI = 1, lookP = 1; double lookHold;

    static int Idx(double k, int n) { return (int)Math.Round(Clamp(k, 0, 1) * (n - 1)); }

    void Choose(double dt)
    {
        string c; int f; bool m = turn < 0;
        bool turning = Math.Abs(turn) < 0.999;
        double way = (1 - Math.Abs(turn));                // 0 side on, 1 facing you
        if (State == S.Drag) { c = "drag"; f = (int)(t * 11) % 8; }
        else if (turning && spread > 0.6) { c = "flyturn"; f = Idx(way, 7); }
        else if (turning && lie < 0.01) { c = "turn"; f = Idx(way, 9); }
        else if (spread >= 0.999) { c = "fly"; f = (int)(flap * 14) % 14; }
        else if (spread > 0.001) { c = "open"; f = Idx(spread, 7); }
        else if (doze > 0.001) { c = "sleep"; f = Idx(doze, 9); }
        else if (lie > 0.001) { c = "lie"; f = Idx(lie, 8); }
        else if (State == S.Fire)
        {
            c = "fire"; double s = stateT;
            f = s < 0.45 ? (int)(s / 0.45 * 5) : s < 0.6 ? 5 + (int)((s - 0.45) / 0.15 * 4) : s < 1.6 ? 8 : (int)Math.Max(0, 8 - (s - 1.6) / 0.4 * 9);
            f = Math.Min(8, f);
        }
        else if (State == S.Eat) { c = "eat"; f = (int)(t * 13) % 6; }
        else if (State == S.Walk) { c = "walk"; f = (int)(walk * 16) % 16; }
        else if (nuzzle > 0.01) { c = "pet"; f = Idx(nuzzle, 5); }
        else
        {
            // his head follows the cursor, all the way round to look at you over his shoulder
            bool care = Math.Sin(t * 0.45) > -0.45 && Desk.UserIdleSeconds < 30;
            double want = care ? 1 + (1 - Clamp(lookX * Face * 1.15, -1, 1)) / 2 * 9 : 1;
            int wp = care ? (lookY < -0.35 ? 0 : lookY > 0.3 ? 2 : 1) : 1;
            lookHold -= dt;
            if (lookHold <= 0 && (Math.Abs(want - lookI) > 0.7 || wp != lookP))
            {
                if (Math.Abs(want - lookI) > 0.7) lookI += want > lookI ? 1 : -1;
                lookP += Math.Sign(wp - lookP); lookHold = 0.075;
            }
            c = "look"; f = lookP * 11 + lookI;
        }
        if (c != "look") { lookI = 1; lookP = 1; }
        if (c != clip || f != frame || m != flip)
        {
            bool cut = c != clip || c == "look";          // blend between moves; play frames inside a move as they are
            if (cut) { oldClip = clip; oldFrame = frame; oldFlip = flip; fade = 0; } else if (fade >= 1) oldClip = null;
            clip = c; frame = f; flip = m;
        }
        fade = Math.Min(1, fade + dt / 0.13);
    }

    void Picture(DrawingContext dc, string c, int f, bool m)
    {
        Frames.One p = frames.Get(c, f); if (p == null) return;
        if (m) dc.PushTransform(new ScaleTransform(-1, 1));
        dc.DrawImage(p.Image, new Rect(p.Box.X - FootX, p.Box.Y - FootY, p.Box.Width, p.Box.Height));
        if (m) dc.Pop();
    }

    public void Draw(DrawingContext dc)
    {
        // the origin is the ground between his feet
        double low = Clamp(1 - spread * 1.5, 0, 1);
        if (low > 0 && State != S.Drag)
        {
            dc.PushOpacity(low); double w = 150 - 75 * (1 - Math.Abs(turn));
            dc.DrawEllipse(Shade, null, new Point(0, -3), w, 13); dc.Pop();
        }
        double breathe = 1 + low * 0.006 * Math.Sin(t * (State == S.Sleep ? 1.5 : 2.2)) - squash * 0.05;
        dc.PushTransform(new ScaleTransform(1 + squash * 0.02, breathe));
        dc.PushTransform(new RotateTransform(pitch * (turn < 0 ? -1 : 1), 0, -70));
        if (oldClip != null && fade < 1)
        {
            // the new picture comes in fully before the old one leaves, so he never goes see-through
            dc.PushOpacity(fade < 0.5 ? 1 : 2 - 2 * fade); Picture(dc, oldClip, oldFrame, oldFlip); dc.Pop();
            dc.PushOpacity(Math.Min(1, fade * 2)); Picture(dc, clip, frame, flip); dc.Pop();
        }
        else Picture(dc, clip, frame, flip);
        dc.Pop(); dc.Pop();

        if (State == S.Eat && stateT < 2.2)
        {
            double k = 1 - stateT / 2.6; Pen ink = new Pen(B(C(0x2A0E08)), 1);
            dc.PushTransform(new TranslateTransform(Face * (Kind.Eat.X - 3), Kind.Eat.Y - 8)); dc.PushTransform(new RotateTransform(Face * -20));
            dc.DrawRoundedRectangle(B(C(0xE9DFC8)), ink, new Rect(Face > 0 ? 6 : -28, -2.5, 22, 5), 2.5, 2.5);
            dc.DrawEllipse(Soft(C(0xC2664A), C(0x7E2F1E)), null, new Point(0, 0), 16 * k + 5, 13 * k + 4); dc.DrawEllipse(B(C(0x8E3A26)), ink, new Point(0, 0), 10 * k + 2, 8 * k + 2);
            dc.Pop(); dc.Pop();
        }
        DrawBits(dc);
        if (Say != null) DrawBubble(dc);
    }

    void DrawBits(DrawingContext dc)
    {
        foreach (Bit b in bits)
        {
            double k = b.Age / b.Life; byte a = (byte)(255 * Clamp((1 - k) * 1.6, 0, 1));
            if (b.Type == 0) { double r = b.Size * (0.8 + k * 2.4); dc.DrawEllipse(Flame[k < 0.22 ? 0 : k < 0.45 ? 1 : k < 0.72 ? 2 : 3], null, new Point(b.X, b.Y), r, r * 0.85); }
            else if (b.Type == 1) { double r = b.Size * (1.4 + k * 2); dc.PushOpacity(1 - k); dc.DrawEllipse(Smoke, null, new Point(b.X, b.Y), r, r); dc.Pop(); }
            else if (b.Type == 3)
            {
                Geometry g = Text("z", b.Size * (0.8 + k) * Math.Max(1, 0.7 / Size), C(0xF3E7C4)).BuildGeometry(new Point(b.X, b.Y));
                dc.DrawGeometry(null, new Pen(B((byte)(a * 0.7), C(0x101218)), 3), g); dc.DrawGeometry(B(a, C(0xF3E7C4)), null, g);
            }
            else dc.DrawEllipse(B(a, C(0x8E3A26)), null, new Point(b.X, b.Y), b.Size, b.Size);
        }
    }

    static FormattedText Text(string s, double size, Color c)
    {
#pragma warning disable 618
        FormattedText f = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Georgia"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), size, B(c));
#pragma warning restore 618
        f.MaxTextWidth = 270; f.TextAlignment = TextAlignment.Left; return f;
    }

    // They speak into your mind, so their words drift in dark smoke instead of sitting in a box.
    Brush ink; FormattedText words; string wordsFor;
    void DrawBubble(DrawingContext dc)
    {
        if (words == null || wordsFor != Say)
        {
            words = Text(Say, 18, Kind.Words); words.SetFontStyle(FontStyles.Italic); wordsFor = Say;
            double tall = words.Height, wide = 270;                         // narrow it until the lines are about even
            while (tall > 30 && wide > 120) { words.MaxTextWidth = wide - 10; if (words.Height > tall + 1) break; wide -= 10; }
            words.MaxTextWidth = wide;
        }
        FormattedText f = words;
        Color q0 = Kind.Ink; if (ink == null) ink = Soft(Color.FromArgb(120, q0.R, q0.G, q0.B), Color.FromArgb(62, q0.R, q0.G, q0.B));
        double u = Math.Max(1, 0.8 / Size), side = FeetX / Size / u, roof = FeetY / Size / u;      // words stay readable on small dragons
        double w = f.Width + 34, h = f.Height + 18, cx = Face * Kind.Mouth.X * 0.69 * Math.Abs(turn) / u, bottom = (Kind.Top + lie * 38 + doze * 72 - spread * 20) / u;
        double top = Math.Max(bottom - h, -roof + 12), left = Clamp(cx - w / 2, -side + 14, side - w - 14);
        dc.PushTransform(new ScaleTransform(u, u)); dc.PushOpacity(Clamp(Math.Min(sayAge / 0.3, sayT / 0.45), 0, 1));
        for (int i = 0; i < 9; i++)                                        // a thin wisp rising from his head to the words
        {
            double k = (i + 0.5) / 9, r = 5 + k * 9;
            dc.DrawEllipse(ink, null, new Point(cx + Face * (24 - 20 * k) + Math.Sin(t * 1.2 + k * 5) * 4 * (1 - k), top + h + 32 - 34 * k), r * 1.3, r);
        }
        int n = Math.Max(5, (int)(w / 34));                                // slow billows, big and faint
        for (int i = 0; i < n * 2; i++)
        {
            double x = (i % n + 0.5) / n * w, y = i < n ? 3 : h - 3;
            dc.DrawEllipse(ink, null, new Point(left + x + Math.Sin(t * 0.6 + i * 1.9) * 7, top + y + Math.Sin(t * 0.8 + i * 2.7) * 3), 36, 19 + 4 * Math.Sin(i * 2.4 + t * 0.5));
        }
        for (int i = 0; i < 12; i++)                                       // the dark behind the words, feathered at the edge
        {
            double o = 13 - i * 1.7, q = Math.Min(24, h / 2 + o);
            dc.DrawRoundedRectangle(B(40, Kind.Ink), null, new Rect(left - o, top - o, w + 2 * o, h + 2 * o), q, q);
        }
        dc.DrawText(f, new Point(left + 17, top + 9));
        dc.Pop(); dc.Pop();
    }
}

// The rendered pictures, stored inside the program and unpacked at screen size the first time each is needed.
public class Frames
{
    public class One { public BitmapSource Image; public Rect Box; }
    class Raw { public byte[] Png; public double X, Y, W, H; }
    const double PxPerUnit = 1.25;    // pictures are packed at 600x500 for a 480x400 canvas
    readonly Dictionary<string, Raw> raw; readonly Dictionary<string, One> ready = new Dictionary<string, One>();
    double scale = 1; public static int Missing;
    static readonly Dictionary<string, Frames> sets = new Dictionary<string, Frames>();
    public static Frames Of(string id) { Frames f; if (!sets.TryGetValue(id, out f)) sets[id] = f = new Frames(id); return f; }
    Frames(string id) { raw = Read(id); }
    public void SetScale(double s) { if (Math.Abs(s - scale) > 0.001) { scale = s; ready.Clear(); } }
    static Dictionary<string, Raw> Read(string id)
    {
        Dictionary<string, Raw> d = new Dictionary<string, Raw>();
        using (BinaryReader r = new BinaryReader(typeof(Frames).Assembly.GetManifestResourceStream(id + ".bin")))
        {
            int n = r.ReadInt32();
            for (int i = 0; i < n; i++)
            {
                string name = r.ReadString(); Raw q = new Raw { X = r.ReadInt32(), Y = r.ReadInt32(), W = r.ReadInt32(), H = r.ReadInt32() }; q.Png = r.ReadBytes(r.ReadInt32()); d[name] = q;
            }
        }
        return d;
    }
    public int Count { get { return raw.Count; } }
    public One Get(string clip, int i)
    {
        string k = clip + "_" + i.ToString("00"); One o; if (ready.TryGetValue(k, out o)) return o;
        Raw q; if (!raw.TryGetValue(k, out q)) { Missing++; return null; }
        BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = new MemoryStream(q.Png);
        int w = (int)Math.Round(q.W / PxPerUnit * scale); if (w < q.W) b.DecodePixelWidth = Math.Max(1, w);
        b.EndInit(); b.Freeze();
        o = new One { Image = b, Box = new Rect(q.X / PxPerUnit, q.Y / PxPerUnit, q.W / PxPerUnit, q.H / PxPerUnit) }; ready[k] = o; return o;
    }
}

// ---------- Real Windows desktop ----------

static class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct LASTINPUT { public uint Size, Time; }
    public delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUT l);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int s);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int r, int s);

    public static string Class(IntPtr h) { StringBuilder s = new StringBuilder(128); GetClassName(h, s, 128); return s.ToString(); }
}

class RealDesk : Desk
{
    public double Scale = 1;
    List<Perch> cache = new List<Perch>(); int stamp = -1000;
    public override Rect Work { get { return SystemParameters.WorkArea; } }
    public override Point Cursor { get { Native.POINT p; Native.GetCursorPos(out p); return new Point(p.X / Scale, p.Y / Scale); } }
    public override int Hour { get { return DateTime.Now.Hour; } }
    public override double UserIdleSeconds
    {
        get
        {
            Native.LASTINPUT l = new Native.LASTINPUT(); l.Size = 8; Native.GetLastInputInfo(ref l);
            return unchecked((uint)Environment.TickCount - l.Time) / 1000.0;
        }
    }
    public override List<Perch> Windows()
    {
        if (unchecked(Environment.TickCount - stamp) < 50) return cache;
        stamp = Environment.TickCount;
        List<Perch> list = new List<Perch>();
        Native.EnumWindows(delegate(IntPtr h, IntPtr l)
        {
            if (!Native.IsWindowVisible(h) || Native.IsIconic(h)) return true;
            int cloaked; if (Native.DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return true;
            int ex = Native.GetWindowLong(h, -20);
            if ((ex & 0x20) != 0 || (ex & 0x80) != 0 || (ex & 0x08000000) != 0) return true; // click-through, tool, no-activate
            string c = Native.Class(h);
            if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd") return true;
            Native.RECT r;
            if (Native.DwmGetWindowAttribute(h, 9, out r, 16) != 0) return true;
            if (r.R - r.L < 60 || r.B - r.T < 40) return true;
            list.Add(new Perch { Id = h, R = new Rect(r.L / Scale, r.T / Scale, (r.R - r.L) / Scale, (r.B - r.T) / Scale) });
            return true;
        }, IntPtr.Zero);
        cache = list; return list;
    }
    public bool FullscreenApp()
    {
        IntPtr h = Native.GetForegroundWindow(); if (h == IntPtr.Zero) return false;
        string c = Native.Class(h); if (c == "Progman" || c == "WorkerW") return false;
        Native.RECT r; Native.GetWindowRect(h, out r);
        return r.L <= 0 && r.T <= 0 && r.R / Scale >= SystemParameters.PrimaryScreenWidth - 1 && r.B / Scale >= SystemParameters.PrimaryScreenHeight - 1
            && (Native.GetWindowLong(h, -16) & 0x00C00000) != 0x00C00000; // has no title bar
    }
}

class Sprite : FrameworkElement
{
    public Dragon D;
    protected override void OnRender(DrawingContext dc)
    {
        dc.PushTransform(new TranslateTransform(D.FeetX, D.FeetY)); dc.PushTransform(new ScaleTransform(D.Size, D.Size)); D.Draw(dc); dc.Pop(); dc.Pop();
    }
}

class PetWindow : Window
{
    public readonly Dragon D; public IntPtr Handle; public double Waited;
    readonly Dragon d; readonly RealDesk desk; readonly Flight flight; readonly Sprite sprite;
    bool down, dragging; Point grab, lastMouse, vel; DateTime lastMove;

    public PetWindow(Flight f, Dragon dragon)
    {
        flight = f; desk = f.Desk; D = d = dragon;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true;
        ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize; Title = "Desktop Dragon " + d.Kind.Name;
        WindowStartupLocation = WindowStartupLocation.Manual; Left = -2000; Top = 0;
        sprite = new Sprite { D = d }; Content = sprite; Resize();
        SourceInitialized += delegate
        {
            Handle = new WindowInteropHelper(this).Handle;
            desk.Scale = PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11; Frames.Of(d.Kind.Id).SetScale(d.Size * desk.Scale);
            Native.SetWindowLong(Handle, -20, Native.GetWindowLong(Handle, -20) | 0x80 | 0x08000000);
            HwndSource.FromHwnd(Handle).CompositionTarget.RenderMode = RenderMode.SoftwareOnly;
        };
        MouseLeftButtonDown += OnDown; MouseMove += OnMove; MouseLeftButtonUp += OnUp; MouseRightButtonUp += delegate { Menu(); };
        LostMouseCapture += delegate { if (dragging) d.Release(0, 0); down = dragging = false; };
    }

    void Resize() { Width = d.ViewW; Height = d.ViewH; Frames.Of(d.Kind.Id).SetScale(d.Size * desk.Scale); }
    public void Hide(bool h) { sprite.Visibility = h ? Visibility.Hidden : Visibility.Visible; }
    public int Pause { get { return d.Resting ? 100 : d.Calm ? 55 : 30; } }

    // above: the window just over this one, or -1 for the top of the screen
    public void Advance(double dt, IntPtr above, bool keepOrder)
    {
        d.Step(dt); double s = desk.Scale;
        Native.SetWindowPos(Handle, above, (int)Math.Round((d.X - d.FeetX) * s), (int)Math.Round((d.Y - d.FeetY) * s), 0, 0, (uint)(0x0001 | 0x0010 | 0x0200 | (keepOrder ? 0x0004 : 0)));
        sprite.InvalidateVisual();
    }

    void OnDown(object o, MouseButtonEventArgs e)
    {
        Point c = desk.Cursor; down = true; dragging = false; grab = new Point(c.X - d.X, c.Y - d.Y); lastMouse = c; vel = new Point(); lastMove = DateTime.UtcNow;
        CaptureMouse();
    }
    void OnMove(object o, MouseEventArgs e)
    {
        Point c = desk.Cursor; double dx = c.X - lastMouse.X, dy = c.Y - lastMouse.Y, dist = Math.Sqrt(dx * dx + dy * dy);
        if (!down) { if (dist < 60) d.Pet(dist); lastMouse = c; return; }
        if (!dragging) { if (dist < 5) return; dragging = true; d.Grab(); }
        double dt = Math.Max(0.004, (DateTime.UtcNow - lastMove).TotalSeconds); lastMove = DateTime.UtcNow;
        vel = new Point(vel.X * 0.6 + dx / dt * 0.4, vel.Y * 0.6 + dy / dt * 0.4);
        lastMouse = c; d.DragTo(c.X - grab.X, c.Y - grab.Y);
    }
    void OnUp(object o, MouseButtonEventArgs e)
    {
        if (!down) return;
        bool was = dragging; down = dragging = false; ReleaseMouseCapture();
        if (!was) { d.Poke(); return; }
        bool still = (DateTime.UtcNow - lastMove).TotalSeconds > 0.12;
        d.Release(still ? 0 : vel.X, still ? 0 : vel.Y);
    }

    MenuItem Item(string text, Action a) { MenuItem m = new MenuItem { Header = text }; m.Click += delegate { a(); }; return m; }
    void Menu()
    {
        ContextMenu m = new ContextMenu();
        m.Items.Add(new MenuItem { Header = d.Name + (d.Hunger > 0.75 ? " is hungry" : d.Hunger > 0.4 ? " could eat" : d.Kind.Mood), IsEnabled = false });
        m.Items.Add(new Separator());
        m.Items.Add(Item("Feed " + d.Kind.Him, d.Feed)); m.Items.Add(Item("Breathe fire", d.BreatheFire)); m.Items.Add(Item("Say something", d.SayCheeky));
        m.Items.Add(Item("Fly somewhere", d.FlyAround)); m.Items.Add(Item("Take a nap", d.Nap));
        MenuItem f = Item("Follow my mouse", delegate { d.FollowMouse = !d.FollowMouse; }); f.IsChecked = d.FollowMouse; m.Items.Add(f);
        m.Items.Add(new Separator());
        MenuItem size = new MenuItem { Header = "Size" };
        string[] names = { "Smaller", "Normal", "Bigger" }; double[] vals = { d.Kind.Size * 0.75, d.Kind.Size, d.Kind.Size * 1.5 };
        for (int i = 0; i < 3; i++) { double v = vals[i]; MenuItem c = Item(names[i], delegate { d.Size = v; Resize(); flight.Save(); }); c.IsChecked = Math.Abs(d.Size - v) < 0.01; size.Items.Add(c); }
        m.Items.Add(size);
        m.Items.Add(Item("Rename...", Rename));
        m.Items.Add(new Separator());
        MenuItem who = new MenuItem { Header = "Who is here" };
        foreach (Kind k in Kind.All) { Kind kk = k; MenuItem c = Item(flight.NameOf(kk), delegate { flight.Toggle(kk); }); c.IsChecked = flight.IsHere(kk); c.IsEnabled = !flight.OnlyOne(kk); who.Items.Add(c); }
        m.Items.Add(who); m.Items.Add(Item("Dismiss everyone (quit)", flight.Quit));
        flight.MenuOpen = true; Native.SetForegroundWindow(Handle);    // so clicking elsewhere closes the menu
        EventHandler close = delegate { m.IsOpen = false; };
        Deactivated += close; m.Closed += delegate { Deactivated -= close; flight.MenuOpen = false; };
        m.PlacementTarget = sprite; m.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint; m.IsOpen = true;
    }

    void Rename()
    {
        Window w = new Window { Title = "Name your dragon", Width = 300, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterScreen, Topmost = true };
        TextBox box = new TextBox { Text = d.Name, MaxLength = 20, FontSize = 16, Padding = new Thickness(4) };
        Button ok = new Button { Content = "Save", IsDefault = true, Margin = new Thickness(0, 10, 0, 0), Padding = new Thickness(6) };
        ok.Click += delegate { w.DialogResult = true; };
        StackPanel p = new StackPanel { Margin = new Thickness(14) }; p.Children.Add(box); p.Children.Add(ok); w.Content = p;
        w.Loaded += delegate { box.Focus(); box.SelectAll(); };
        if (w.ShowDialog() == true && box.Text.Trim() != "") { d.Name = box.Text.Trim(); d.Speak("I am " + d.Name + "."); flight.Save(); }
    }

}

// Everyone on the desktop: one clock, one tray icon, one settings file.
class Flight
{
    public readonly RealDesk Desk = new RealDesk(); public bool MenuOpen;
    readonly List<Dragon> all = new List<Dragon>(); readonly List<PetWindow> pets = new List<PetWindow>();      // pets: bottom to top
    readonly Company company = new Company(new Random()); readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Render);
    WF.NotifyIcon tray; DateTime last = DateTime.UtcNow; double fsT; bool hidden;
    static readonly string SaveFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dragon-settings.txt");

    public Flight()
    {
        Random r = new Random(); foreach (Kind k in Kind.All) all.Add(new Dragon(Desk, new Random(r.Next()), k));
        List<string> away = Load(); if (away.Count >= all.Count) away.Clear();
        foreach (Dragon d in all) { d.Others = company.Here; if (!away.Contains(d.Kind.Id)) Add(d); }
        MakeTray(); timer.Interval = TimeSpan.FromMilliseconds(30); timer.Tick += Tick; timer.Start();
    }

    Dragon Get(Kind k) { foreach (Dragon d in all) if (d.Kind == k) return d; return null; }
    public string NameOf(Kind k) { return Get(k).Name; }
    public bool IsHere(Kind k) { return company.Here.Contains(Get(k)); }
    public bool OnlyOne(Kind k) { return company.Here.Count == 1 && IsHere(k); }
    void Add(Dragon d)
    {
        PetWindow w = new PetWindow(this, d); int i = 0; while (i < pets.Count && all.IndexOf(pets[i].D) < all.IndexOf(d)) i++;
        pets.Insert(i, w); company.Here.Add(d); w.Show(); w.Hide(hidden);
    }
    public void Toggle(Kind k)
    {
        Dragon d = Get(k);
        if (!IsHere(k)) { d.X = Desk.Work.Left + Desk.Work.Width / 2; d.Y = Desk.Work.Top - 20; d.Go(S.Fall, 9); Add(d); }
        else if (!OnlyOne(k)) { PetWindow w = pets.Find(delegate(PetWindow p) { return p.D == d; }); pets.Remove(w); company.Here.Remove(d); w.Close(); }
        Save();
    }
    public void Quit() { Save(); timer.Stop(); tray.Visible = false; tray.Dispose(); Application.Current.Shutdown(); }

    void Tick(object o, EventArgs e)
    {
        DateTime now = DateTime.UtcNow; double dt = Math.Min(0.25, (now - last).TotalSeconds); last = now;
        fsT -= dt;
        if (fsT < 0)
        {
            fsT = 1; bool fs = Desk.FullscreenApp();
            if (fs != hidden) { hidden = fs; foreach (PetWindow p in pets) p.Hide(fs); }
        }
        int pause = 250;
        if (!hidden)
        {
            company.Step(dt); IntPtr above = new IntPtr(-1);
            for (int i = pets.Count - 1; i >= 0; i--)
            {
                PetWindow p = pets[i]; p.Waited += dt;
                if (p.Waited * 1000 >= p.Pause - 8) { p.Advance(Math.Min(0.12, p.Waited), above, MenuOpen); p.Waited = 0; }
                above = p.Handle; pause = Math.Min(pause, p.Pause);
            }
        }
        timer.Interval = TimeSpan.FromMilliseconds(pause);
    }

    void MakeTray()
    {
        tray = new WF.NotifyIcon(); tray.Text = "Desktop dragons";
        Dragon face = new Dragon(new FakeDesk(), new Random(1), Kind.Tairn); Program.Pose(face, S.Idle);
        DrawingVisual v = new DrawingVisual();
        using (DrawingContext dc = v.RenderOpen()) { dc.PushTransform(new ScaleTransform(0.32, 0.32)); dc.PushTransform(new TranslateTransform(-32, 178)); face.Draw(dc); }
        RenderTargetBitmap b = new RenderTargetBitmap(32, 32, 96, 96, PixelFormats.Pbgra32); b.Render(v);
        PngBitmapEncoder enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(b));
        MemoryStream ms = new MemoryStream(); enc.Save(ms); ms.Position = 0;
        tray.Icon = System.Drawing.Icon.FromHandle(new System.Drawing.Bitmap(ms).GetHicon());
        WF.ContextMenuStrip m = new WF.ContextMenuStrip();
        m.Items.Add("Come here", null, delegate { for (int i = 0; i < company.Here.Count; i++) { Dragon d = company.Here[i]; d.Release(0, 0); d.X = Desk.Work.Left + Desk.Work.Width * (i + 1) / (company.Here.Count + 1); d.Y = Desk.Work.Top; } });
        m.Items.Add("Quit", null, delegate { Quit(); });
        tray.ContextMenuStrip = m; tray.Visible = true;
    }

    // One line per dragon: which|name|size|here. Version 1 kept two lines, his name and size.
    List<string> Load()
    {
        List<string> away = new List<string>();
        try
        {
            string[] a = File.ReadAllLines(SaveFile);
            if (a.Length == 2 && a[0].IndexOf('|') < 0) { Set(all[0], a[0], a[1]); return away; }
            foreach (string l in a)
            {
                string[] q = l.Split('|'); if (q.Length != 4) continue;
                foreach (Dragon d in all) if (d.Kind.Id == q[0]) { Set(d, q[1], q[2]); if (q[3] == "away") away.Add(q[0]); }
            }
        }
        catch (Exception) { }  // first run, or an unreadable file: keep the defaults
        return away;
    }
    static void Set(Dragon d, string name, string size)
    {
        double s; if (name.Trim() != "") d.Name = name.Trim();
        if (double.TryParse(size, NumberStyles.Float, CultureInfo.InvariantCulture, out s) && s >= d.Kind.Size * 0.5 && s <= d.Kind.Size * 2) d.Size = s;
    }
    public void Save()
    {
        List<string> a = new List<string>();
        foreach (Dragon d in all) a.Add(d.Kind.Id + "|" + d.Name.Replace('|', ' ') + "|" + d.Size.ToString(CultureInfo.InvariantCulture) + "|" + (IsHere(d.Kind) ? "here" : "away"));
        try { File.WriteAllLines(SaveFile, a.ToArray()); }
        catch (Exception) { }  // read-only folder: they just forget
    }
}

// ---------- Start, plus two checks that need no desktop ----------

class FakeDesk : Desk
{
    public List<Perch> L = new List<Perch>(); public Point Cur = new Point(700, 300); public int Hr = 14; public double Idle = 0;
    public override Rect Work { get { return new Rect(0, 0, 1536, 816); } }
    public override Point Cursor { get { return Cur; } }
    public override double UserIdleSeconds { get { return Idle; } }
    public override int Hour { get { return Hr; } }
    public override List<Perch> Windows() { return L; }
}

static class Program
{
    public static void Pose(Dragon d, S s)
    {
        d.Go(S.Idle, 99); for (int i = 0; i < 60; i++) d.Step(0.03);
        d.Say = null; d.Go(s, 99);
        int n = s == S.Fire ? 40 : s == S.Eat ? 24 : 95;
        for (int i = 0; i < n; i++) { if (s == S.Drag || s == S.Fall) d.Y = 300; d.Step(0.03); if (d.State != s) d.Go(s, 99); }
    }

    static void Sheet(string file, Kind kind)
    {
        const int N = 20; DrawingVisual v = new DrawingVisual();
        using (DrawingContext dc = v.RenderOpen())
            for (int i = 0; i < N; i++)
            {
                FakeDesk k = new FakeDesk(); Dragon d = new Dragon(k, new Random(3), kind); d.Size = 1; k.Cur = new Point(1500, 700); S[] st = { S.Idle, S.Walk, S.Loaf, S.Sleep, S.Fire, S.Eat, S.Drag, S.Fall };
                if (i < 8) { Pose(d, st[i]); if (i == 0) d.SayCheeky(); if (i == 2) d.Speak(kind.Cheeky[0]); for (int q = 0; q < 14 && d.Say != null; q++) d.Step(0.03); d.Step(0.01); }
                else if (i < 16) { Pose(d, S.Idle); d.Say = null; d.Go(S.Walk, 99); d.Face = -1; for (int q = 0; q < (i - 7) * 4; q++) d.Step(0.03); }
                else if (i == 16) { k.Cur = new Point(d.X - 600, 100); Pose(d, S.Idle); }
                else if (i == 17) { Pose(d, S.Idle); d.Pet(200); for (int q = 0; q < 16; q++) d.Step(0.03); }
                else { Pose(d, S.Idle); d.Say = null; d.FlyAround(); for (int q = 0; q < (i == 18 ? 6 : 24); q++) d.Step(0.03); }
                dc.PushTransform(new TranslateTransform(i % 4 * Dragon.W, i / 4 * Dragon.H)); dc.PushClip(new RectangleGeometry(new Rect(0, 0, Dragon.W, Dragon.H)));
                dc.DrawRectangle(new SolidColorBrush((i + i / 4) % 2 == 0 ? Color.FromRgb(225, 232, 240) : Color.FromRgb(38, 42, 52)), null, new Rect(0, 0, Dragon.W, Dragon.H));
                dc.PushTransform(new TranslateTransform(Dragon.FootX, Dragon.FootY)); d.Draw(dc); dc.Pop(); dc.Pop(); dc.Pop();
            }
        RenderTargetBitmap b = new RenderTargetBitmap((int)Dragon.W * 4, (int)Dragon.H * (N / 4), 96, 96, PixelFormats.Pbgra32); b.Render(v);
        PngBitmapEncoder e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (FileStream f = File.Create(file)) e.Save(f);
    }

    // The three side by side at their real sizes, talking.
    static void Group(string file)
    {
        const double GW = 1100, GH = 310, Z = 1.6; DrawingVisual v = new DrawingVisual(); double[] at = { 850, 250, 555 }; int[] face = { -1, 1, 1 };
        string[] say = { "Focus. Or should I get the wingleader?", "The wingleader is busy. I am not.", "Whatcha doing?" };
        using (DrawingContext dc = v.RenderOpen())
        {
            dc.PushTransform(new ScaleTransform(Z, Z)); dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(196, 208, 224), Color.FromRgb(232, 226, 220), 90), null, new Rect(0, 0, GW, GH)); dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(32, 34, 42)), null, new Rect(0, GH - 40, GW, 40));
            for (int i = 0; i < 3; i++)
            {
                FakeDesk k = new FakeDesk(); k.Cur = new Point(face[i] > 0 ? 1500 : 0, 700); Dragon d = new Dragon(k, new Random(3), Kind.All[i]); Frames.Of(d.Kind.Id).SetScale(d.Size * Z); d.Face = face[i]; Pose(d, S.Idle); d.Speak(say[i]); for (int q = 0; q < 14; q++) d.Step(0.03);
                dc.PushTransform(new TranslateTransform(at[i], GH - 40)); dc.PushTransform(new ScaleTransform(d.Size, d.Size)); d.Draw(dc); dc.Pop(); dc.Pop();
            }
            dc.Pop();
        }
        RenderTargetBitmap b = new RenderTargetBitmap((int)(GW * Z), (int)(GH * Z), 96, 96, PixelFormats.Pbgra32); b.Render(v);
        PngBitmapEncoder e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (FileStream f = File.Create(file)) e.Save(f);
    }

    // All three live through many hours with windows opening, moving and closing; fails if one ever leaves the screen or floats.
    static void Simulate(string file, int seed)
    {
        FakeDesk k = new FakeDesk(); Random r = new Random(seed); Company co = new Company(new Random(seed + 1)); int[] bad = new int[3], run = new int[3], onWindow = new int[3], close = new int[3]; string first = "";
        foreach (Kind q in Kind.All) co.Here.Add(new Dragon(k, new Random(r.Next()), q)); foreach (Dragon d in co.Here) d.Others = co.Here;
        Dictionary<string, int> seen = new Dictionary<string, int>();
        const int N = 600000;               // 5 hours at 30 ms
        for (int i = 0; i < N; i++)
        {
            if (i % 700 == 0) { if (k.L.Count > 3) k.L.RemoveAt(r.Next(k.L.Count)); k.L.Insert(0, new Perch { Id = new IntPtr(i + 1), R = new Rect(r.Next(0, 900), r.Next(0, 600), r.Next(150, 700), r.Next(100, 500)) }); }
            if (i % 50 == 0 && k.L.Count > 0) { Perch p = k.L[r.Next(k.L.Count)]; p.R = new Rect(p.R.X + r.Next(-20, 21), p.R.Y + r.Next(-10, 11), p.R.Width, p.R.Height); }
            if (i % 5000 == 0) { foreach (Dragon d in co.Here) d.FollowMouse = r.Next(8) == 0; k.Cur = new Point(r.Next(1536), r.Next(864)); k.Hr = r.Next(24); k.Idle = r.Next(4) == 0 ? 600 : 0; }
            if (i % 3000 == 1500) { Dragon d = co.Here[r.Next(3)]; int a = r.Next(5); if (a == 0) d.Feed(); else if (a == 1) d.Poke(); else if (a == 2) d.Nap(); else if (a == 3) d.Pet(500); else { d.Grab(); d.DragTo(r.Next(1536), r.Next(816)); d.Release(r.Next(-2000, 2000), r.Next(-2000, 2000)); } }
            co.Step(0.03);
            for (int j = 0; j < 3; j++)
            {
                Dragon d = co.Here[j]; d.Step(0.03);
                string key = d.Kind.Id + " " + d.State; int c; seen.TryGetValue(key, out c); seen[key] = c + 1;
                bool ok = d.X >= 0 && d.X <= 1536 && d.Y <= 830 && d.Y > -700 && !double.IsNaN(d.X + d.Y);
                if (d.Grounded())
                {
                    if (Math.Abs(d.Y - 816) > 0.5)
                    {
                        onWindow[j]++; bool on = false;
                        foreach (Perch p in k.L) if (Math.Abs(p.R.Top - d.Y) < 25 && d.X > p.R.Left - 45 && d.X < p.R.Right + 45) on = true;
                        ok = ok && on;
                    }
                    foreach (Dragon o in co.Here) if (o != d && o.Grounded() && Math.Abs(o.Y - d.Y) < 60 && Math.Abs(o.X - d.X) < 70) close[j]++;
                }
                run[j] = ok ? 0 : run[j] + 1;   // it may take a few frames to notice a window vanished
                if (run[j] > 3) { bad[j]++; if (first == "") first = i + " " + d.Kind.Id + " " + d.State + " " + d.X + "," + d.Y; }
            }
        }
        StringBuilder s = new StringBuilder("bad frames: " + (bad[0] + bad[1] + bad[2]) + " " + first + "\r\nconversations: " + co.Scenes + "\r\n");
        for (int j = 0; j < 3; j++) s.Append(co.Here[j].Kind.Id + ": pictures " + Frames.Of(co.Here[j].Kind.Id).Count + ", on windows " + (100 * onWindow[j] / N) + "%, on top of another " + (100.0 * close[j] / N).ToString("0.0", CultureInfo.InvariantCulture) + "%\r\n");
        foreach (KeyValuePair<string, int> q in seen) s.Append(q.Key + ": " + q.Value + "\r\n");
        File.WriteAllText(file, s.ToString());
    }

    [STAThread]
    static void Main(string[] a)
    {
        if (a.Length == 3 && a[0] == "--sheet") { foreach (Kind k in Kind.All) if (k.Id == a[2]) Sheet(a[1], k); File.WriteAllText(a[1] + ".txt", "missing pictures: " + Frames.Missing); return; }
        if (a.Length == 2 && a[0] == "--group") { Group(a[1]); return; }
        if (a.Length == 3 && a[0] == "--simulate") { Simulate(a[1], int.Parse(a[2])); return; }
        bool fresh;
        using (Mutex m = new Mutex(true, "DesktopDragonPet", out fresh))
        {
            if (!fresh) return;     // one flight at a time
            Application app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; new Flight(); app.Run();
        }
    }
}
