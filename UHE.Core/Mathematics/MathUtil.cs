using System.Numerics;

namespace UHE.Core.Mathematics;

/// <summary>
/// Central math helpers for UHE. Vectors, matrices and quaternions are based on
/// <see cref="System.Numerics"/> types. UHE uses a right-handed coordinate system
/// (+X right, +Y up, -Z forward) and row-vector matrix convention (v' = v * M).
/// </summary>
public static class MathUtil
{
    /// <summary>Degrees to radians factor.</summary>
    public const float Deg2Rad = MathF.PI / 180f;
    /// <summary>Radians to degrees factor.</summary>
    public const float Rad2Deg = 180f / MathF.PI;
    /// <summary>Small epsilon used for comparisons.</summary>
    public const float Epsilon = 1e-6f;

    /// <summary>Clamps a value into [min, max].</summary>
    public static float Clamp(float value, float min, float max) => Math.Clamp(value, min, max);
    /// <summary>Clamps a value into [0, 1].</summary>
    public static float Clamp01(float value) => Math.Clamp(value, 0f, 1f);
    /// <summary>Linear interpolation between two scalars.</summary>
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;
    /// <summary>Linear interpolation between two 3D vectors.</summary>
    public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
    /// <summary>Inverse lerp clamped into [0, 1].</summary>
    public static float InverseLerp(float a, float b, float value) =>
        MathF.Abs(b - a) < Epsilon ? 0f : Clamp01((value - a) / (b - a));

    /// <summary>Hermite smoothstep.</summary>
    public static float SmoothStep(float t)
    {
        t = Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    /// <summary>Normalizes a vector or returns <paramref name="fallback"/> when the vector is degenerate.</summary>
    public static Vector3 SafeNormalize(Vector3 value, Vector3 fallback = default)
    {
        float length = value.Length();
        return length > Epsilon ? value / length : fallback;
    }

    /// <summary>Converts Euler angles in degrees (X = pitch, Y = yaw, Z = roll) to a unit quaternion.</summary>
    /// <remarks>Rotation order is roll (Z), then pitch (X), then yaw (Y), matching <see cref="Quaternion.CreateFromYawPitchRoll"/>.</remarks>
    public static Quaternion EulerToQuaternion(Vector3 eulerDegrees)
    {
        Vector3 r = eulerDegrees * Deg2Rad;
        return Quaternion.Normalize(Quaternion.CreateFromYawPitchRoll(r.Y, r.X, r.Z));
    }

    /// <summary>Converts a quaternion to Euler angles in degrees (X = pitch, Y = yaw, Z = roll).</summary>
    public static Vector3 QuaternionToEuler(Quaternion q)
    {
        Matrix4x4 m = Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(q));
        float sp = Math.Clamp(-m.M32, -1f, 1f);
        float pitch = MathF.Asin(sp);
        float yaw, roll;
        if (MathF.Abs(sp) > 0.99999f)
        {
            roll = 0f;
            yaw = MathF.Atan2(m.M21, m.M11);
        }
        else
        {
            yaw = MathF.Atan2(m.M31, m.M33);
            roll = MathF.Atan2(m.M12, m.M22);
        }
        return new Vector3(pitch * Rad2Deg, yaw * Rad2Deg, roll * Rad2Deg);
    }

    /// <summary>Spherical interpolation between two quaternions taking the shortest path.</summary>
    public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
    {
        float dot = Quaternion.Dot(a, b);
        if (dot < 0f)
        {
            b = new Quaternion(-b.X, -b.Y, -b.Z, -b.W);
            dot = -dot;
        }
        if (dot > 0.9995f)
        {
            Quaternion r = new(
                a.X + (b.X - a.X) * t,
                a.Y + (b.Y - a.Y) * t,
                a.Z + (b.Z - a.Z) * t,
                a.W + (b.W - a.W) * t);
            return Quaternion.Normalize(r);
        }
        float theta = MathF.Acos(Math.Clamp(dot, -1f, 1f));
        float sinTheta = MathF.Sin(theta);
        float wa = MathF.Sin((1f - t) * theta) / sinTheta;
        float wb = MathF.Sin(t * theta) / sinTheta;
        return new Quaternion(
            a.X * wa + b.X * wb,
            a.Y * wa + b.Y * wb,
            a.Z * wa + b.Z * wb,
            a.W * wa + b.W * wb);
    }

    /// <summary>Composes a translation/rotation/scale transform into a row-vector matrix.</summary>
    public static Matrix4x4 ComposeTRS(Vector3 position, Quaternion rotation, Vector3 scale) =>
        Matrix4x4.CreateScale(scale) * Matrix4x4.CreateFromQuaternion(rotation) * Matrix4x4.CreateTranslation(position);

    /// <summary>Decomposes a matrix into translation, rotation and scale.</summary>
    public static void DecomposeTRS(Matrix4x4 matrix, out Vector3 position, out Quaternion rotation, out Vector3 scale)
    {
        if (!Matrix4x4.Decompose(matrix, out scale, out rotation, out position))
        {
            position = matrix.Translation;
            rotation = Quaternion.Identity;
            scale = Vector3.One;
        }
        rotation = Quaternion.Normalize(rotation);
    }

