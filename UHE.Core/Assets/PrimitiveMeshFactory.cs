using System.Numerics;

namespace UHE.Core.Assets;

/// <summary>Procedurally generates built-in primitive meshes referenced as "primitive:&lt;name&gt;".</summary>
public static class PrimitiveMeshFactory
{
    private static readonly Dictionary<string, MeshData> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object Sync = new();

    /// <summary>Returns true if the key refers to a built-in primitive.</summary>
    public static bool IsPrimitiveKey(string? key) =>
        !string.IsNullOrEmpty(key) && key.StartsWith("primitive:", StringComparison.OrdinalIgnoreCase);

    /// <summary>Creates (or returns a cached) primitive mesh for keys like "primitive:cube", "primitive:sphere", "primitive:plane", "primitive:quad", "primitive:cylinder".</summary>
    public static bool TryCreate(string key, out MeshData mesh)
    {
        string name = key.StartsWith("primitive:", StringComparison.OrdinalIgnoreCase) ? key["primitive:".Length..] : key;
        name = name.Trim().ToLowerInvariant();
        lock (Sync)
        {
            if (Cache.TryGetValue(name, out MeshData? cached))
            {
                mesh = cached;
                return true;
            }
            MeshData? created = name switch
            {
                "cube" or "box" => CreateCube(1f),
                "sphere" => CreateSphere(0.5f, 32, 20),
                "plane" => CreatePlane(1f, 1f),
                "quad" => CreatePlane(1f, 1f),
                "cylinder" => CreateCylinder(0.5f, 1f, 28),
                _ => null
            };
            if (created == null)
            {
                mesh = null!;
                return false;
            }
            Cache[name] = created;
            mesh = created;
            return true;
        }
    }

    private static MaterialData DefaultMaterial(string name) => new()
    {
        Name = name,
        BaseColorFactor = Vector4.One,
        MetallicFactor = 0.1f,
        RoughnessFactor = 0.65f
    };

    private static MeshData Finish(string name, List<Vector3> pos, List<Vector3> norm, List<Vector2> uv, List<uint> idx)
    {
        MeshData mesh = new()
        {
            Name = name,
            Positions = new float[pos.Count * 3],
            Normals = new float[pos.Count * 3],
            TexCoords = new float[pos.Count * 2],
            Indices = idx.ToArray(),
            Material = DefaultMaterial(name)
        };
        for (int i = 0; i < pos.Count; i++)
        {
            mesh.Positions[i * 3] = pos[i].X;
            mesh.Positions[i * 3 + 1] = pos[i].Y;
            mesh.Positions[i * 3 + 2] = pos[i].Z;
            mesh.Normals[i * 3] = norm[i].X;
            mesh.Normals[i * 3 + 1] = norm[i].Y;
            mesh.Normals[i * 3 + 2] = norm[i].Z;
            mesh.TexCoords[i * 2] = uv[i].X;
            mesh.TexCoords[i * 2 + 1] = uv[i].Y;
        }
        mesh.ComputeBounds();
        return mesh;
    }

    private static MeshData CreateCube(float size)
    {
        float h = size * 0.5f;
        List<Vector3> pos = new(), norm = new();
        List<Vector2> uv = new();
        List<uint> idx = new();

        void Face(Vector3 normal, Vector3 tangent, Vector3 bitangent)
        {
            Vector3 center = normal * h;
            uint b = (uint)pos.Count;
            pos.Add(center - tangent * h - bitangent * h);
            pos.Add(center + tangent * h - bitangent * h);
            pos.Add(center + tangent * h + bitangent * h);
            pos.Add(center - tangent * h + bitangent * h);
            for (int i = 0; i < 4; i++) norm.Add(normal);
            uv.Add(new Vector2(0, 1));
            uv.Add(new Vector2(1, 1));
            uv.Add(new Vector2(1, 0));
            uv.Add(new Vector2(0, 0));
            idx.Add(b); idx.Add(b + 1); idx.Add(b + 2);
            idx.Add(b); idx.Add(b + 2); idx.Add(b + 3);
        }

        Face(Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY);
        Face(-Vector3.UnitZ, -Vector3.UnitX, Vector3.UnitY);
        Face(Vector3.UnitX, -Vector3.UnitZ, Vector3.UnitY);
        Face(-Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY);
        Face(Vector3.UnitY, Vector3.UnitX, -Vector3.UnitZ);
        Face(-Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ);
        return Finish("cube", pos, norm, uv, idx);
    }

