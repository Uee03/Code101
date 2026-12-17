using System;

namespace Code101.Tweening
{
    /// <summary>
    /// Pure easing functions. Every function maps a normalized time t in 0..1 to a progress value that is 0 at
    /// t = 0 and 1 at t = 1 (up to float rounding; <see cref="Evaluate"/> returns exactly 0 and 1 at the ends).
    /// Back and Elastic leave the 0..1 range in between on purpose.
    /// </summary>
    public static class Easing
    {
        /// <summary>Back overshoot constant (about 10 percent past the target).</summary>
        public const float BackOvershoot = 1.70158f;

        private const float BackInOutOvershoot = BackOvershoot * 1.525f;
        private const float ElasticPeriod = 2f * MathF.PI / 3f;
        private const float ElasticInOutPeriod = 2f * MathF.PI / 4.5f;
        private const float BounceStrength = 7.5625f;
        private const float BounceDivisor = 2.75f;

        /// <summary>Evaluates <paramref name="ease"/> at <paramref name="t"/>, clamped to 0..1 first.</summary>
        public static float Evaluate(Ease ease, float t)
        {
            if (t <= 0f)
            {
                return 0f;
            }

            if (t >= 1f)
            {
                return 1f;
            }

            switch (ease)
            {
                case Ease.Linear:
                    return t;
                case Ease.InSine:
                    return InSine(t);
                case Ease.OutSine:
                    return OutSine(t);
                case Ease.InOutSine:
                    return InOutSine(t);
                case Ease.InQuad:
                    return InQuad(t);
                case Ease.OutQuad:
                    return OutQuad(t);
                case Ease.InOutQuad:
                    return InOutQuad(t);
                case Ease.InCubic:
                    return InCubic(t);
                case Ease.OutCubic:
                    return OutCubic(t);
                case Ease.InOutCubic:
                    return InOutCubic(t);
                case Ease.InQuart:
                    return InQuart(t);
                case Ease.OutQuart:
                    return OutQuart(t);
                case Ease.InOutQuart:
                    return InOutQuart(t);
                case Ease.InQuint:
                    return InQuint(t);
                case Ease.OutQuint:
                    return OutQuint(t);
                case Ease.InOutQuint:
                    return InOutQuint(t);
                case Ease.InExpo:
                    return InExpo(t);
                case Ease.OutExpo:
                    return OutExpo(t);
                case Ease.InOutExpo:
                    return InOutExpo(t);
                case Ease.InCirc:
                    return InCirc(t);
                case Ease.OutCirc:
                    return OutCirc(t);
                case Ease.InOutCirc:
                    return InOutCirc(t);
                case Ease.InBack:
                    return InBack(t);
                case Ease.OutBack:
                    return OutBack(t);
                case Ease.InOutBack:
                    return InOutBack(t);
                case Ease.InElastic:
                    return InElastic(t);
                case Ease.OutElastic:
                    return OutElastic(t);
                case Ease.InOutElastic:
                    return InOutElastic(t);
                case Ease.InBounce:
                    return InBounce(t);
                case Ease.OutBounce:
                    return OutBounce(t);
                case Ease.InOutBounce:
                    return InOutBounce(t);
                case Ease.Smoothstep:
                    return Smoothstep(t);
                case Ease.Smootherstep:
                    return Smootherstep(t);
                default:
                    return t;
            }
        }

        /// <summary>Sine, slow start.</summary>
        public static float InSine(float t)
        {
            return 1f - MathF.Cos(t * MathF.PI / 2f);
        }

        /// <summary>Sine, slow end.</summary>
        public static float OutSine(float t)
        {
            return MathF.Sin(t * MathF.PI / 2f);
        }

        /// <summary>Sine, slow start and end.</summary>
        public static float InOutSine(float t)
        {
            return -(MathF.Cos(MathF.PI * t) - 1f) / 2f;
        }

        /// <summary>Quadratic, slow start.</summary>
        public static float InQuad(float t)
        {
            return t * t;
        }

