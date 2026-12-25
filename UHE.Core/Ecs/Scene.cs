namespace UHE.Core.Ecs;

/// <summary>Scene container holding an entity hierarchy.</summary>
public sealed class Scene
{
    private readonly List<Entity> _entities = new();
    private int _nextId = 1;

    /// <summary>Scene name.</summary>
    public string Name { get; set; } = "Scene";

    /// <summary>All entities in creation order.</summary>
    public IReadOnlyList<Entity> Entities => _entities;

    /// <summary>Entities without a parent.</summary>
    public IEnumerable<Entity> RootEntities => _entities.Where(e => e.Parent == null);

    /// <summary>Finds the active camera entity: first camera marked Primary, otherwise the first active camera.</summary>
    public Entity? ActiveCamera
    {
        get
        {
            Entity? fallback = null;
            foreach (Entity e in _entities)
            {
                if (!e.IsActiveInHierarchy)
                {
                    continue;
                }
                CameraComponent? cam = e.GetComponent<CameraComponent>();
                if (cam == null)
                {
                    continue;
                }
                if (cam.Primary)
                {
                    return e;
                }
                fallback ??= e;
            }
            return fallback;
        }
    }

    /// <summary>Creates a new entity with a fresh id.</summary>
    public Entity CreateEntity(string name, Entity? parent = null)
    {
        Entity entity = new(this, _nextId++, name);
        _entities.Add(entity);
        if (parent != null)
        {
            entity.SetParent(parent, false);
        }
        return entity;
    }

    /// <summary>Creates an entity with an explicit id (used by deserialization). Advances the id counter.</summary>
    public Entity CreateEntityWithId(int id, string name)
    {
        if (id <= 0)
        {
            id = _nextId;
        }
        if (_entities.Any(e => e.Id == id))
        {
            id = _nextId;
        }
        if (id >= _nextId)
        {
            _nextId = id + 1;
        }
        Entity entity = new(this, id, name);
        _entities.Add(entity);
        return entity;
    }

    /// <summary>Destroys an entity, all of its descendants and their components.</summary>
    public void DestroyEntity(Entity entity)
    {
        if (entity.Scene != this)
        {
            return;
        }
        // Copy children because DestroyEntity mutates the collection.
        Entity[] children = entity.Children.ToArray();
        foreach (Entity child in children)
        {
            DestroyEntity(child);
        }
        while (entity.Components.Count > 0)
        {
            entity.RemoveComponent(entity.Components[^1]);
        }
        entity.Parent?.RemoveChild(entity);
        _entities.Remove(entity);
        entity.Parent?.Transform.MarkWorldDirtyRecursive();
    }

    /// <summary>Destroys all entities.</summary>
    public void Clear()
    {
        _entities.Clear();
        _nextId = 1;
    }

    /// <summary>Finds the first entity with the given name (ordinal comparison), or null.</summary>
    public Entity? Find(string name)
    {
        for (int i = 0; i < _entities.Count; i++)
        {
            if (string.Equals(_entities[i].Name, name, StringComparison.Ordinal))
            {
                return _entities[i];
            }
        }
        return null;
    }

    /// <summary>Enumerates all entities with the given name.</summary>
    public IEnumerable<Entity> FindAll(string name) =>
        _entities.Where(e => string.Equals(e.Name, name, StringComparison.Ordinal));

    /// <summary>Finds an entity by id, or null.</summary>
    public Entity? FindById(int id)
    {
        for (int i = 0; i < _entities.Count; i++)
        {
            if (_entities[i].Id == id)
            {
                return _entities[i];
            }
        }
        return null;
    }

    /// <summary>Enumerates components of type <typeparamref name="T"/> on all entities.</summary>
    public IEnumerable<T> GetComponents<T>() where T : Component
    {
        foreach (Entity e in _entities)
        {
            foreach (Component c in e.Components)
            {
                if (c is T typed)
                {
                    yield return typed;
                }
            }
        }
    }
}
