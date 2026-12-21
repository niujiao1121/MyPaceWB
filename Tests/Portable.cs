using System;
using MyPaceWB;

class Portable
{
    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception(what);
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
    }
}
