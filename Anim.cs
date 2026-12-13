using System;
using System.Drawing;

namespace GlassControls
{
    // Shared motion math. Exponential smoothing is frame-rate independent,
    // which keeps every hover/toggle/scroll consistent at 30 fps or 144 fps.
    static class Anim
    {
        public static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }

        public static float Clamp(float v, float lo, float hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        public static float OutCubic(float t)
        {
            t = Clamp01(t);
            float u = 1f - t;
            return 1f - u * u * u;
        }

        public static float InOutCubic(float t)
        {
            t = Clamp01(t);
            if (t < 0.5f) return 4f * t * t * t;
            float u = -2f * t + 2f;
            return 1f - (u * u * u) * 0.5f;
        }

        // halfLife in seconds; returns the new value.
        public static float Smooth(float current, float target, float halfLife, float dt)
        {
            if (halfLife <= 0.0001f) return target;
            float k = 1f - (float)Math.Pow(0.5, dt / halfLife);
            return current + (target - current) * k;
        }

        public static Color Lerp(Color a, Color b, float t)
        {
            t = Clamp01(t);
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        // Multiplies an existing alpha by a factor.
        public static Color Alpha(Color c, float a)
        {
            int v = (int)(c.A * Clamp01(a));
            return Color.FromArgb(v, c.R, c.G, c.B);
        }

        public static Color Rgb(int r, int g, int b, float a)
        {
            return Color.FromArgb((int)(255f * Clamp01(a)), r, g, b);
        }

        // 0..1 wave.
        public static float Wave(float time, float period, float phase)
        {
            return 0.5f + 0.5f * (float)Math.Sin((time / period + phase) * Math.PI * 2.0);
        }
    }
}
