using System.Numerics;
using UHE.Core.Mathematics;

namespace UHE.Core.Assets;

/// <summary>Evaluates animation clips against a model pose and computes world matrices.</summary>
public static class AnimationEvaluator
{
    /// <summary>Copies the rest pose (node local TRS) into the supplied pose arrays.</summary>
    public static void ResetPose(ModelAsset model, Vector3[] translations, Quaternion[] rotations, Vector3[] scales)
    {
        int n = model.Nodes.Count;
        for (int i = 0; i < n; i++)
        {
            ModelNode node = model.Nodes[i];
            translations[i] = node.Translation;
            rotations[i] = node.Rotation;
            scales[i] = node.Scale;
        }
    }

    /// <summary>Resolves clip time according to loop mode.</summary>
    public static float ResolveTime(AnimationClipData clip, float time, bool loop)
    {
        float duration = clip.Duration;
        if (duration <= 0f)
        {
            return 0f;
        }
        if (loop)
        {
            float t = time % duration;
            return t < 0f ? t + duration : t;
        }
        return Math.Clamp(time, 0f, duration);
    }

    /// <summary>Samples <paramref name="clip"/> at <paramref name="time"/> and writes animated values into the pose arrays.</summary>
    public static void SamplePose(ModelAsset model, AnimationClipData clip, float time, bool loop,
        Vector3[] translations, Quaternion[] rotations, Vector3[] scales)
    {
        float t = ResolveTime(clip, time, loop);
        foreach (AnimationChannelData channel in clip.Channels)
        {
            int node = channel.Node;
            if (node < 0 || node >= model.Nodes.Count || channel.Times.Length == 0)
            {
                continue;
            }
            switch (channel.Path)
            {
                case AnimationPath.Translation:
                    if (translations.Length > node) translations[node] = EvaluateVector3(channel, t);
                    break;
                case AnimationPath.Scale:
                    if (scales.Length > node) scales[node] = EvaluateVector3(channel, t);
                    break;
                case AnimationPath.Rotation:
                    if (rotations.Length > node) rotations[node] = EvaluateQuaternion(channel, t);
                    break;
            }
        }
    }

    /// <summary>Computes world matrices for every node from local TRS pose arrays.</summary>
    public static void ComputeWorldMatrices(ModelAsset model, Vector3[] translations, Quaternion[] rotations, Vector3[] scales, Matrix4x4[] world)
    {
        int n = model.Nodes.Count;
        for (int i = 0; i < n; i++)
        {
            world[i] = default;
        }
        bool[] visited = new bool[n];
        // Nodes are usually parent-first, but handle arbitrary ordering by walking the hierarchy from roots.
        Stack<int> stack = new();
        foreach (int root in model.Roots)
        {
            if (root < 0 || root >= n)
            {
                continue;
            }
            world[root] = MathUtil.ComposeTRS(translations[root], rotations[root], scales[root]);
            visited[root] = true;
            stack.Push(root);
            while (stack.Count > 0)
            {
                int cur = stack.Pop();
                ModelNode node = model.Nodes[cur];
                foreach (int child in node.Children)
                {
                    if (child < 0 || child >= n || visited[child])
                    {
                        continue;
                    }
                    Matrix4x4 local = MathUtil.ComposeTRS(translations[child], rotations[child], scales[child]);
                    world[child] = local * world[cur];
                    visited[child] = true;
                    stack.Push(child);
                }
            }
        }
        for (int i = 0; i < n; i++)
        {
            if (!visited[i])
            {
                world[i] = MathUtil.ComposeTRS(translations[i], rotations[i], scales[i]);
            }
        }
    }

    /// <summary>Computes skinning matrices (inverse bind * joint world) for a skin.</summary>
    public static void ComputeSkinMatrices(ModelAsset model, SkinData skin, Matrix4x4[] nodeWorld, Matrix4x4[] skinMatrices)
    {
        int count = Math.Min(skin.Joints.Length, skinMatrices.Length);
        for (int j = 0; j < count; j++)
        {
            int jointNode = skin.Joints[j];
            Matrix4x4 jointWorld = jointNode >= 0 && jointNode < nodeWorld.Length ? nodeWorld[jointNode] : Matrix4x4.Identity;
            Matrix4x4 ibm = j < skin.InverseBindMatrices.Length ? skin.InverseBindMatrices[j] : Matrix4x4.Identity;
            skinMatrices[j] = ibm * jointWorld;
        }
    }

    private static int FindKey(float[] times, float t)
    {
        int lo = 0, hi = times.Length - 1;
        if (t <= times[0])
        {
            return 0;
        }
        if (t >= times[hi])
        {
            return hi;
        }
        while (hi - lo > 1)
        {
            int mid = (lo + hi) >> 1;
            if (times[mid] <= t) lo = mid;
            else hi = mid;
        }
        return lo;
    }

    private static Vector3 EvaluateVector3(AnimationChannelData channel, float t)
    {
        float[] times = channel.Times;
        float[] values = channel.Values;
        int stride = 3;
        if (values.Length < times.Length * stride)
        {
            return Vector3.Zero;
        }
        int i0 = FindKey(times, t);
        int i1 = i0;
        float alpha = 0f;
        if (channel.Interpolation == AnimationInterpolation.Linear && i0 < times.Length - 1)
        {
            float t0 = times[i0], t1 = times[i0 + 1];
            if (t1 > t0)
            {
                alpha = Math.Clamp((t - t0) / (t1 - t0), 0f, 1f);
                i1 = i0 + 1;
            }
        }
        Vector3 a = new(values[i0 * stride], values[i0 * stride + 1], values[i0 * stride + 2]);
        if (i1 == i0 || alpha <= 0f)
        {
            return a;
        }
        Vector3 b = new(values[i1 * stride], values[i1 * stride + 1], values[i1 * stride + 2]);
        return Vector3.Lerp(a, b, alpha);
    }

    private static Quaternion EvaluateQuaternion(AnimationChannelData channel, float t)
    {
        float[] times = channel.Times;
        float[] values = channel.Values;
        const int stride = 4;
        if (values.Length < times.Length * stride)
        {
            return Quaternion.Identity;
        }
        int i0 = FindKey(times, t);
        int i1 = i0;
        float alpha = 0f;
        if (channel.Interpolation == AnimationInterpolation.Linear && i0 < times.Length - 1)
        {
            float t0 = times[i0], t1 = times[i0 + 1];
            if (t1 > t0)
            {
                alpha = Math.Clamp((t - t0) / (t1 - t0), 0f, 1f);
                i1 = i0 + 1;
            }
        }
        Quaternion a = new(values[i0 * stride], values[i0 * stride + 1], values[i0 * stride + 2], values[i0 * stride + 3]);
        if (i1 == i0 || alpha <= 0f)
        {
            return Quaternion.Normalize(a);
        }
        Quaternion b = new(values[i1 * stride], values[i1 * stride + 1], values[i1 * stride + 2], values[i1 * stride + 3]);
        return MathUtil.Slerp(Quaternion.Normalize(a), Quaternion.Normalize(b), alpha);
    }
}
