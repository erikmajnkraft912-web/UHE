using System.Numerics;

namespace UHE.Core.Mathematics;

/// <summary>Axis-aligned bounding box.</summary>
public struct BoundingBox
{
    /// <summary>Minimum corner.</summary>
    public Vector3 Min;
    /// <summary>Maximum corner.</summary>
    public Vector3 Max;

    /// <summary>Creates a bounding box from corners.</summary>
    public BoundingBox(Vector3 min, Vector3 max)
    {
        Min = min;
        Max = max;
    }

    /// <summary>An inverted box that absorbs any point via <see cref="Encapsulate"/>.</summary>
    public static BoundingBox Empty => new(new Vector3(float.PositiveInfinity), new Vector3(float.NegativeInfinity));

    /// <summary>True when the box has never been expanded.</summary>
    public bool IsEmpty => Min.X > Max.X || Min.Y > Max.Y || Min.Z > Max.Z;

    /// <summary>Box center.</summary>
    public Vector3 Center => (Min + Max) * 0.5f;

    /// <summary>Half-size of the box.</summary>
    public Vector3 Extents => (Max - Min) * 0.5f;

    /// <summary>Bounding sphere radius around the center.</summary>
    public float Radius => Extents.Length();

    /// <summary>Builds a box from a set of points.</summary>
    public static BoundingBox FromPoints(ReadOnlySpan<Vector3> points)
    {
        BoundingBox box = Empty;
        foreach (Vector3 p in points)
        {
            box.Encapsulate(p);
        }
        return box;
    }

    /// <summary>Expands the box to include a point.</summary>
    public void Encapsulate(Vector3 point)
    {
        Min = Vector3.Min(Min, point);
        Max = Vector3.Max(Max, point);
    }

    /// <summary>Expands the box to include another box.</summary>
    public void Encapsulate(BoundingBox other)
    {
        if (other.IsEmpty)
        {
            return;
        }
        Encapsulate(other.Min);
        Encapsulate(other.Max);
    }

    /// <summary>Returns the union of two boxes.</summary>
    public static BoundingBox Merge(BoundingBox a, BoundingBox b)
    {
        BoundingBox r = a;
        r.Encapsulate(b);
        return r;
    }

    /// <summary>Transforms the box by a matrix (8 corners, result is still axis aligned).</summary>
    public BoundingBox Transform(Matrix4x4 matrix)
    {
        if (IsEmpty)
        {
            return this;
        }
        BoundingBox result = Empty;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new(
                (i & 1) == 0 ? Min.X : Max.X,
                (i & 2) == 0 ? Min.Y : Max.Y,
                (i & 4) == 0 ? Min.Z : Max.Z);
            result.Encapsulate(Vector3.Transform(corner, matrix));
        }
        return result;
    }

    /// <summary>Tests intersection with another AABB.</summary>
    public bool Intersects(BoundingBox other) =>
        Min.X <= other.Max.X && Max.X >= other.Min.X &&
        Min.Y <= other.Max.Y && Max.Y >= other.Min.Y &&
        Min.Z <= other.Max.Z && Max.Z >= other.Min.Z;

    /// <summary>Tests whether a point lies inside the box.</summary>
    public bool Contains(Vector3 point) =>
        point.X >= Min.X && point.X <= Max.X &&
        point.Y >= Min.Y && point.Y <= Max.Y &&
        point.Z >= Min.Z && point.Z <= Max.Z;

    /// <inheritdoc />
    public override string ToString() => $"BoundingBox({Min} .. {Max})";
}

/// <summary>Camera frustum represented by six inward-facing planes.</summary>
public sealed class Frustum
{
    private readonly Plane[] _planes = new Plane[6];

    /// <summary>Plane order: left, right, bottom, top, near, far.</summary>
    public IReadOnlyList<Plane> Planes => _planes;

    /// <summary>Extracts a frustum from a row-vector view-projection matrix (OpenGL clip space).</summary>
    public static Frustum FromViewProjection(Matrix4x4 vp)
    {
        Frustum f = new();
        // Row-vector convention: clip = v * VP, so clip component i is the dot product of v
        // with column i of VP. Plane coefficients are therefore built from columns.
        Vector4 c0 = new(vp.M11, vp.M21, vp.M31, vp.M41);
        Vector4 c1 = new(vp.M12, vp.M22, vp.M32, vp.M42);
        Vector4 c2 = new(vp.M13, vp.M23, vp.M33, vp.M43);
        Vector4 c3 = new(vp.M14, vp.M24, vp.M34, vp.M44);
        f._planes[0] = MakePlane(c3 + c0); // left:   x + w >= 0
        f._planes[1] = MakePlane(c3 - c0); // right:  w - x >= 0
        f._planes[2] = MakePlane(c3 + c1); // bottom: y + w >= 0
        f._planes[3] = MakePlane(c3 - c1); // top:    w - y >= 0
        f._planes[4] = MakePlane(c3 + c2); // near:   z + w >= 0 (OpenGL clip space)
        f._planes[5] = MakePlane(c3 - c2); // far:    w - z >= 0
        return f;
    }

    private static Plane MakePlane(Vector4 v)
    {
        Vector3 n = new(v.X, v.Y, v.Z);
        float len = n.Length();
        if (len < 1e-12f)
        {
            return new Plane(Vector3.UnitY, 0f);
        }
        return new Plane(n / len, v.W / len);
    }

    /// <summary>Tests whether an axis-aligned box intersects or lies inside the frustum.</summary>
    public bool Intersects(BoundingBox box)
    {
        if (box.IsEmpty)
        {
            return false;
        }
        for (int i = 0; i < 6; i++)
        {
            Plane p = _planes[i];
            Vector3 positive = new(
                p.Normal.X >= 0f ? box.Max.X : box.Min.X,
                p.Normal.Y >= 0f ? box.Max.Y : box.Min.Y,
                p.Normal.Z >= 0f ? box.Max.Z : box.Min.Z);
            if (Plane.DotCoordinate(p, positive) < 0f)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Tests whether a point lies inside all frustum planes.</summary>
    public bool Contains(Vector3 point)
    {
        for (int i = 0; i < 6; i++)
        {
            if (Plane.DotCoordinate(_planes[i], point) < 0f)
            {
                return false;
            }
        }
        return true;
    }
}
