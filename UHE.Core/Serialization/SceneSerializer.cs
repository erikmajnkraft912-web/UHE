using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using UHE.Core.Diagnostics;
using UHE.Core.Ecs;
using UHE.Core.Mathematics;

namespace UHE.Core.Serialization;

/// <summary>
/// Saves and loads scenes as human-readable JSON (<c>*.uhescene</c>).
/// Component lists use a "type" discriminator.
/// </summary>
public static class SceneSerializer
{
    private const int FormatVersion = 1;

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly JsonDocumentOptions ReadOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    /// <summary>Serializes a scene to a JSON string.</summary>
    public static string ToJson(Scene scene)
    {
        JsonObject root = new()
        {
            ["version"] = FormatVersion,
            ["name"] = scene.Name
        };
        JsonArray entities = new();
        foreach (Entity entity in scene.Entities)
        {
            JsonObject eo = new()
            {
                ["id"] = entity.Id,
                ["name"] = entity.Name,
                ["active"] = entity.Active
            };
            if (entity.Parent != null)
            {
                eo["parent"] = entity.Parent.Id;
            }
            eo["transform"] = new JsonObject
            {
                ["position"] = Vec3(entity.Transform.LocalPosition),
                ["rotation"] = Vec3(entity.Transform.LocalEulerDegrees),
                ["scale"] = Vec3(entity.Transform.LocalScale)
            };
            JsonArray components = new();
            foreach (Component component in entity.Components)
            {
                JsonObject? co = WriteComponent(component);
                if (co != null)
                {
                    components.Add(co);
                }
            }
            eo["components"] = components;
            entities.Add(eo);
        }
        root["entities"] = entities;
        return root.ToJsonString(WriteOptions);
    }