        /// <summary>Quadratic, slow end.</summary>
        public static float OutQuad(float t)
        {
            float inverse = 1f - t;
            return 1f - inverse * inverse;
        }

        /// <summary>Quadratic, slow start and end.</summary>
        public static float InOutQuad(float t)
        {
            if (t < 0.5f)
            {
                return 2f * t * t;
            }

            float k = -2f * t + 2f;
            return 1f - k * k / 2f;
        }

        /// <summary>Cubic, slow start.</summary>
        public static float InCubic(float t)
        {
            return t * t * t;
        }

        /// <summary>Cubic, slow end.</summary>
        public static float OutCubic(float t)
        {
            float inverse = 1f - t;
            return 1f - inverse * inverse * inverse;
        }

        /// <summary>Cubic, slow start and end.</summary>
        public static float InOutCubic(float t)
        {
            if (t < 0.5f)
            {
                return 4f * t * t * t;
            }

            float k = -2f * t + 2f;
            return 1f - k * k * k / 2f;
        }

        /// <summary>Quartic, slow start.</summary>
        public static float InQuart(float t)
        {
            return t * t * t * t;
        }

        /// <summary>Quartic, slow end.</summary>
        public static float OutQuart(float t)
        {
            float inverse = 1f - t;
            return 1f - inverse * inverse * inverse * inverse;
        }

        /// <summary>Quartic, slow start and end.</summary>
        public static float InOutQuart(float t)
        {
            if (t < 0.5f)
            {
                return 8f * t * t * t * t;
            }

            float k = -2f * t + 2f;
            return 1f - k * k * k * k / 2f;
        }

        /// <summary>Quintic, slow start.</summary>
        public static float InQuint(float t)
        {
            return t * t * t * t * t;
        }

        /// <summary>Quintic, slow end.</summary>
        public static float OutQuint(float t)
        {
            float inverse = 1f - t;
            return 1f - inverse * inverse * inverse * inverse * inverse;
        }

        /// <summary>Quintic, slow start and end.</summary>
        public static float InOutQuint(float t)
        {
            if (t < 0.5f)
            {
                return 16f * t * t * t * t * t;
            }

            float k = -2f * t + 2f;
            return 1f - k * k * k * k * k / 2f;
        }

        /// <summary>Exponential, very slow start.</summary>
        public static float InExpo(float t)
        {
            if (t <= 0f)
            {
                return 0f;
            }

            return MathF.Pow(2f, 10f * t - 10f);
        }

        /// <summary>Exponential, very slow end.</summary>
        public static float OutExpo(float t)
        {
            if (t >= 1f)
            {
                return 1f;
            }

            return 1f - MathF.Pow(2f, -10f * t);
        }

        /// <summary>Exponential, very slow start and end.</summary>
        public static float InOutExpo(float t)
        {
            if (t <= 0f)
            {
                return 0f;
            }

            if (t >= 1f)
            {
                return 1f;
            }

            if (t < 0.5f)
            {
                return MathF.Pow(2f, 20f * t - 10f) / 2f;
            }

            return (2f - MathF.Pow(2f, -20f * t + 10f)) / 2f;
        }

        /// <summary>Circular, slow start.</summary>
        public static float InCirc(float t)
        {
            return 1f - MathF.Sqrt(1f - t * t);
        }

        /// <summary>Circular, slow end.</summary>
        public static float OutCirc(float t)
        {
            float shifted = t - 1f;
            return MathF.Sqrt(1f - shifted * shifted);
        }

        /// <summary>Circular, slow start and end.</summary>
        public static float InOutCirc(float t)
        {
            if (t < 0.5f)
            {
                float doubled = 2f * t;
                return (1f - MathF.Sqrt(1f - doubled * doubled)) / 2f;
            }

            float k = -2f * t + 2f;
            return (MathF.Sqrt(1f - k * k) + 1f) / 2f;
        }

