using System.Numerics;
using UHE.Core.Mathematics;

namespace UHE.Core.Assets;

/// <summary>Alpha blending mode of a material (mirrors glTF alphaMode).</summary>
public enum AlphaMode
{
    Opaque,
    Mask,
    Blend
}

/// <summary>Decoded RGBA8 texture image (row 0 is the top row of the image).</summary>
public sealed class TextureImage
{
    /// <summary>Debug name (usually the image URI).</summary>
    public string Name { get; set; } = "Texture";
    /// <summary>Width in pixels.</summary>
    public int Width { get; set; }
    /// <summary>Height in pixels.</summary>
    public int Height { get; set; }
    /// <summary>RGBA8 pixel data, 4 bytes per pixel, row-major, top row first.</summary>
    public byte[] Rgba { get; set; } = Array.Empty<byte>();
}

/// <summary>Metallic-roughness PBR material parameters.</summary>
public sealed class MaterialData
{
    /// <summary>Material name.</summary>
    public string Name { get; set; } = "Material";
    /// <summary>Linear base color factor (rgba).</summary>
    public Vector4 BaseColorFactor { get; set; } = Vector4.One;
    /// <summary>Metallic factor in [0, 1].</summary>
    public float MetallicFactor { get; set; } = 0.05f;
    /// <summary>Roughness factor in [0, 1].</summary>
    public float RoughnessFactor { get; set; } = 0.7f;
    /// <summary>Linear emissive color.</summary>
    public Vector3 EmissiveFactor { get; set; } = Vector3.Zero;
    /// <summary>Emissive multiplier (KHR_materials_emissive_strength or authoring convenience).</summary>
    public float EmissiveStrength { get; set; } = 1f;
    /// <summary>Optional base color texture (decoded RGBA8).</summary>
    public TextureImage? BaseColorTexture { get; set; }
    /// <summary>Cutoff for <see cref="AlphaMode.Mask"/>.</summary>
    public float AlphaCutoff { get; set; } = 0.5f;
    /// <summary>Alpha mode.</summary>
    public AlphaMode AlphaMode { get; set; } = AlphaMode.Opaque;
    /// <summary>Disables back-face culling when true.</summary>
    public bool DoubleSided { get; set; }
    /// <summary>When true the material ignores scene lighting (emissive only). Used for neon signs.</summary>
    public bool Unlit { get; set; }

    /// <summary>Creates a deep-ish copy (texture reference is shared).</summary>
    public MaterialData Clone() => (MaterialData)MemberwiseClone();
}

/// <summary>One drawable primitive: interleaved vertex data, indices and a material.</summary>
public sealed class MeshData
{
    /// <summary>Primitive name.</summary>
    public string Name { get; set; } = "Primitive";
    /// <summary>Vertex positions (xyz per vertex).</summary>
    public float[] Positions { get; set; } = Array.Empty<float>();
    /// <summary>Vertex normals (xyz per vertex).</summary>
    public float[] Normals { get; set; } = Array.Empty<float>();
    /// <summary>Texture coordinates (uv per vertex).</summary>
    public float[] TexCoords { get; set; } = Array.Empty<float>();
    /// <summary>Triangle indices.</summary>
    public uint[] Indices { get; set; } = Array.Empty<uint>();
    /// <summary>Optional first four joint indices per vertex (skinned meshes).</summary>
    public float[]? SkinJoints { get; set; }
    /// <summary>Optional first four joint weights per vertex (skinned meshes).</summary>
    public float[]? SkinWeights { get; set; }
    /// <summary>Material used to shade this primitive.</summary>
    public MaterialData Material { get; set; } = new();
    /// <summary>Local-space bounding box minimum.</summary>
    public Vector3 BoundsMin { get; set; }
    /// <summary>Local-space bounding box maximum.</summary>
    public Vector3 BoundsMax { get; set; }

