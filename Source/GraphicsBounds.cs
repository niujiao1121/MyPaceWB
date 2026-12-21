using System;

[assembly: System.Reflection.AssemblyVersion("0.0.1.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.0.1.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("0.0.1-test")]

namespace MyPaceWB
{
    // All inputs are local Y coordinates in the graphics panel, positive upwards.
    internal struct GraphicsBounds
    {
        internal float Top, Bottom;
        internal int Padding;
        internal const float Gap = 8f;

        internal static GraphicsBounds Fit(float top, float bottom, int padding,
                                          float titleBottom, float dividerBottom, float resetTop)
        {
            float limit = Math.Min(titleBottom,dividerBottom) - Gap;
            float safeTop = Math.Min(top,limit);
            float safeBottom = Math.Max(bottom,resetTop + Gap);
            if (!(safeTop - safeBottom >= 120f))
                throw new InvalidOperationException("Invalid graphics settings geometry.");
            return new GraphicsBounds {
                Top = safeTop,
                Bottom = safeBottom,
                Padding = Math.Max(0,padding - (int)Math.Round(top - safeTop))
            };
        }
    }
}
