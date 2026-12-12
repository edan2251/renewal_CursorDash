using System;
using System.Numerics;

/// <summary>One captured presentation clock. No score, enemy, input or fever rule clock.</summary>
public sealed class CursorDashStartTimeline
{
    public readonly double Seconds,RetreatEnd,RebuildEnd,NexusAt,CursorAt,RingLead,BodyOvershoot,CursorAcceleration;
    public readonly double ScoreOpacityEnd;
    public double Age {get;private set;}
    public double Progress=>Clamp(Age/Seconds);
    public bool Complete=>Age>=Seconds;
    public CursorDashStartTimeline(double seconds=1.35,double retreat=.28,double rebuild=.82,double nexus=.42,double cursor=.64)
        :this(seconds,retreat,rebuild,nexus,cursor,.10,.045,.18){}
    public CursorDashStartTimeline(double seconds,double retreat,double rebuild,double nexus,double cursor,double ringLead,double overshoot,double acceleration)
        :this(seconds,retreat,rebuild,nexus,cursor,ringLead,overshoot,acceleration,.55){}
    public CursorDashStartTimeline(double seconds,double retreat,double rebuild,double nexus,double cursor,double ringLead,double overshoot,double acceleration,double scoreOpacityEnd)
    {
        Seconds=Safe(seconds,1.35,.65,3);RetreatEnd=Safe(retreat,.28,.12,.4);
        RebuildEnd=Safe(rebuild,.82,RetreatEnd+.15,.95);NexusAt=Safe(nexus,.42,.25,.65);CursorAt=Safe(cursor,.64,NexusAt+.1,.82);
        RingLead=Safe(ringLead,.10,.03,.18);BodyOvershoot=Safe(overshoot,.045,0,.08);CursorAcceleration=Safe(acceleration,.18,.08,.4);
        ScoreOpacityEnd=Safe(scoreOpacityEnd,.55,.2,1);
    }
    public void Advance(double dt){if(!double.IsNaN(dt)&&!double.IsInfinity(dt)&&dt>0)Age=Math.Min(Seconds,Age+dt);}
    public static double Clamp(double x)=>Math.Max(0,Math.Min(1,x));
    public static double Smooth(double x){x=Clamp(x);return x*x*(3-2*x);}
    private static double Safe(double x,double fallback,double lo,double hi)=>double.IsNaN(x)||double.IsInfinity(x)?fallback:Math.Max(lo,Math.Min(hi,x));
    public double Retreat=>Smooth(Progress/RetreatEnd);
    public double Rebuild=>Smooth((Progress-RetreatEnd)/(RebuildEnd-RetreatEnd));
    public double LogoAlpha=>1-Smooth(Progress/.22);
    public double LogoTravel=>Math.Pow(Clamp(Progress/.22),2);
    public double PromptAlpha=>1-Smooth(Progress/.16);
    public double BestTravel=>Smooth((Progress-.10)/.72);
    public double BestAlpha=>1-Smooth((Progress-.30)/.52);
    public double CurrentScoreAlpha=>Smooth((Progress-.50)/.36);
    public double Ring=>Smooth((Progress-NexusAt+RingLead)/RingLead);
    public double Nexus=>Body((Progress-NexusAt)/.28,BodyOvershoot);
    public static double Body(double t,double overshoot){t=Clamp(t);return t<.72?(1+overshoot)*(1-Math.Pow(1-t/.72,3)):1+overshoot*(1-Smooth((t-.72)/.28));}
    public static double Launch(double t,double acceleration=.18){t=Clamp(t);return t<acceleration?t*t/acceleration:1-(1-t)*(1-t)/(1-acceleration);}
    public double Cursor=>Launch((Progress-CursorAt)/Math.Min(.28,1-CursorAt),CursorAcceleration);
    public static double Cubic(double x){x=Clamp(x);return x<.5?4*x*x*x:1-Math.Pow(-2*x+2,3)/2;}
    public double ScoreTravel=>Cubic(Progress); // One fixed duration through gameplay handoff; no early stop/restyle gap.
    // The count speeds up into zero and lands on the handoff; an ease-out tail made the last digits crawl.
    public double ScoreCountProgress=>CountIn(Progress);
    public static double CountIn(double x){x=Clamp(x);return x*(.35+.65*x);}
    /// <summary>Standard UI glide, cubic-bezier(.4, 0, .2, 1): eases out of rest, then settles softly, no toss.</summary>
    public static double Glide(double x)
    {
        x=Clamp(x);if(x<=0||x>=1)return x;
        // Solve bezier x(t)=x, then return y(t). Newton from t=x converges in a few steps on this curve; bisection guards it.
        double lo=0,hi=1,t=x;
        for(int i=0;i<12;i++){
            double u=1-t,bx=3*u*u*t*.4+3*u*t*t*.2+t*t*t-x;
            if(Math.Abs(bx)<1e-6)break;
            if(bx>0)hi=t;else lo=t;
            double d=3*u*u*.4+6*u*t*(.2-.4)+3*t*t*(1-.2);
            t=d>1e-6?t-bx/d:(lo+hi)*.5;
            if(t<=lo||t>=hi)t=(lo+hi)*.5;
        }
        double v=1-t;return 3*v*t*t+t*t*t;
    }
    public double ScoreTintProgress=>ScoreTravel;
    public double ScoreOpacityProgress=>Smooth(Progress/ScoreOpacityEnd);
}

