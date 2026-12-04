using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    //Same curves as UI Toolkit EasingMode, evaluated manually
    public static class ViewEasing
    {
        private const float k_back = 1.70158f;

        public static float Evaluate(EasingMode mode, float t)
        {
            switch (mode)
            {
                case EasingMode.Linear: return t;
                case EasingMode.Ease: return CubicBezier(0.25f, 0.1f, 0.25f, 1f, t);
                case EasingMode.EaseIn: return CubicBezier(0.42f, 0f, 1f, 1f, t);
                case EasingMode.EaseOut: return CubicBezier(0f, 0f, 0.58f, 1f, t);
                case EasingMode.EaseInOut: return CubicBezier(0.42f, 0f, 0.58f, 1f, t);
                case EasingMode.EaseInSine: return 1f - Mathf.Cos(t * Mathf.PI * 0.5f);
                case EasingMode.EaseOutSine: return Mathf.Sin(t * Mathf.PI * 0.5f);
                case EasingMode.EaseInOutSine: return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;
                case EasingMode.EaseInCubic: return t * t * t;
                case EasingMode.EaseOutCubic: return 1f - Mathf.Pow(1f - t, 3f);
                case EasingMode.EaseInOutCubic: return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
                case EasingMode.EaseInCirc: return 1f - Mathf.Sqrt(1f - t * t);
                case EasingMode.EaseOutCirc: return Mathf.Sqrt(1f - (t - 1f) * (t - 1f));
                case EasingMode.EaseInOutCirc: return t < 0.5f ? (1f - Mathf.Sqrt(1f - 4f * t * t)) * 0.5f : (Mathf.Sqrt(1f - Mathf.Pow(-2f * t + 2f, 2f)) + 1f) * 0.5f;
                case EasingMode.EaseInBack: return (k_back + 1f) * t * t * t - k_back * t * t;
                case EasingMode.EaseOutBack: return 1f + (k_back + 1f) * Mathf.Pow(t - 1f, 3f) + k_back * Mathf.Pow(t - 1f, 2f);
                case EasingMode.EaseInOutBack: return EaseInOutBack(t);
                case EasingMode.EaseInBounce: return 1f - Bounce(1f - t);
                case EasingMode.EaseOutBounce: return Bounce(t);
                case EasingMode.EaseInOutBounce: return t < 0.5f ? (1f - Bounce(1f - 2f * t)) * 0.5f : (1f + Bounce(2f * t - 1f)) * 0.5f;
                case EasingMode.EaseInElastic: return t <= 0f || t >= 1f ? t : -Mathf.Pow(2f, 10f * t - 10f) * Mathf.Sin((t * 10f - 10.75f) * (2f * Mathf.PI / 3f));
                case EasingMode.EaseOutElastic: return t <= 0f || t >= 1f ? t : Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * (2f * Mathf.PI / 3f)) + 1f;
                case EasingMode.EaseInOutElastic: return Mathf.SmoothStep(0f, 1f, t);
                default: return t;
            }
        }

        private static float EaseInOutBack(float t)
        {
            const float c = k_back * 1.525f;
            return t < 0.5f
                ? Mathf.Pow(2f * t, 2f) * ((c + 1f) * 2f * t - c) * 0.5f
                : (Mathf.Pow(2f * t - 2f, 2f) * ((c + 1f) * (t * 2f - 2f) + c) + 2f) * 0.5f;
        }

        private static float Bounce(float t)
        {
            const float n = 7.5625f, d = 2.75f;
            if (t < 1f / d) return n * t * t;
            if (t < 2f / d) { t -= 1.5f / d; return n * t * t + 0.75f; }
            if (t < 2.5f / d) { t -= 2.25f / d; return n * t * t + 0.9375f; }
            t -= 2.625f / d;
            return n * t * t + 0.984375f;
        }

        //CSS-like cubic bezier solved for x with a few Newton iterations
        private static float CubicBezier(float x1, float y1, float x2, float y2, float x)
        {
            float t = x;
            for (int i = 0; i < 6; i++)
            {
                float cx = Bezier(x1, x2, t) - x;
                float dx = BezierDerivative(x1, x2, t);
                if (Mathf.Abs(dx) < 1e-5f) break;
                t = Mathf.Clamp01(t - cx / dx);
            }
            return Bezier(y1, y2, t);
        }

        private static float Bezier(float p1, float p2, float t) => 3f * (1f - t) * (1f - t) * t * p1 + 3f * (1f - t) * t * t * p2 + t * t * t;
        private static float BezierDerivative(float p1, float p2, float t) => 3f * (1f - t) * (1f - t) * p1 + 6f * (1f - t) * t * (p2 - p1) + 3f * t * t * (1f - p2);
    }
}
