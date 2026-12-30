using System;

namespace MyPaceWB
{
    // Step once in LateUpdate. Rendering consumes only the resulting snapshot.
    // Readbacks update the estimate for the next frame, never a pass in progress.
    internal sealed class CorrectionTransition
    {
        const float ToggleSeconds = .24f, ModeSeconds = .50f;
        const float FirstSampleTimeout = .18f, CacheSeconds = 2f;
        float progress, duration = ModeSeconds, deadline, lastReading;
        float red, blue, targetRed, targetBlue;
        bool enabledLastFrame = true, cached;

        internal bool Requested { get; private set; }
        internal bool Metering { get; private set; }
        internal int Generation { get; private set; }
        internal bool Measured { get { return cached && Metering; } }
        internal float Weight { get; private set; }
        internal float Red = 1, Green = 1, Blue = 1, Exposure;

        internal void Reset()
        {
            ++Generation;
            Requested = Metering = cached = false;
            enabledLastFrame = true;
            progress = Weight = Exposure = deadline = 0;
            red = blue = targetRed = targetBlue = 0;
            Red = Green = Blue = 1;
        }

        internal bool Accept(int id, float now, float r, float b)
        {
            if (id != Generation || !Metering) return false;
            targetRed = r;
            targetBlue = b;
            lastReading = now;
            cached = true;
            // Start at the correct hue while invisible. Never snap a visible image.
            if (progress == 0) { red = r; blue = b; }
            return true;
        }

        internal void Step(float now, float delta, bool enabled, bool allModes, bool inMyPace,
                           bool autoMeter, float strength, float warmth, float tint, float exposure)
        {
            bool next = enabled && (allModes || inMyPace);
            if (next != Requested)
            {
                duration = enabled != enabledLastFrame ? ToggleSeconds : ModeSeconds;
                Requested = next;
            }
            enabledLastFrame = enabled;
            bool sample = next && autoMeter;
            if (sample != Metering)
            {
                ++Generation;
                Metering = sample;
                if (sample)
                {
                    if (progress == 0 && (!cached || now - lastReading > CacheSeconds))
                    {
                        cached = false;
                        red = blue = targetRed = targetBlue = 0;
                    }
                    deadline = now + FirstSampleTimeout;
                }
            }

            // Start metering immediately, but hold all four channels together until
            // a reading arrives. An unavailable or dark sample cannot block manual EV.
            if (progress == 0 && (!next || (sample && !cached && now < deadline))) return;
            float dt = Math.Max(0f, Math.Min(delta, 1f / 30f));
            progress = Math.Max(0f, Math.Min(1f, progress + (next ? dt : -dt) / duration));
            Weight = progress * progress * (3f - 2f * progress);
            if (sample)
            {
                float amount = 1f - (float)Math.Exp(-1.55f * dt);
                red += (targetRed - red) * amount;
                blue += (targetBlue - blue) * amount;
            }

            // Keep the current estimate during fade-out even though sampling has stopped.
            float a = autoMeter ? strength : 0;
            float gr, gg, gb;
            Meter.Gains(red * a, blue * a, warmth, tint, out gr, out gg, out gb);
            Red = 1 + (gr - 1) * Weight;
            Green = 1 + (gg - 1) * Weight;
            Blue = 1 + (gb - 1) * Weight;
            Exposure = exposure * Weight;
        }
    }
}