/// <summary>Exact integer display interpolation. Retargets a running roll without restarting its clock.</summary>
public sealed class CursorDashScoreRoll
{
    public System.Numerics.BigInteger Value {get;private set;}
    public System.Numerics.BigInteger Target {get;private set;}
    private System.Numerics.BigInteger from;private double age,seconds;
    public void Snap(System.Numerics.BigInteger value){Value=Target=from=value;age=seconds=0;}
    public bool Active=>age<seconds;
    public void Award(System.Numerics.BigInteger delta,System.Numerics.BigInteger total,double duration){if(delta<=1&&!Active)Snap(total);else Aim(total,duration);}
    public void Aim(System.Numerics.BigInteger value,double duration){if(value<=Value){Snap(value);return;}if(age>=seconds){from=Value;age=0;seconds=Math.Max(.05,Math.Min(.6,duration));}Target=value;}
    public void Advance(double delta){if(delta<=0||double.IsNaN(delta)||double.IsInfinity(delta)||age>=seconds)return;age=Math.Min(seconds,age+delta);double t=1-Math.Pow(1-age/seconds,2);var next=from+(Target-from)*(long)(t*1000000)/1000000;Value=System.Numerics.BigInteger.Max(Value,next);if(age>=seconds)Value=Target;}
}

/// <summary>Present a settled reward with the same integer roll and spring used by combat scoring.</summary>
public sealed class CursorDashResultScore
{
    private enum Phase { Idle, Hold, Roll, Land }
    private readonly CursorDashScoreRoll roll = new CursorDashScoreRoll();
    private readonly ScoreProjectionPulse pulse = new ScoreProjectionPulse();
    private Phase phase;
    private BigInteger target, gain;
    private double remaining, rollSeconds, rollSpeed, springSeconds;

    public BigInteger Value => roll.Value;
    public bool Counting => phase == Phase.Hold || phase == Phase.Roll;
    public double Scale(double strength, double cap) => pulse.Scale(strength, cap);

    public void Clear()
    {
        phase = Phase.Idle;
        pulse.Clear();
    }

    public void Begin(BigInteger previous, BigInteger final, double combatRollSeconds, double combatSpringSeconds)
    {
        Clear();
        roll.Snap(previous);
        gain = final - previous;
        if (gain <= 0) { roll.Snap(final); return; }
        target = final;
        rollSeconds = Math.Max(.05, Math.Min(.6, combatRollSeconds));
        springSeconds = Math.Max(.15, Math.Min(.65, combatSpringSeconds));
        // Give the larger result number time to be read while preserving the combat roll's easing.
        rollSpeed = rollSeconds / Math.Max(.55, Math.Min(1.05, rollSeconds * 3.5));
        remaining = .16;
        phase = Phase.Hold;
    }

    public void Advance(double delta)
    {
        if (phase == Phase.Idle || !(delta > 0) || double.IsInfinity(delta)) return;
        // A long first frame after an ad must not consume the entire visible award.
        double step = Math.Min(delta, .08);
        if (phase == Phase.Land)
        {
            pulse.Advance(step, springSeconds);
            remaining -= step;
            if (remaining <= 0) Clear();
            return;
        }
        if (phase == Phase.Hold)
        {
            remaining -= step;
            if (remaining > 0) return;
            step = -remaining;
            roll.Aim(target, rollSeconds);
            phase = Phase.Roll;
        }
        roll.Advance(step * rollSpeed);
        if (roll.Active) return;
        pulse.Award(BigInteger.One);
        remaining = springSeconds * 1.5;
        phase = Phase.Land;
    }
}

/// <summary>Fixed-duration display only. No calls into score, multiplier, rewards or persistence.</summary>
public static class CursorDashScoreCountdown
{
    public static System.Numerics.BigInteger Blend(System.Numerics.BigInteger from,System.Numerics.BigInteger to,double progress)
    {
        double p=CursorDashStartTimeline.Clamp(progress);if(p>=1)return to;
        return from+(to-from)*(long)(p*1000000)/1000000;
    }
    public static System.Numerics.BigInteger At(System.Numerics.BigInteger best,double progress)
    {
        if(best.Sign<=0)return System.Numerics.BigInteger.Zero;
        if(double.IsNaN(progress))progress=0;
        double p=CursorDashStartTimeline.Clamp(progress);if(p>=1)return System.Numerics.BigInteger.Zero;
        // A positive best reaches zero at the shared endpoint, never well before tint/pose finish.
        return best-best*(long)Math.Floor(p*1000000)/1000000;
    }
}

/// <summary>Presentation-only loss. The live target is read on every tick, never a stale completion callback.</summary>
public sealed class NexusGaugeRewind
{
    private double from,age,seconds;
    public bool Active=>age<seconds;
    public void Begin(double displayed,double duration){from=CursorDashStartTimeline.Clamp(displayed);age=0;seconds=Math.Max(.04,Math.Min(.4,duration));}
    public void Clear(){from=age=seconds=0;}
    public double Tick(double actual,double delta)
    {
        actual=CursorDashStartTimeline.Clamp(actual);if(!Active)return actual;
        if(delta>0&&!double.IsNaN(delta)&&!double.IsInfinity(delta))age=Math.Min(seconds,age+delta);
        double t=CursorDashStartTimeline.Clamp(age/seconds),remainder=1-t*t*(3-2*t);
        return actual+Math.Max(0,from-actual)*remainder;
    }
}
