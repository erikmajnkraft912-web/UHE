namespace UHE.Core.Mathematics;

/// <summary>Easing functions used by cutscene keyframes and script interpolation.</summary>
public enum Easing
{
    Linear,
    Step,
    InQuad,
    OutQuad,
    InOutQuad,
    InCubic,
    OutCubic,
    InOutCubic,
    InSine,
    OutSine,
    InOutSine,
    InExpo,
    OutExpo,
    InOutExpo,
    OutBack,
    SmoothStep
}

/// <summary>Evaluates easing curves and parses easing names from content files.</summary>
public static class EasingFunctions
{
    /// <summary>Evaluates an easing function for normalized time <paramref name="t"/> in [0, 1].</summary>
    public static float Evaluate(Easing easing, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        switch (easing)
        {
            case Easing.Linear: return t;
            case Easing.Step: return t >= 1f ? 1f : 0f;
            case Easing.InQuad: return t * t;
            case Easing.OutQuad: return 1f - (1f - t) * (1f - t);
            case Easing.InOutQuad: return t < 0.5f ? 2f * t * t : 1f - MathF.Pow(-2f * t + 2f, 2f) / 2f;
            case Easing.InCubic: return t * t * t;
            case Easing.OutCubic: return 1f - MathF.Pow(1f - t, 3f);
            case Easing.InOutCubic: return t < 0.5f ? 4f * t * t * t : 1f - MathF.Pow(-2f * t + 2f, 3f) / 2f;
            case Easing.InSine: return 1f - MathF.Cos(t * MathF.PI / 2f);
            case Easing.OutSine: return MathF.Sin(t * MathF.PI / 2f);
            case Easing.InOutSine: return -(MathF.Cos(MathF.PI * t) - 1f) / 2f;
            case Easing.InExpo: return t <= 0f ? 0f : MathF.Pow(2f, 10f * t - 10f);
            case Easing.OutExpo: return t >= 1f ? 1f : 1f - MathF.Pow(2f, -10f * t);
            case Easing.InOutExpo:
                if (t <= 0f) return 0f;
                if (t >= 1f) return 1f;
                return t < 0.5f ? MathF.Pow(2f, 20f * t - 10f) / 2f : (2f - MathF.Pow(2f, -20f * t + 10f)) / 2f;
            case Easing.OutBack:
            {
                const float c1 = 1.70158f;
                const float c3 = c1 + 1f;
                return 1f + c3 * MathF.Pow(t - 1f, 3f) + c1 * MathF.Pow(t - 1f, 2f);
            }
            case Easing.SmoothStep: return t * t * (3f - 2f * t);
            default: return t;
        }
    }

    /// <summary>Parses a case-insensitive easing name (for example "easeInOutSine" or "outCubic").</summary>
    public static Easing Parse(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Easing.Linear;
        }
        string key = name.Trim().Replace("_", "").Replace("-", "").Replace(" ", "").ToLowerInvariant();
        return key switch
        {
            "linear" => Easing.Linear,
            "step" or "constant" => Easing.Step,
            "easeinquad" or "inquad" => Easing.InQuad,
            "easeoutquad" or "outquad" => Easing.OutQuad,
            "easeinoutquad" or "inoutquad" => Easing.InOutQuad,
            "easeincubic" or "incubic" => Easing.InCubic,
            "easeoutcubic" or "outcubic" => Easing.OutCubic,
            "easeinoutcubic" or "inoutcubic" => Easing.InOutCubic,
            "easeinsine" or "insine" => Easing.InSine,
            "easeoutsine" or "outsine" => Easing.OutSine,
            "easeinoutsine" or "inoutsine" or "easeinout" => Easing.InOutSine,
            "easeinexpo" or "inexpo" => Easing.InExpo,
            "easeoutexpo" or "outexpo" => Easing.OutExpo,
            "easeinoutexpo" or "inoutexpo" => Easing.InOutExpo,
            "easeoutback" or "outback" => Easing.OutBack,
            "smoothstep" or "smooth" => Easing.SmoothStep,
            _ => Easing.Linear
        };
    }

    /// <summary>Returns true when <paramref name="name"/> is a recognized easing name.</summary>
    public static bool TryParse(string? name, out Easing easing)
    {
        easing = Easing.Linear;
        if (string.IsNullOrWhiteSpace(name))
        {
            return true;
        }
        string key = name.Trim().Replace("_", "").Replace("-", "").Replace(" ", "").ToLowerInvariant();
        switch (key)
        {
            case "linear": easing = Easing.Linear; return true;
            case "step": case "constant": easing = Easing.Step; return true;
            case "easeinquad": case "inquad": easing = Easing.InQuad; return true;
            case "easeoutquad": case "outquad": easing = Easing.OutQuad; return true;
            case "easeinoutquad": case "inoutquad": easing = Easing.InOutQuad; return true;
            case "easeincubic": case "incubic": easing = Easing.InCubic; return true;
            case "easeoutcubic": case "outcubic": easing = Easing.OutCubic; return true;
            case "easeinoutcubic": case "inoutcubic": easing = Easing.InOutCubic; return true;
            case "easeinsine": case "insine": easing = Easing.InSine; return true;
            case "easeoutsine": case "outsine": easing = Easing.OutSine; return true;
            case "easeinoutsine": case "inoutsine": case "easeinout": easing = Easing.InOutSine; return true;
            case "easeinexpo": case "inexpo": easing = Easing.InExpo; return true;
            case "easeoutexpo": case "outexpo": easing = Easing.OutExpo; return true;
            case "easeinoutexpo": case "inoutexpo": easing = Easing.InOutExpo; return true;
            case "easeoutback": case "outback": easing = Easing.OutBack; return true;
            case "smoothstep": case "smooth": easing = Easing.SmoothStep; return true;
            default: return false;
        }
    }
}