    /// <summary>Creates an OpenGL-style right-handed perspective projection (clip Z in [-1, 1]).</summary>
    public static Matrix4x4 CreatePerspectiveGL(float fovYRadians, float aspect, float near, float far)
    {
        float f = 1f / MathF.Tan(fovYRadians * 0.5f);
        Matrix4x4 m = Matrix4x4.Identity;
        m.M11 = f / aspect;
        m.M22 = f;
        m.M33 = -(far + near) / (far - near);
        m.M34 = -1f;
        m.M43 = -2f * far * near / (far - near);
        m.M44 = 0f;
        return m;
    }

    /// <summary>Creates an OpenGL-style right-handed orthographic projection (clip Z in [-1, 1], camera looks down -Z).</summary>
    public static Matrix4x4 CreateOrtho(float left, float right, float bottom, float top, float near, float far)
    {
        float rl = MathF.Max(right - left, Epsilon);
        float tb = MathF.Max(top - bottom, Epsilon);
        float fn = MathF.Max(far - near, Epsilon);
        Matrix4x4 m = Matrix4x4.Identity;
        m.M11 = 2f / rl;
        m.M22 = 2f / tb;
        m.M33 = -2f / fn;
        m.M41 = -(right + left) / rl;
        m.M42 = -(top + bottom) / tb;
        m.M43 = -(far + near) / fn;
        m.M44 = 1f;
        return m;
    }

    /// <summary>Creates an OpenGL-style right-handed orthographic projection centered at the origin (clip Z in [-1, 1]).</summary>
    public static Matrix4x4 CreateOrthographicGL(float width, float height, float near, float far)
    {
        float w = MathF.Max(width, Epsilon) * 0.5f;
        float h = MathF.Max(height, Epsilon) * 0.5f;
        return CreateOrtho(-w, w, -h, h, near, far);
    }

    /// <summary>Creates a right-handed view matrix looking from <paramref name="eye"/> at <paramref name="target"/>.</summary>
    public static Matrix4x4 CreateLookAt(Vector3 eye, Vector3 target, Vector3 up)
    {
        Vector3 dir = target - eye;
        if (dir.LengthSquared() < Epsilon * Epsilon)
        {
            dir = -Vector3.UnitZ;
        }
        Vector3 upSafe = MathF.Abs(Vector3.Dot(SafeNormalize(dir, -Vector3.UnitZ), SafeNormalize(up, Vector3.UnitY))) > 0.999f
            ? Vector3.UnitZ
            : up;
        return Matrix4x4.CreateLookAt(eye, eye + dir, upSafe);
    }

    /// <summary>Returns the inverse-transpose of a matrix (used for normals).</summary>
    public static Matrix4x4 InverseTranspose(Matrix4x4 matrix)
    {
        if (!Matrix4x4.Invert(matrix, out Matrix4x4 inv))
        {
            return Matrix4x4.Identity;
        }
        inv.Translation = Vector3.Zero;
        return Matrix4x4.Transpose(inv);
    }

    /// <summary>Converts a single sRGB channel value into linear space.</summary>
    public static float SrgbToLinear(float c) =>
        c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);

    /// <summary>Converts a single linear channel value into sRGB space.</summary>
    public static float LinearToSrgb(float c) =>
        c <= 0.0031308f ? c * 12.92f : 1.055f * MathF.Pow(c, 1f / 2.4f) - 0.055f;

    /// <summary>Converts an sRGB vector into linear space.</summary>
    public static Vector3 SrgbToLinear(Vector3 c) =>
        new(SrgbToLinear(c.X), SrgbToLinear(c.Y), SrgbToLinear(c.Z));

    /// <summary>Converts a #RRGGBB or #RRGGBBAA hex color (sRGB) into a linear RGBA vector.</summary>
    public static Vector4 HexToLinear(string hex)
    {
        string s = hex.Trim().TrimStart('#');
        if (s.Length == 6)
        {
            s += "FF";
        }
        if (s.Length != 8 || !uint.TryParse(s, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out uint rgba))
        {
            throw new FormatException($"Invalid hex color '{hex}'. Expected #RRGGBB or #RRGGBBAA.");
        }
        float r = ((rgba >> 24) & 0xFF) / 255f;
        float g = ((rgba >> 16) & 0xFF) / 255f;
        float b = ((rgba >> 8) & 0xFF) / 255f;
        float a = (rgba & 0xFF) / 255f;
        return new Vector4(SrgbToLinear(r), SrgbToLinear(g), SrgbToLinear(b), a);
    }

    /// <summary>Converts HSV (h in [0,360), s/v in [0,1]) to linear RGB.</summary>
    public static Vector3 HsvToLinear(float h, float s, float v)
    {
        float c = v * s;
        float x = c * (1f - MathF.Abs((h / 60f % 2f) - 1f));
        float m = v - c;
        float r, g, b;
        if (h < 60f) { r = c; g = x; b = 0f; }
        else if (h < 120f) { r = x; g = c; b = 0f; }
        else if (h < 180f) { r = 0f; g = c; b = x; }
        else if (h < 240f) { r = 0f; g = x; b = c; }
        else if (h < 300f) { r = x; g = 0f; b = c; }
        else { r = c; g = 0f; b = x; }
        return SrgbToLinear(new Vector3(r + m, g + m, b + m));
    }
}