        /// <summary>Pulls back below 0 before moving to 1.</summary>
        public static float InBack(float t)
        {
            return (BackOvershoot + 1f) * t * t * t - BackOvershoot * t * t;
        }

        /// <summary>Overshoots 1, then settles back to 1.</summary>
        public static float OutBack(float t)
        {
            float shifted = t - 1f;
            return 1f + (BackOvershoot + 1f) * shifted * shifted * shifted + BackOvershoot * shifted * shifted;
        }

        /// <summary>Pulls back at the start and overshoots at the end.</summary>
        public static float InOutBack(float t)
        {
            if (t < 0.5f)
            {
                float doubled = 2f * t;
                return doubled * doubled * ((BackInOutOvershoot + 1f) * doubled - BackInOutOvershoot) / 2f;
            }

            float shifted = 2f * t - 2f;
            return (shifted * shifted * ((BackInOutOvershoot + 1f) * shifted + BackInOutOvershoot) + 2f) / 2f;
        }

        /// <summary>Wobbles around 0 before snapping to 1.</summary>
        public static float InElastic(float t)
        {
            if (t <= 0f)
            {
                return 0f;
            }

            if (t >= 1f)
            {
                return 1f;
            }

            return -MathF.Pow(2f, 10f * t - 10f) * MathF.Sin((10f * t - 10.75f) * ElasticPeriod);
        }

        /// <summary>Overshoots 1 and wobbles until it settles on 1.</summary>
        public static float OutElastic(float t)
        {
            if (t <= 0f)
            {
                return 0f;
            }

            if (t >= 1f)
            {
                return 1f;
            }

            return MathF.Pow(2f, -10f * t) * MathF.Sin((10f * t - 0.75f) * ElasticPeriod) + 1f;
        }

        /// <summary>Wobbles at both ends.</summary>
        public static float InOutElastic(float t)
        {
            if (t <= 0f)
            {
                return 0f;
            }

            if (t >= 1f)
            {
                return 1f;
            }

            float wave = MathF.Sin((20f * t - 11.125f) * ElasticInOutPeriod);
            if (t < 0.5f)
            {
                return -(MathF.Pow(2f, 20f * t - 10f) * wave) / 2f;
            }

            return MathF.Pow(2f, -20f * t + 10f) * wave / 2f + 1f;
        }

        /// <summary>Bounces like a dropped ball, mirrored so the bounces come first.</summary>
        public static float InBounce(float t)
        {
            return 1f - OutBounce(1f - t);
        }

        /// <summary>Falls to 1 and bounces three times before resting.</summary>
        public static float OutBounce(float t)
        {
            if (t < 1f / BounceDivisor)
            {
                return BounceStrength * t * t;
            }

            if (t < 2f / BounceDivisor)
            {
                float shifted = t - 1.5f / BounceDivisor;
                return BounceStrength * shifted * shifted + 0.75f;
            }

            if (t < 2.5f / BounceDivisor)
            {
                float shifted = t - 2.25f / BounceDivisor;
                return BounceStrength * shifted * shifted + 0.9375f;
            }

            float last = t - 2.625f / BounceDivisor;
            return BounceStrength * last * last + 0.984375f;
        }

        /// <summary>Bounces at both ends.</summary>
        public static float InOutBounce(float t)
        {
            if (t < 0.5f)
            {
                return (1f - OutBounce(1f - 2f * t)) / 2f;
            }

            return (1f + OutBounce(2f * t - 1f)) / 2f;
        }

        /// <summary>3t^2 - 2t^3: slow start, slow end, zero slope at both ends.</summary>
        public static float Smoothstep(float t)
        {
            return t * t * (3f - 2f * t);
        }

        /// <summary>6t^5 - 15t^4 + 10t^3: like Smoothstep with zero curvature at both ends too.</summary>
        public static float Smootherstep(float t)
        {
            return t * t * t * (t * (6f * t - 15f) + 10f);
        }
    }
}
