using System.Numerics;
using MathUtil_ = UHE.Core.Mathematics.MathUtil;

namespace UHE.Core.Ecs;

/// <summary>Renders a model (.glb/.gltf) or a built-in primitive ("primitive:cube", "primitive:sphere", ...).</summary>
public sealed class MeshRendererComponent : Component
{
    /// <summary>Model asset key relative to the content root or a "primitive:..." key.</summary>
    public string Mesh { get; set; } = string.Empty;
    /// <summary>Hides the entity when false.</summary>
    public bool Visible { get; set; } = true;
    /// <summary>Whether the entity contributes to the shadow map.</summary>
    public bool CastShadow { get; set; } = true;
    /// <summary>Multiplies material base color by <see cref="Tint"/> when true.</summary>
    public bool UseTint { get; set; }
    /// <summary>Linear RGBA color multiplier.</summary>
    public Vector4 Tint { get; set; } = Vector4.One;
    /// <summary>Overrides material metallic/roughness values when true.</summary>
    public bool OverrideMetallicRoughness { get; set; }
    /// <summary>Metallic override in [0, 1].</summary>
    public float Metallic { get; set; } = 0.1f;
    /// <summary>Roughness override in [0, 1].</summary>
    public float Roughness { get; set; } = 0.6f;
    /// <summary>Emissive multiplier override added to the material (used for glowing objects).</summary>
    public float EmissionBoost { get; set; }
}

/// <summary>Camera projection mode.</summary>
public enum ProjectionMode
{
    Perspective,
    Orthographic
}

/// <summary>Defines a camera; its view matrix comes from the owning entity's world transform (camera looks along -Z).</summary>
public sealed class CameraComponent : Component
{
    /// <summary>Vertical field of view in degrees (perspective mode).</summary>
    public float FovYDegrees { get; set; } = 60f;
    /// <summary>Near clipping plane.</summary>
    public float Near { get; set; } = 0.1f;
    /// <summary>Far clipping plane.</summary>
    public float Far { get; set; } = 400f;
    /// <summary>Projection mode.</summary>
    public ProjectionMode Projection { get; set; } = ProjectionMode.Perspective;
    /// <summary>Visible world height in orthographic mode.</summary>
    public float OrthoHeight { get; set; } = 10f;
    /// <summary>Preferred camera of the scene.</summary>
    public bool Primary { get; set; } = true;

    /// <summary>Computes the view matrix from the owning entity's world transform.</summary>
    public Matrix4x4 GetViewMatrix()
    {
        if (!Matrix4x4.Invert(Entity.Transform.WorldMatrix, out Matrix4x4 view))
        {
            view = Matrix4x4.Identity;
        }
        return view;
    }

    /// <summary>Computes the projection matrix for the given aspect ratio (width / height).</summary>
    public Matrix4x4 GetProjectionMatrix(float aspect)
    {
        aspect = MathF.Max(aspect, 1e-4f);
        if (Projection == ProjectionMode.Orthographic)
        {
            float halfH = OrthoHeight * 0.5f;
            float halfW = halfH * aspect;
            Matrix4x4 p = MathUtil_.CreateOrtho(-halfW, halfW, -halfH, halfH, Near, Far);
            return p;
        }
        return MathUtil_.CreatePerspectiveGL(FovYDegrees * MathUtil_.Deg2Rad, aspect, Near, Far);
    }

    /// <summary>Computes the combined view-projection matrix.</summary>
    public Matrix4x4 GetViewProjection(float aspect) => GetViewMatrix() * GetProjectionMatrix(aspect);
}

/// <summary>Light kind.</summary>
public enum LightType
{
    Directional,
    Point
}

/// <summary>Directional or point light. Directional light shines along the entity's -Z axis; point light position is the entity's world position.</summary>
public sealed class LightComponent : Component
{
    /// <summary>Light kind.</summary>
    public LightType Type { get; set; } = LightType.Point;
    /// <summary>Linear RGB color.</summary>
    public Vector3 Color { get; set; } = Vector3.One;
    /// <summary>Intensity multiplier.</summary>
    public float Intensity { get; set; } = 1f;
    /// <summary>Attenuation range for point lights.</summary>
    public float Range { get; set; } = 12f;
    /// <summary>Enables shadow casting (directional lights only, first shadow-casting light is used).</summary>
    public bool CastShadows { get; set; }

    /// <summary>World-space direction the light travels (directional lights).</summary>
    public Vector3 GetDirection() => MathUtil_.SafeNormalize(Entity.Transform.Forward, new Vector3(-0.3f, -1f, 0.2f));
}

/// <summary>Collision shape of a rigid body.</summary>
public enum RigidBodyShape
{
    Sphere,
    Box
}

/// <summary>Rigid body component. Dynamic bodies are spheres (full linear + angular integration); static bodies are AABB boxes.</summary>
public sealed class RigidBodyComponent : Component
{
    /// <summary>Shape kind.</summary>
    public RigidBodyShape Shape { get; set; } = RigidBodyShape.Sphere;
    /// <summary>Radius for sphere bodies.</summary>
    public float Radius { get; set; } = 0.5f;
    /// <summary>Half extents for static box colliders (world axis aligned).</summary>
    public Vector3 HalfExtents { get; set; } = new(0.5f);
    /// <summary>Mass of dynamic bodies (kg).</summary>
    public float Mass { get; set; } = 1f;
    /// <summary>Restitution (bounciness) in [0, 1].</summary>
    public float Restitution { get; set; } = 0.45f;
    /// <summary>Surface friction in [0, 1].</summary>
    public float Friction { get; set; } = 0.25f;
    /// <summary>Static bodies never move and act as colliders.</summary>
    public bool IsStatic { get; set; }
    /// <summary>Whether gravity is applied to dynamic bodies.</summary>
    public bool UseGravity { get; set; } = true;
    /// <summary>Last known linear velocity (synced from the physics backend).</summary>
    public Vector3 Velocity { get; set; }
    /// <summary>Last known angular velocity (synced from the physics backend).</summary>
    public Vector3 AngularVelocity { get; set; }
}

/// <summary>Skeletal animation playback state for skinned models.</summary>
public sealed class AnimatorComponent : Component
{
    /// <summary>Name of the clip to play (empty = rest pose).</summary>
    public string Clip { get; set; } = string.Empty;
    /// <summary>Current clip time in seconds.</summary>
    public float Time { get; set; }
    /// <summary>Playback speed multiplier.</summary>
    public float Speed { get; set; } = 1f;
    /// <summary>Loops the clip when true.</summary>
    public bool Loop { get; set; } = true;
    /// <summary>Advances the clip automatically during scene updates when true.</summary>
    public bool Playing { get; set; } = true;
}

/// <summary>Attaches a UHE Script (by name) to an entity.</summary>
public sealed class ScriptComponent : Component
{
    /// <summary>Script name (matches the .uhes script declaration and file name).</summary>
    public string Script { get; set; } = string.Empty;
}
