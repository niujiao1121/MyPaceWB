using System;
using MyPaceWB;

class Portable
{
    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception(what);
    }

    static void Tick(CorrectionTransition state, float now, float dt, bool enabled, bool all, bool pace, bool auto)
    {
        state.Step(now,dt,enabled,all,pace,auto,.70f,0,0,-.35f);
    }

    static void CheckTransition(int fps)
    {
        float dt=1f/fps, now=0;
        var s=new CorrectionTransition();
        Tick(s,now,dt,true,false,false,true);
        Check(!s.Metering && s.Weight==0, "outside scope");
        Tick(s,now+=dt,dt,true,false,true,true);
        Check(s.Metering && s.Weight==0 && s.Exposure==0, "no EV flash before first reading");
        Check(s.Accept(s.Generation,now,.16f,.27f), "first camera readback");
        Check(s.Red==1 && s.Blue==1 && s.Exposure==0, "no mid-frame changes");
        float r,g,b;
        Meter.Gains(.16f*.7f,.27f*.7f,0,0,out r,out g,out b);
        for (int i=0; i<fps*2+16; i++) {
            float old=s.Weight;
            Tick(s,now+=dt,dt,true,false,true,true);
            Check(s.Weight>=old && s.Weight-old<=.101f, "bounded entry");
            Check(Math.Abs(s.Exposure+.35f*s.Weight)<.00001f &&
                  Math.Abs(s.Red-1-(r-1)*s.Weight)<.00001f &&
                  Math.Abs(s.Green-1-(g-1)*s.Weight)<.00001f &&
                  Math.Abs(s.Blue-1-(b-1)*s.Weight)<.00001f, "exposure and RGB share the same curve");
        }
        Check(s.Weight==1,"reached full correction");
        int oldId=s.Generation;
        Tick(s,now+=dt,dt,true,true,false,true);
        Check(s.Generation==oldId && s.Weight==1, "switch to all modes keeps grade");
        Tick(s,now+=dt,dt,true,true,true,true);
        Check(s.Generation==oldId && s.Weight==1, "changing room mode keeps grade");
        Check(s.Accept(oldId,now,.16f,.27f), "refresh estimate");
        for (int i=0; i<fps+9; i++) {
            float old=s.Weight;
            Tick(s,now+=dt,dt,false,true,true,true);
            Check(!s.Metering && s.Weight<=old && old-s.Weight<.21f, "bounded F9 fade-out");
            if(s.Weight==0) break;
        }
        Check(s.Weight==0 && s.Exposure==0 && s.Red==1 && s.Green==1 && s.Blue==1, "neutral bypass");
        Check(!s.Accept(oldId,now,-.3f,-.3f), "stale callback rejected");
        Tick(s,now+=dt,dt,true,true,true,true);
        Check(s.Measured && s.Weight>0 && s.Weight<1 && s.Blue>1, "cached re-enable");
        for(int i=0;i<90;i++) {
            float old=s.Weight;
            bool enabled=i%6<3;
            Tick(s,now+=dt,dt,enabled,true,true,true);
            Check(Math.Abs(old-s.Weight)<.21f && (enabled ? s.Weight>=old : s.Weight<=old), "rapid reversals");
        }
        for(int i=0;i<fps+16;i++) Tick(s,now+=dt,dt,true,false,false,true);
        Check(s.Weight==0 && !s.Metering && !s.Requested, "leave scope");
        Tick(s,now+=3,dt,true,false,true,true);
        Check(!s.Measured && s.Weight==0, "expired estimate");
        Tick(s,now+=1,1,true,false,true,true);
        Check(s.Weight>0 && s.Weight<.1f && s.Exposure<0, "bounded fallback after missed sample and frame stall");
        oldId=s.Generation;
        s.Reset();
        Tick(s,now+=dt,dt,true,true,false,true);
        Check(s.Weight==0 && !s.Accept(oldId,now,.1f,.1f), "new camera rejects old frames");
        s.Reset();
        Tick(s,now+=dt,dt,true,true,false,false);
        Check(!s.Metering && s.Weight>0 && s.Exposure<0, "manual and no readback");
    }

    static void Main()
    {
        var meter = new Meter();
        float r, b;
        for (int i = 0; i < 500; i++) {
            meter.Add(2, 4, 3);
            meter.Add(255, 254, 251);
            meter.Add(150, 70, 65);
        }
        Check(!meter.Estimate(out r, out b) && meter.Count == 0, "reject unsuitable pixels");
        for (int i = 0; i < 200; i++) meter.Add(200, 200, 200);
        Check(meter.Estimate(out r, out b) && r == 0 && b == 0, "neutral sample");
        meter.Clear();
        for (int i = 0; i < 200; i++) meter.Add(165, 190, 210);
        Check(meter.Estimate(out r, out b) && r > 0 && b < 0, "cool cast");
        float red, green, blue;
        Meter.Gains(r, b, 0, 0, out red, out green, out blue);
        Check(red > green && green > blue, "correction direction");
        Check(Math.Abs(.2126*red + .7152*green + .0722*blue - 1) < 1e-5, "luminance");
        var fit = GraphicsBounds.Fit(360, -350, 75, 320, 307, -310);
        Check(fit.Top <= 299 && fit.Bottom >= -302, "header and footer clearance");
        var again = GraphicsBounds.Fit(fit.Top, fit.Bottom, fit.Padding, 320, 307, -310);
        Check(fit.Top == again.Top && fit.Padding == again.Padding && fit.Bottom == again.Bottom, "no layout drift");
        Console.WriteLine("PASS metering, gains, header and footer clearance, repeat layout");
        foreach(int rate in new[]{10,24,30,60,120,144}) CheckTransition(rate);
        Console.WriteLine("PASS scope, synchronized fades, fast reversals, sample cache, fallback, camera changes at 10/24/30/60/120/144 fps");
    }
}
