namespace UHE.Core.Assets;

/// <summary>File-system based asset provider rooted at the content directory.</summary>
public sealed class AssetManager
{
    private static readonly char[] Separators = { '\\', '/' };

    /// <summary>Absolute path of the content root.</summary>
    public string RootPath { get; }

    /// <summary>Creates a provider for the given content root.</summary>
    public AssetManager(string rootPath)
    {
        RootPath = Path.GetFullPath(rootPath);
    }

    /// <summary>Normalizes an asset key to forward slashes without a leading slash.</summary>
    public static string NormalizeKey(string key) => key.Replace('\\', '/').TrimStart('/');

    /// <summary>Resolves an asset key (relative to the content root) or absolute path to a full file system path.</summary>
    public string ResolvePath(string relativeOrAbsolute)
    {
        if (string.IsNullOrWhiteSpace(relativeOrAbsolute))
        {
            return RootPath;
        }
        if (Path.IsPathRooted(relativeOrAbsolute))
        {
            return Path.GetFullPath(relativeOrAbsolute);
        }
        string relative = NormalizeKey(relativeOrAbsolute).Replace('/', Path.DirectorySeparatorChar);
        return Path.GetFullPath(Path.Combine(RootPath, relative));
    }

    /// <summary>Returns the asset key (relative path with forward slashes) for a full path.</summary>
    public string GetRelativeKey(string fullPath) => NormalizeKey(Path.GetRelativePath(RootPath, fullPath));

    /// <summary>Checks whether an asset exists.</summary>
    public bool Exists(string key) => File.Exists(ResolvePath(key));

    /// <summary>Reads all bytes of an asset or throws <see cref="FileNotFoundException"/>.</summary>
    public byte[] ReadAllBytes(string key)
    {
        string full = ResolvePath(key);
        if (!File.Exists(full))
        {
            throw new FileNotFoundException($"Asset '{key}' was not found under '{RootPath}'.", full);
        }
        return File.ReadAllBytes(full);
    }

    /// <summary>Tries to read all bytes of an asset.</summary>
    public bool TryReadAllBytes(string key, out byte[] bytes)
    {
        string full = ResolvePath(key);
        if (!File.Exists(full))
        {
            bytes = Array.Empty<byte>();
            return false;
        }
        bytes = File.ReadAllBytes(full);
        return true;
    }

    /// <summary>Reads a UTF-8 text asset.</summary>
    public string ReadAllText(string key)
    {
        string full = ResolvePath(key);
        if (!File.Exists(full))
        {
            throw new FileNotFoundException($"Asset '{key}' was not found under '{RootPath}'.", full);
        }
        return File.ReadAllText(full);
    }

    /// <summary>Tries to read a UTF-8 text asset.</summary>
    public bool TryReadAllText(string key, out string text)
    {
        string full = ResolvePath(key);
        if (!File.Exists(full))
        {
            text = string.Empty;
            return false;
        }
        text = File.ReadAllText(full);
        return true;
    }

    /// <summary>Enumerates files under a directory (relative to the content root), returning normalized asset keys.</summary>
    public IEnumerable<string> EnumerateFiles(string relativeDir = "", string searchPattern = "*", bool recursive = true)
    {
        string dir = ResolvePath(relativeDir);
        if (!Directory.Exists(dir))
        {
            return Array.Empty<string>();
        }
        SearchOption option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        return Directory.EnumerateFiles(dir, searchPattern, option)
            .Select(GetRelativeKey)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
