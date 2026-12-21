using System;

namespace MyPaceWB
{
    // Log channel ratios allow us to blend estimates without favouring either
    // warm or cool lighting. The input is sRGB, before the game's colour grading.
    public sealed class Meter
    {
        readonly double[] red = new double[121], blue = new double[121];
        double total;
        public int Count {get; private set;}
        public void Clear()
        {
            Array.Clear(red, 0, red.Length);
            Array.Clear(blue, 0, blue.Length);
            total = 0; Count = 0;
        }
        static int Bin(double x) { return Math.Max(0, Math.Min(120, (int)Math.Round(x * 100) + 60)); }
        public void Add(byte r, byte g, byte b)
        {
            int hi = Math.Max((int)r, Math.Max((int)g, (int)b));
            int lo = Math.Min((int)r, Math.Min((int)g, (int)b));
            if (lo < 48 || hi >= 251 || hi < 98) return;
            double s = (hi - lo) / (double)hi;
            if (s > 0.36) return;
            double w = Math.Pow(lo / 220.0, 2.2) / (1 + 12 * s * s);
            red[Bin(Math.Log((r + 14.025) / (g + 14.025)))] += w;
            blue[Bin(Math.Log((b + 14.025) / (g + 14.025)))] += w;
            total += w; Count++;
        }
        double Trim(double[] hist)
        {
            double sum = 0, pos = 0;
            for (int i = 0; i < hist.Length; i++) {
                double next = pos + hist[i];
                double w = Math.Min(next, total * .8) - Math.Max(pos, total * .2);
                if (w > 0) sum += w * (i - 60);
                pos = next;
            }
            double x = sum / (60 * total);
            return -2.4 * Math.Sign(x) * Math.Max(0, Math.Abs(x) - .008);
        }
        public bool Estimate(out float r, out float b)
        {
            r = b = 0;
            if (Count < 100 || total < 27) return false;
            double x = Trim(red), y = Trim(blue);
            double scale = Math.Max(1, Math.Max(Math.Abs(x - y) / .56,
                                      Math.Max(Math.Abs(x), Math.Abs(y)) / .42));
            r = (float)(x / scale); b = (float)(y / scale);
            return true;
        }
        public static void Gains(float r, float b, float warmth, float tint,
                                 out float gr, out float gg, out float gb)
        {
            double x = Math.Exp(r + warmth * .004 + tint * .003);
            double y = Math.Exp(b - warmth * .004 + tint * .003);
            double k = 1 / (.2126 * x + .7152 + .0722 * y);
            gr = (float)(x * k); gg = (float)k; gb = (float)(y * k);
        }
    }
}