    private static MeshData CreatePlane(float width, float depth)
    {
        float w = width * 0.5f, d = depth * 0.5f;
        List<Vector3> pos = new() { new(-w, 0, d), new(w, 0, d), new(w, 0, -d), new(-w, 0, -d) };
        List<Vector3> norm = new() { Vector3.UnitY, Vector3.UnitY, Vector3.UnitY, Vector3.UnitY };
        List<Vector2> uv = new() { new(0, 0), new(1, 0), new(1, 1), new(0, 1) };
        List<uint> idx = new() { 0, 1, 2, 0, 2, 3 };
        return Finish("plane", pos, norm, uv, idx);
    }

    private static MeshData CreateSphere(float radius, int segments, int rings)
    {
        List<Vector3> pos = new(), norm = new();
        List<Vector2> uv = new();
        List<uint> idx = new();
        for (int y = 0; y <= rings; y++)
        {
            float v = (float)y / rings;
            float phi = v * MathF.PI;
            for (int x = 0; x <= segments; x++)
            {
                float u = (float)x / segments;
                float theta = u * MathF.PI * 2f;
                Vector3 n = new(
                    MathF.Sin(phi) * MathF.Cos(theta),
                    MathF.Cos(phi),
                    MathF.Sin(phi) * MathF.Sin(theta));
                pos.Add(n * radius);
                norm.Add(n);
                uv.Add(new Vector2(u, v));
            }
        }
        int stride = segments + 1;
        for (int y = 0; y < rings; y++)
        {
            for (int x = 0; x < segments; x++)
            {
                uint a = (uint)(y * stride + x);
                uint b = (uint)((y + 1) * stride + x);
                uint c = (uint)((y + 1) * stride + x + 1);
                uint d = (uint)(y * stride + x + 1);
                idx.Add(a); idx.Add(d); idx.Add(b);
                idx.Add(d); idx.Add(c); idx.Add(b);
            }
        }
        return Finish("sphere", pos, norm, uv, idx);
    }

    private static MeshData CreateCylinder(float radius, float height, int segments)
    {
        float h = height * 0.5f;
        List<Vector3> pos = new(), norm = new();
        List<Vector2> uv = new();
        List<uint> idx = new();
        for (int i = 0; i <= segments; i++)
        {
            float u = (float)i / segments;
            float theta = u * MathF.PI * 2f;
            float cx = MathF.Cos(theta), sz = MathF.Sin(theta);
            pos.Add(new Vector3(cx * radius, -h, sz * radius));
            pos.Add(new Vector3(cx * radius, h, sz * radius));
            norm.Add(new Vector3(cx, 0, sz));
            norm.Add(new Vector3(cx, 0, sz));
            uv.Add(new Vector2(u, 1));
            uv.Add(new Vector2(u, 0));
        }
        for (int i = 0; i < segments; i++)
        {
            uint a = (uint)(i * 2), b = (uint)(i * 2 + 1), c = (uint)(i * 2 + 2), d = (uint)(i * 2 + 3);
            idx.Add(a); idx.Add(b); idx.Add(c);
            idx.Add(c); idx.Add(b); idx.Add(d);
        }
        // Caps
        for (int cap = 0; cap < 2; cap++)
        {
            float y = cap == 0 ? h : -h;
            Vector3 n = cap == 0 ? Vector3.UnitY : -Vector3.UnitY;
            uint center = (uint)pos.Count;
            pos.Add(new Vector3(0, y, 0)); norm.Add(n); uv.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i <= segments; i++)
            {
                float theta = (float)i / segments * MathF.PI * 2f;
                float cx = MathF.Cos(theta), sz = MathF.Sin(theta);
                pos.Add(new Vector3(cx * radius, y, sz * radius)); norm.Add(n);
                uv.Add(new Vector2(0.5f + cx * 0.5f, 0.5f + sz * 0.5f));
            }
            for (int i = 0; i < segments; i++)
            {
                uint a = center + 1 + (uint)i, b = center + 2 + (uint)i;
                if (cap == 0) { idx.Add(center); idx.Add(b); idx.Add(a); }
                else { idx.Add(center); idx.Add(a); idx.Add(b); }
            }
        }
        return Finish("cylinder", pos, norm, uv, idx);
    }
}
