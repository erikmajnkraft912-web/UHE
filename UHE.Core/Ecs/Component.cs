namespace UHE.Core.Ecs;

/// <summary>Base class for all components that can be attached to an <see cref="Entity"/>.</summary>
public abstract class Component
{
    /// <summary>Owning entity (set when the component is added to an entity).</summary>
    public Entity Entity { get; private set; } = null!;

    /// <summary>Whether the component participates in simulation/rendering.</summary>
    public bool Enabled { get; set; } = true;

    internal void Attach(Entity entity)
    {
        Entity = entity;
        OnAttach();
    }

    internal void Detach()
    {
        OnDetach();
        Entity = null!;
    }

    /// <summary>Called when the component is added to an entity.</summary>
    protected internal virtual void OnAttach() { }

    /// <summary>Called when the component is removed from an entity.</summary>
    protected internal virtual void OnDetach() { }
}
