using System.Numerics;

namespace UHE.Core.Services;

/// <summary>Cutscene playback service exposed to scripts and runtime systems.</summary>
public interface ICutsceneService
{
    /// <summary>True while a cutscene is loaded in the player (playing or paused).</summary>
    bool IsPlaying { get; }

    /// <summary>Name of the currently loaded cutscene or null.</summary>
    string? CurrentCutscene { get; }

    /// <summary>Raised when a cutscene finishes or is stopped. The argument is the cutscene name.</summary>
    event Action<string>? Finished;

    /// <summary>Starts a cutscene without waiting for it to finish. Unknown names are reported as errors.</summary>
    void Play(string name);

    /// <summary>Stops the active cutscene immediately.</summary>
    void Stop();

    /// <summary>Starts a cutscene and returns a task that completes when it finishes (or immediately on an unknown name).</summary>
    Task PlayAndWaitAsync(string name);
}

/// <summary>Physics service exposed to scripts.</summary>
public interface IPhysicsService
{
    /// <summary>"GPU (ComputeSharp/D3D12)" or "CPU (fallback)".</summary>
    string BackendName { get; }

    /// <summary>Number of simulated dynamic bodies.</summary>
    int BodyCount { get; }

    /// <summary>Adds an impulse (kg*m/s) to a dynamic body found by entity name. Returns false when not found.</summary>
    bool ApplyImpulse(string entityName, Vector3 impulse);

    /// <summary>Replaces the linear velocity of a dynamic body found by entity name. Returns false when not found.</summary>
    bool SetVelocity(string entityName, Vector3 velocity);

    /// <summary>Applies a radial impulse to all dynamic bodies within <paramref name="radius"/>. Returns the number of affected bodies.</summary>
    int Explode(Vector3 center, float radius, float strength);
}

/// <summary>Camera service exposed to scripts.</summary>
public interface ICameraService
{
    /// <summary>Entity of the active camera or null.</summary>
    Ecs.Entity? ActiveCamera { get; }

    /// <summary>Starts a procedural camera shake.</summary>
    void Shake(float intensity, float duration);
}

/// <summary>Minimal sound service used by cutscene event tracks.</summary>
public interface ISoundService
{
    /// <summary>Plays a named sound effect (procedurally synthesized by the runtime).</summary>
    void Play(string name);
}
