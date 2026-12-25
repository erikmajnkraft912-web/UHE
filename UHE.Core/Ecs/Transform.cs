using System.Numerics;
using UHE.Core.Mathematics;

// Alias so component files stay readable.
using MathUtil_ = UHE.Core.Mathematics.MathUtil;

namespace UHE.Core.Ecs;

/// <summary>Position/rotation/scale of an entity with cached local and world matrices.</summary>
public sealed class Transform
{
    private readonly Entity _entity;
    private Vector3 _localPosition = Vector3.Zero;
    private Quaternion _localRotation = Quaternion.Identity;
    private Vector3 _localScale = Vector3.One;
    private Matrix4x4 _localMatrix = Matrix4x4.Identity;
    private Matrix4x4 _worldMatrix = Matrix4x4.Identity;
    private bool _localDirty = true;
    private bool _worldDirty = true;

    internal Transform(Entity entity)
    {
        _entity = entity;
    }

    /// <summary>Position relative to the parent (or world position for root entities).</summary>
    public Vector3 LocalPosition
    {
        get => _localPosition;
        set { _localPosition = value; MarkLocalDirty(); }
    }

    /// <summary>Rotation relative to the parent (or world rotation for root entities).</summary>
    public Quaternion LocalRotation
    {
        get => _localRotation;
        set { _localRotation = Quaternion.Normalize(value); MarkLocalDirty(); }
    }

    /// <summary>Scale relative to the parent.</summary>
    public Vector3 LocalScale
    {
        get => _localScale;
        set { _localScale = value; MarkLocalDirty(); }
    }

    /// <summary>Local Euler angles in degrees (X = pitch, Y = yaw, Z = roll).</summary>
    public Vector3 LocalEulerDegrees
    {
        get => MathUtil.QuaternionToEuler(_localRotation);
        set => LocalRotation = MathUtil.EulerToQuaternion(value);
    }

    /// <summary>World-space position. Setting it converts the value into parent space.</summary>
    public Vector3 WorldPosition
    {
        get => WorldMatrix.Translation;
        set
        {
            Entity? parent = _entity.Parent;
            if (parent == null)
            {
                LocalPosition = value;
                return;
            }
            if (Matrix4x4.Invert(parent.Transform.WorldMatrix, out Matrix4x4 inv))
            {
                LocalPosition = Vector3.Transform(value, inv);
            }
            else
            {
                LocalPosition = value;
            }
        }
    }

    /// <summary>World-space rotation. Setting it converts the value into parent space.</summary>
    public Quaternion WorldRotation
    {
        get
        {
            if (!Matrix4x4.Decompose(WorldMatrix, out _, out Quaternion rot, out _))
            {
                rot = _localRotation;
            }
            return Quaternion.Normalize(rot);
        }
        set
        {
            Entity? parent = _entity.Parent;
            if (parent == null)
            {
                LocalRotation = value;
                return;
            }
            if (Matrix4x4.Decompose(parent.Transform.WorldMatrix, out _, out Quaternion parentRot, out _))
            {
                Quaternion inv = Quaternion.Inverse(parentRot);
                LocalRotation = inv * value;
            }
            else
            {
                LocalRotation = value;
            }
        }
    }

    /// <summary>World-space Euler angles in degrees (X = pitch, Y = yaw, Z = roll).</summary>
    public Vector3 WorldEulerDegrees
    {
        get => MathUtil.QuaternionToEuler(WorldRotation);
        set => WorldRotation = MathUtil.EulerToQuaternion(value);
    }

    /// <summary>Local TRS matrix.</summary>
    public Matrix4x4 LocalMatrix
    {
        get
        {
            if (_localDirty)
            {
                _localMatrix = MathUtil.ComposeTRS(_localPosition, _localRotation, _localScale);
                _localDirty = false;
            }
            return _localMatrix;
        }
    }

    /// <summary>World matrix (recursively resolved through the parent chain).</summary>
    public Matrix4x4 WorldMatrix
    {
        get
        {
            if (_worldDirty)
            {
                Entity? parent = _entity.Parent;
                _worldMatrix = parent == null ? LocalMatrix : LocalMatrix * parent.Transform.WorldMatrix;
                _worldDirty = false;
            }
            return _worldMatrix;
        }
    }

    /// <summary>World-space forward direction (-Z axis of the world matrix).</summary>
    public Vector3 Forward => MathUtil.SafeNormalize(Vector3.TransformNormal(-Vector3.UnitZ, WorldMatrix), -Vector3.UnitZ);
    /// <summary>World-space right direction (+X axis).</summary>
    public Vector3 Right => MathUtil.SafeNormalize(Vector3.TransformNormal(Vector3.UnitX, WorldMatrix), Vector3.UnitX);
    /// <summary>World-space up direction (+Y axis).</summary>
    public Vector3 Up => MathUtil.SafeNormalize(Vector3.TransformNormal(Vector3.UnitY, WorldMatrix), Vector3.UnitY);

    /// <summary>Decomposes a world matrix into local TRS relative to the current parent.</summary>
    public void SetWorldMatrix(Matrix4x4 world)
    {
        Entity? parent = _entity.Parent;
        Matrix4x4 local = world;
        if (parent != null && Matrix4x4.Invert(parent.Transform.WorldMatrix, out Matrix4x4 inv))
        {
            local = world * inv;
        }
        MathUtil.DecomposeTRS(local, out Vector3 pos, out Quaternion rot, out Vector3 scale);
        _localPosition = pos;
        _localRotation = rot;
        _localScale = scale;
        MarkLocalDirty();
    }

    /// <summary>Sets world position and rotation (scale unchanged) in one operation.</summary>
    public void SetWorldPose(Vector3 position, Quaternion rotation)
    {
        Entity? parent = _entity.Parent;
        if (parent == null)
        {
            _localPosition = position;
            _localRotation = Quaternion.Normalize(rotation);
        }
        else
        {
            if (Matrix4x4.Invert(parent.Transform.WorldMatrix, out Matrix4x4 inv))
            {
                Matrix4x4 world = Matrix4x4.CreateFromQuaternion(rotation) * Matrix4x4.CreateTranslation(position);
                Matrix4x4 local = world * inv;
                MathUtil.DecomposeTRS(local, out Vector3 pos, out Quaternion rot, out _);
                _localPosition = pos;
                _localRotation = Quaternion.Normalize(rot);
            }
            else
            {
                _localPosition = position;
                _localRotation = Quaternion.Normalize(rotation);
            }
        }
        MarkLocalDirty();
    }

    private void MarkLocalDirty()
    {
        _localDirty = true;
        MarkWorldDirtyRecursive();
    }

    /// <summary>Invalidates cached world matrices of this transform and all descendants.</summary>
    public void MarkWorldDirtyRecursive()
    {
        _worldDirty = true;
        foreach (Entity child in _entity.Children)
        {
            child.Transform.MarkWorldDirtyRecursive();
        }
    }
}