    /// <summary>Number of vertices.</summary>
    public int VertexCount => Positions.Length / 3;
    /// <summary>True when the mesh carries skinning data.</summary>
    public bool IsSkinned => SkinWeights != null && SkinJoints != null && SkinJoints.Length == VertexCount * 4 && SkinWeights.Length == VertexCount * 4;

    /// <summary>Recomputes <see cref="BoundsMin"/> and <see cref="BoundsMax"/> from positions.</summary>
    public void ComputeBounds()
    {
        if (Positions.Length < 3)
        {
            BoundsMin = Vector3.Zero;
            BoundsMax = Vector3.Zero;
            return;
        }
        Vector3 min = new(float.PositiveInfinity);
        Vector3 max = new(float.NegativeInfinity);
        for (int i = 0; i + 2 < Positions.Length; i += 3)
        {
            Vector3 p = new(Positions[i], Positions[i + 1], Positions[i + 2]);
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
        }
        BoundsMin = min;
        BoundsMax = max;
    }

    /// <summary>Computes smooth area-weighted normals for a mesh without normals.</summary>
    public static float[] ComputeNormals(float[] positions, uint[] indices)
    {
        int count = positions.Length / 3;
        float[] normals = new float[positions.Length];
        for (int i = 0; i + 2 < indices.Length; i += 3)
        {
            int i0 = (int)indices[i], i1 = (int)indices[i + 1], i2 = (int)indices[i + 2];
            if ((uint)i0 >= (uint)count || (uint)i1 >= (uint)count || (uint)i2 >= (uint)count)
            {
                continue;
            }
            Vector3 p0 = new(positions[i0 * 3], positions[i0 * 3 + 1], positions[i0 * 3 + 2]);
            Vector3 p1 = new(positions[i1 * 3], positions[i1 * 3 + 1], positions[i1 * 3 + 2]);
            Vector3 p2 = new(positions[i2 * 3], positions[i2 * 3 + 1], positions[i2 * 3 + 2]);
            Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
            for (int k = 0; k < 3; k++)
            {
                int idx = k == 0 ? i0 : k == 1 ? i1 : i2;
                normals[idx * 3] += n.X;
                normals[idx * 3 + 1] += n.Y;
                normals[idx * 3 + 2] += n.Z;
            }
        }
        for (int v = 0; v < count; v++)
        {
            Vector3 n = new(normals[v * 3], normals[v * 3 + 1], normals[v * 3 + 2]);
            n = MathUtil.SafeNormalize(n, Vector3.UnitY);
            normals[v * 3] = n.X;
            normals[v * 3 + 1] = n.Y;
            normals[v * 3 + 2] = n.Z;
        }
        return normals;
    }
}

/// <summary>Node of a model hierarchy.</summary>
public sealed class ModelNode
{
    /// <summary>Node name.</summary>
    public string Name { get; set; } = "Node";
    /// <summary>Parent node index or -1 for roots.</summary>
    public int Parent { get; set; } = -1;
    /// <summary>Child node indices.</summary>
    public int[] Children { get; set; } = Array.Empty<int>();
    /// <summary>Local translation.</summary>
    public Vector3 Translation { get; set; }
    /// <summary>Local rotation.</summary>
    public Quaternion Rotation { get; set; } = Quaternion.Identity;
    /// <summary>Local scale.</summary>
    public Vector3 Scale { get; set; } = Vector3.One;
    /// <summary>Indices into <see cref="ModelAsset.Meshes"/> drawn by this node.</summary>
    public int[] Primitives { get; set; } = Array.Empty<int>();
    /// <summary>Skin index or -1.</summary>
    public int Skin { get; set; } = -1;
}

/// <summary>Skeletal skin: joint nodes and inverse bind matrices.</summary>
public sealed class SkinData
{
    /// <summary>Skin name.</summary>
    public string Name { get; set; } = "Skin";
    /// <summary>Joint node indices.</summary>
    public int[] Joints { get; set; } = Array.Empty<int>();
    /// <summary>Inverse bind matrices (row-vector convention), one per joint.</summary>
    public Matrix4x4[] InverseBindMatrices { get; set; } = Array.Empty<Matrix4x4>();
    /// <summary>Skeleton root node index or -1.</summary>
    public int SkeletonRoot { get; set; } = -1;
}

