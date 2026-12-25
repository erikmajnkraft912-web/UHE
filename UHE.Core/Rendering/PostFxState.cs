using System.Numerics;
using UHE.Core.Mathematics;

namespace UHE.Core.Rendering;

/// <summary>Post-processing parameters consumed by the renderer and animated by cutscene PostFx tracks.</summary>
public struct PostFxState
{
    /// <summary>Exposure multiplier applied before tone mapping.</summary>
    public float Exposure;
    /// <summary>Bloom strength in [0, 1+].</summary>
    public float Bloom;
    /// <summary>Vignette strength in [0, 1].</summary>
    public float Vignette;
    /// <summary>Color saturation (1 = neutral).</summary>
    public float Saturation;
    /// <summary>Color contrast (1 = neutral).</summary>
    public float Contrast;
    /// <summary>Color tint multiplier (1,1,1 = neutral).</summary>
    public Vector3 Tint;
    /// <summary>Fade-to-black amount in [0, 1].</summary>
    public float Fade;

    /// <summary>Default "urban dusk" look.</summary>
    public static PostFxState Default => new()
    {
        Exposure = 1.05f,
        Bloom = 0.45f,
        Vignette = 0.32f,
        Saturation = 1.05f,
        Contrast = 1.02f,
        Tint = Vector3.One,
        Fade = 0f
    };

    /// <summary>Linearly interpolates two post-processing states.</summary>
    public static PostFxState Lerp(PostFxState a, PostFxState b, float t) => new()
    {
        Exposure = MathUtil.Lerp(a.Exposure, b.Exposure, t),
        Bloom = MathUtil.Lerp(a.Bloom, b.Bloom, t),
        Vignette = MathUtil.Lerp(a.Vignette, b.Vignette, t),
        Saturation = MathUtil.Lerp(a.Saturation, b.Saturation, t),
        Contrast = MathUtil.Lerp(a.Contrast, b.Contrast, t),
        Tint = Vector3.Lerp(a.Tint, b.Tint, t),
        Fade = MathUtil.Lerp(a.Fade, b.Fade, t)
    };
}
