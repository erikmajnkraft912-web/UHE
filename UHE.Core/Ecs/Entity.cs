using System.Numerics;

namespace UHE.Core.Ecs;

/// <summary>Scene node: a named transform with a list of components and child entities.</summary>
public sealed class Entity
{
    private readonly List<Component> _components = new();
    private readonly List<Entity> _children = new();

    internal Entity(Scene scene, int id, string name)
    {
        Scene = scene;
        Id = id;
        Name = name;
        Transform = new Transform(this);
    }

    /// <summary>Unique (within the scene) identifier, preserved across save/load.</summary>
    public int Id { get; }

    /// <summary>Entity name (used by scripts and cutscenes to reference the entity).</summary>
    public string Name { get; set; }

    /// <summary>Whether the entity is active itself (see <see cref="IsActiveInHierarchy"/>).</summary>
    public bool Active { get; set; } = true;

    /// <summary>Owning scene.</summary>
    public Scene Scene { get; }

    /// <summary>Local/world transform.</summary>
    public Transform Transform { get; }

    /// <summary>Parent entity or null for roots.</summary>
    public Entity? Parent { get; private set; }

    /// <summary>Child entities.</summary>
    public IReadOnlyList<Entity> Children => _children;

    /// <summary>Components attached to this entity.</summary>
    public IReadOnlyList<Component> Components => _components;

    /// <summary>True when this entity and all ancestors are active.</summary>
    public bool IsActiveInHierarchy => Active && (Parent == null || Parent.IsActiveInHierarchy);

    /// <summary>Convenience accessor for the world position.</summary>
    public Vector3 Position
    {
        get => Transform.WorldPosition;
        set => Transform.WorldPosition = value;
    }

    /// <summary>Adds a component and attaches it to this entity.</summary>
    public T AddComponent<T>(T component) where T : Component
    {
        ArgumentNullException.ThrowIfNull(component);
        if (component.Entity != null)
        {
            throw new InvalidOperationException("Component is already attached to an entity.");
        }
        _components.Add(component);
        component.Attach(this);
        return component;
    }

    /// <summary>Creates and adds a new component.</summary>
    public T AddComponent<T>() where T : Component, new() => AddComponent(new T());

    /// <summary>Returns the first component of type <typeparamref name="T"/> or null.</summary>
    public T? GetComponent<T>() where T : Component
    {
        for (int i = 0; i < _components.Count; i++)
        {
            if (_components[i] is T typed && typed.Enabled)
            {
                return typed;
            }
        }
        return null;
    }

    /// <summary>Returns the first component of type <typeparamref name="T"/> regardless of Enabled, or null.</summary>
    public T? GetComponentIncludingDisabled<T>() where T : Component
    {
        for (int i = 0; i < _components.Count; i++)
        {
            if (_components[i] is T typed)
            {
                return typed;
            }
        }
        return null;
    }

    /// <summary>Returns true when the entity has a component of type <typeparamref name="T"/>.</summary>
    public bool HasComponent<T>() where T : Component => GetComponentIncludingDisabled<T>() != null;

    /// <summary>Removes and detaches a component.</summary>
    public bool RemoveComponent(Component component)
    {
        if (!_components.Remove(component))
        {
            return false;
        }
        component.Detach();
        return true;
    }

    /// <summary>Reparents the entity. When <paramref name="keepWorldTransform"/> is true the world pose is preserved.</summary>
    public void SetParent(Entity? parent, bool keepWorldTransform = true)
    {
        if (ReferenceEquals(parent, Parent))
        {
            return;
        }
        if (parent != null)
        {
            if (ReferenceEquals(parent, this))
            {
                throw new InvalidOperationException("An entity cannot be parented to itself.");
            }
            if (parent.Scene != Scene)
            {
                throw new InvalidOperationException("Parent entity belongs to a different scene.");
            }
            for (Entity? e = parent; e != null; e = e.Parent)
            {
                if (ReferenceEquals(e, this))
                {
                    throw new InvalidOperationException("Reparenting would create a cycle in the hierarchy.");
                }
            }
        }
        Matrix4x4 world = Transform.WorldMatrix;
        Parent?._children.Remove(this);
        Parent = parent;
        parent?._children.Add(this);
        if (keepWorldTransform && parent != null)
        {
            Transform.SetWorldMatrix(world);
        }
        else
        {
            Transform.MarkWorldDirtyRecursive();
        }
    }

    internal void RemoveChild(Entity child) => _children.Remove(child);

    /// <summary>Returns true when this entity is a descendant of <paramref name="ancestor"/>.</summary>
    public bool IsDescendantOf(Entity ancestor)
    {
        for (Entity? e = Parent; e != null; e = e.Parent)
        {
            if (ReferenceEquals(e, ancestor))
            {
                return true;
            }
        }
        return false;
    }

    /// <inheritdoc />
    public override string ToString() => $"Entity({Id}, '{Name}')";
}