/// <summary>Interpolation mode of an animation channel.</summary>
public enum AnimationInterpolation
{
    Linear,
    Step
}

/// <summary>Animation channel target property.</summary>
public enum AnimationPath
{
    Translation,
    Rotation,
    Scale
}

/// <summary>A single animated property track.</summary>
public sealed class AnimationChannelData
{
    /// <summary>Target node index.</summary>
    public int Node { get; set; }
    /// <summary>Animated property.</summary>
    public AnimationPath Path { get; set; }
    /// <summary>Keyframe times in seconds.</summary>
    public float[] Times { get; set; } = Array.Empty<float>();
    /// <summary>Keyframe values: 3 floats per key for translation/scale, 4 for rotation.</summary>
    public float[] Values { get; set; } = Array.Empty<float>();
    /// <summary>Interpolation mode.</summary>
    public AnimationInterpolation Interpolation { get; set; } = AnimationInterpolation.Linear;
}

/// <summary>A named skeletal animation clip.</summary>
public sealed class AnimationClipData
{
    /// <summary>Clip name.</summary>
    public string Name { get; set; } = "Animation";
    /// <summary>Clip duration in seconds.</summary>
    public float Duration { get; set; }
    /// <summary>Animated channels.</summary>
    public List<AnimationChannelData> Channels { get; } = new();
}

/// <summary>Fully loaded model: node hierarchy, primitives, skins and animation clips.</summary>
public sealed class ModelAsset
{
    /// <summary>Model name.</summary>
    public string Name { get; set; } = "Model";
    /// <summary>Source file path relative to the content root.</summary>
    public string SourcePath { get; set; } = string.Empty;
    /// <summary>All nodes of the model (not guaranteed to be parent-first, use <see cref="AnimationEvaluator"/>).</summary>
    public List<ModelNode> Nodes { get; } = new();
    /// <summary>Drawable primitives referenced by node indices.</summary>
    public List<MeshData> Meshes { get; } = new();
    /// <summary>Skins.</summary>
    public List<SkinData> Skins { get; } = new();
    /// <summary>Animation clips.</summary>
    public List<AnimationClipData> Animations { get; } = new();
    /// <summary>Root node indices.</summary>
    public int[] Roots { get; set; } = Array.Empty<int>();

    /// <summary>Finds an animation clip by name (case-insensitive), or null.</summary>
    public AnimationClipData? FindAnimation(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }
        foreach (AnimationClipData clip in Animations)
        {
            if (string.Equals(clip.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return clip;
            }
        }
        return null;
    }

    /// <summary>Computes the static (rest pose) world-space bounding box of the model.</summary>
    public BoundingBox ComputeBounds()
    {
        int n = Nodes.Count;
        Vector3[] t = new Vector3[n];
        Quaternion[] r = new Quaternion[n];
        Vector3[] s = new Vector3[n];
        Matrix4x4[] world = new Matrix4x4[n];
        AnimationEvaluator.ResetPose(this, t, r, s);
        AnimationEvaluator.ComputeWorldMatrices(this, t, r, s, world);
        BoundingBox box = BoundingBox.Empty;
        for (int i = 0; i < n; i++)
        {
            foreach (int prim in Nodes[i].Primitives)
            {
                if (prim < 0 || prim >= Meshes.Count)
                {
                    continue;
                }
                MeshData mesh = Meshes[prim];
                BoundingBox local = new(mesh.BoundsMin, mesh.BoundsMax);
                box.Encapsulate(local.Transform(world[i]));
            }
        }
        if (box.IsEmpty)
        {
            box = new BoundingBox(new Vector3(-0.5f), new Vector3(0.5f));
        }
        return box;
    }
}
