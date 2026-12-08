namespace TALXIS.Platform.Metadata;

/// <summary>
/// Identifies one component: its type's name and its key among the components of that type. Both compare ignoring
/// case, and a key that is a GUID compares equal however it is written (<c>{ABC…}</c> and <c>abc…</c>).
/// </summary>
public sealed class ComponentIdentity : IEquatable<ComponentIdentity>
{
    /// <summary>Creates an identity.</summary>
    /// <param name="typeName">The component type's <see cref="SolutionComponentType.Name"/>.</param>
    /// <param name="key">The component's key.</param>
    public ComponentIdentity(string typeName, string key)
    {
        if (string.IsNullOrWhiteSpace(typeName)) throw new ArgumentException("The component type name is required.", nameof(typeName));
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("The component key is required.", nameof(key));

        TypeName = typeName;
        Key = NormalizeKey(key);
    }

    /// <summary>The component type's name.</summary>
    public string TypeName { get; }

    /// <summary>The component's key, with a GUID written in its canonical form.</summary>
    public string Key { get; }

    /// <summary>
    /// Writes a key the way identities compare it: trimmed, and a GUID in lower case without braces.
    /// </summary>
    public static string NormalizeKey(string key)
    {
        if (key == null) throw new ArgumentNullException(nameof(key));
        var trimmed = key.Trim();
        return Guid.TryParse(trimmed, out var guid) ? guid.ToString("D") : trimmed;
    }

    /// <summary>Whether two keys name the same component of one type.</summary>
    public static bool KeysEqual(string? left, string? right) =>
        left == null || right == null
            ? left == right
            : string.Equals(NormalizeKey(left), NormalizeKey(right), StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc/>
    public bool Equals(ComponentIdentity? other) =>
        other != null
        && string.Equals(TypeName, other.TypeName, StringComparison.OrdinalIgnoreCase)
        && string.Equals(Key, other.Key, StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as ComponentIdentity);

    /// <inheritdoc/>
    public override int GetHashCode() =>
        unchecked(StringComparer.OrdinalIgnoreCase.GetHashCode(TypeName) * 397 ^ StringComparer.OrdinalIgnoreCase.GetHashCode(Key));

    /// <inheritdoc/>
    public override string ToString() => TypeName + ":" + Key;
}