    /// <summary>Serializes a scene and writes it to disk (UTF-8, no BOM).</summary>
    public static void Save(Scene scene, string path)
    {
        string full = Path.GetFullPath(path);
        string? dir = Path.GetDirectoryName(full);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }
        File.WriteAllText(full, ToJson(scene), new UTF8Encoding(false));
    }

    /// <summary>Loads a scene from a JSON file.</summary>
    public static Scene Load(string path)
    {
        string json = File.ReadAllText(path);
        return FromJson(json, Path.GetFileNameWithoutExtension(path));
    }

    /// <summary>Deserializes a scene from a JSON string.</summary>
    public static Scene FromJson(string json, string defaultName = "Scene")
    {
        JsonNode? node;
        try
        {
            node = JsonNode.Parse(json, documentOptions: ReadOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Scene JSON is malformed: {ex.Message}", ex);
        }
        if (node is not JsonObject root)
        {
            throw new InvalidDataException("Scene JSON root must be an object.");
        }
        Scene scene = new() { Name = Str(root, "name", defaultName) };
        if (root["entities"] is not JsonArray entities)
        {
            return scene;
        }

        Dictionary<int, Entity> byId = new();
        List<(Entity Entity, JsonObject Json)> pending = new();
        foreach (JsonNode? item in entities)
        {
            if (item is not JsonObject eo)
            {
                continue;
            }
            int id = (int)Float(eo["id"], 0);
            string name = Str(eo, "name", "Entity");
            Entity entity = scene.CreateEntityWithId(id, name);
            entity.Active = Bool(eo, "active", true);
            byId[entity.Id] = entity;
            pending.Add((entity, eo));
        }

        foreach ((Entity entity, JsonObject eo) in pending)
        {
            if (eo["transform"] is JsonObject to)
            {
                entity.Transform.LocalPosition = Vec3(to, "position", Vector3.Zero);
                entity.Transform.LocalRotation = MathUtil.EulerToQuaternion(Vec3(to, "rotation", Vector3.Zero));
                entity.Transform.LocalScale = Vec3(to, "scale", Vector3.One);
            }
            if (eo["components"] is JsonArray components)
            {
                foreach (JsonNode? cn in components)
                {
                    if (cn is JsonObject co)
                    {
                        Component? component = ReadComponent(co);
                        if (component != null)
                        {
                            entity.AddComponent(component);
                        }
                    }
                }
            }
        }

        foreach ((Entity entity, JsonObject eo) in pending)
        {
            int parentId = (int)Float(eo["parent"], 0);
            if (parentId > 0 && byId.TryGetValue(parentId, out Entity? parent) && parent != entity)
            {
                try
                {
                    entity.SetParent(parent, keepWorldTransform: false);
                }
                catch (InvalidOperationException ex)
                {
                    UheLog.Warn("Scene", $"Cannot parent '{entity.Name}' to '{parent.Name}': {ex.Message}");
                }
            }
        }
        return scene;
    }

    // ---------------------------------------------------------------- components

    private static JsonObject? WriteComponent(Component component)
    {
        switch (component)
        {
            case MeshRendererComponent m:
                return new JsonObject
                {
                    ["type"] = "MeshRenderer",
                    ["mesh"] = m.Mesh,
                    ["visible"] = m.Visible,
                    ["castShadow"] = m.CastShadow,
                    ["useTint"] = m.UseTint,
                    ["tint"] = Vec4(m.Tint),
                    ["overrideMetallicRoughness"] = m.OverrideMetallicRoughness,
                    ["metallic"] = m.Metallic,
                    ["roughness"] = m.Roughness,
                    ["emissionBoost"] = m.EmissionBoost
                };
            case CameraComponent c:
                return new JsonObject
                {
                    ["type"] = "Camera",
                    ["fovYDegrees"] = c.FovYDegrees,
                    ["near"] = c.Near,
                    ["far"] = c.Far,
                    ["projection"] = c.Projection.ToString().ToLowerInvariant(),
                    ["orthoHeight"] = c.OrthoHeight,
                    ["primary"] = c.Primary
                };
            case LightComponent l:
                return new JsonObject
                {
                    ["type"] = "Light",
                    ["lightType"] = l.Type.ToString().ToLowerInvariant(),
                    ["color"] = Vec3(l.Color),
                    ["intensity"] = l.Intensity,
                    ["range"] = l.Range,
                    ["castShadows"] = l.CastShadows
                };
            case RigidBodyComponent rb:
                return new JsonObject
                {
                    ["type"] = "RigidBody",
                    ["shape"] = rb.Shape.ToString().ToLowerInvariant(),
                    ["radius"] = rb.Radius,
                    ["halfExtents"] = Vec3(rb.HalfExtents),
                    ["mass"] = rb.Mass,
                    ["restitution"] = rb.Restitution,
                    ["friction"] = rb.Friction,
                    ["isStatic"] = rb.IsStatic,
                    ["useGravity"] = rb.UseGravity
                };
            case AnimatorComponent a:
                return new JsonObject
                {
                    ["type"] = "Animator",
                    ["clip"] = a.Clip,
                    ["time"] = a.Time,
                    ["speed"] = a.Speed,
                    ["loop"] = a.Loop,
                    ["playing"] = a.Playing
                };
            case ScriptComponent s:
                return new JsonObject
                {
                    ["type"] = "Script",
                    ["script"] = s.Script
                };
            default:
                UheLog.Warn("Scene", $"Component type '{component.GetType().Name}' is not serializable and was skipped.");
                return null;
        }
    }

    private static Component? ReadComponent(JsonObject o)
    {
        string type = Str(o, "type", string.Empty);
        switch (type.ToLowerInvariant())
        {
            case "meshrenderer":
                return new MeshRendererComponent
                {
                    Mesh = Str(o, "mesh", string.Empty),
                    Visible = Bool(o, "visible", true),
                    CastShadow = Bool(o, "castShadow", true),
                    UseTint = Bool(o, "useTint", false),
                    Tint = Vec4(o, "tint", Vector4.One),
                    OverrideMetallicRoughness = Bool(o, "overrideMetallicRoughness", false),
                    Metallic = Float(o["metallic"], 0.1f),
                    Roughness = Float(o["roughness"], 0.6f),
                    EmissionBoost = Float(o["emissionBoost"], 0f)
                };
            case "camera":
                return new CameraComponent
                {
                    FovYDegrees = Float(o["fovYDegrees"], 60f),
                    Near = Float(o["near"], 0.1f),
                    Far = Float(o["far"], 400f),
                    Projection = ParseEnum(o["projection"], ProjectionMode.Perspective),
                    OrthoHeight = Float(o["orthoHeight"], 10f),
                    Primary = Bool(o, "primary", true)
                };
            case "light":
                return new LightComponent
                {
                    Type = ParseEnum(o["lightType"], LightType.Point),
                    Color = Color3(o, "color", Vector3.One),
                    Intensity = Float(o["intensity"], 1f),
                    Range = Float(o["range"], 12f),
                    CastShadows = Bool(o, "castShadows", false)
                };
            case "rigidbody":
                return new RigidBodyComponent
                {
                    Shape = ParseEnum(o["shape"], RigidBodyShape.Sphere),
                    Radius = Float(o["radius"], 0.5f),
                    HalfExtents = Vec3(o, "halfExtents", new Vector3(0.5f)),
                    Mass = Float(o["mass"], 1f),
                    Restitution = Float(o["restitution"], 0.45f),
                    Friction = Float(o["friction"], 0.25f),
                    IsStatic = Bool(o, "isStatic", false),
                    UseGravity = Bool(o, "useGravity", true)
                };
            case "animator":
                return new AnimatorComponent
                {
                    Clip = Str(o, "clip", string.Empty),
                    Time = Float(o["time"], 0f),
                    Speed = Float(o["speed"], 1f),
                    Loop = Bool(o, "loop", true),
                    Playing = Bool(o, "playing", true)
                };
            case "script":
                return new ScriptComponent { Script = Str(o, "script", string.Empty) };
            case "":
                UheLog.Warn("Scene", "Component without a 'type' field was skipped.");
                return null;
            default:
                UheLog.Warn("Scene", $"Unknown component type '{type}' was skipped.");
                return null;
        }
    }

    // ---------------------------------------------------------------- json helpers

    private static T ParseEnum<T>(JsonNode? node, T fallback) where T : struct, Enum
    {
        if (node == null)
        {
            return fallback;
        }
        string? s = node.GetValue<string>();
        return Enum.TryParse(s, ignoreCase: true, out T value) ? value : fallback;
    }

    private static JsonArray Vec3(Vector3 v) => new(v.X, v.Y, v.Z);
    private static JsonArray Vec4(Vector4 v) => new(v.X, v.Y, v.Z, v.W);

    private static float Float(JsonNode? node, float fallback)
    {
        if (node is JsonValue v)
        {
            if (v.TryGetValue<float>(out float f)) return f;
            if (v.TryGetValue<double>(out double d)) return (float)d;
            if (v.TryGetValue<int>(out int i)) return i;
            if (v.TryGetValue<long>(out long l)) return l;
            if (v.TryGetValue<string>(out string? s) &&
                float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
            {
                return parsed;
            }
        }
        return fallback;
    }

    private static bool Bool(JsonObject o, string name, bool fallback)
    {
        if (o.TryGetPropertyValue(name, out JsonNode? node) && node is JsonValue v)
        {
            if (v.TryGetValue<bool>(out bool b)) return b;
            if (v.TryGetValue<string>(out string? s) && bool.TryParse(s, out bool parsed)) return parsed;
        }
        return fallback;
    }

    private static string Str(JsonObject o, string name, string fallback)
    {
        if (o.TryGetPropertyValue(name, out JsonNode? node) && node is JsonValue v)
        {
            if (v.TryGetValue<string>(out string? s)) return s;
        }
        return fallback;
    }

    private static Vector3 Vec3(JsonObject o, string name, Vector3 fallback)
    {
        if (!o.TryGetPropertyValue(name, out JsonNode? node) || node is not JsonArray a || a.Count < 3)
        {
            return fallback;
        }
        return new Vector3(Float(a[0], fallback.X), Float(a[1], fallback.Y), Float(a[2], fallback.Z));
    }

    private static Vector4 Vec4(JsonObject o, string name, Vector4 fallback)
    {
        if (!o.TryGetPropertyValue(name, out JsonNode? node) || node is not JsonArray a || a.Count < 3)
        {
            return fallback;
        }
        return new Vector4(
            Float(a[0], fallback.X),
            Float(a[1], fallback.Y),
            Float(a[2], fallback.Z),
            a.Count > 3 ? Float(a[3], fallback.W) : fallback.W);
    }

    private static Vector3 Color3(JsonObject o, string name, Vector3 linearFallback)
    {
        if (!o.TryGetPropertyValue(name, out JsonNode? node))
        {
            return linearFallback;
        }
        if (node is JsonValue v && v.TryGetValue<string>(out string? hex))
        {
            try
            {
                Vector4 c = MathUtil.HexToLinear(hex);
                return new Vector3(c.X, c.Y, c.Z);
            }
            catch (FormatException)
            {
                return linearFallback;
            }
        }
        if (node is JsonArray a && a.Count >= 3)
        {
            return new Vector3(Float(a[0], linearFallback.X), Float(a[1], linearFallback.Y), Float(a[2], linearFallback.Z));
        }
        return linearFallback;
    }
}
