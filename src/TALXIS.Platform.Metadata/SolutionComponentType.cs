namespace TALXIS.Platform.Metadata;

/// <summary>
/// A kind of solution component, such as a table or a form, identified by its name. Code written against this type works
/// for every component type: built-in or declared, with or without a model class of its own, on any runtime. The
/// workspace, rules and summaries reach components through it instead of a member per type.
/// </summary>
public abstract class SolutionComponentType
{
    private protected SolutionComponentType(string name, SolutionComponentType? parent)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A component type needs a name.", nameof(name));
        Name = name;
        Parent = parent;
    }

    /// <summary>The type's name, unique within a <see cref="SolutionComponentTypeRegistry"/>, compared ignoring case.</summary>
    public string Name { get; }

    /// <summary>
    /// The type this one belongs to, such as the table a form is for. Removing a component removes the components that
    /// belong to it.
    /// </summary>
    public SolutionComponentType? Parent { get; }

    /// <summary>The class that holds a component of this type.</summary>
    public abstract Type ModelType { get; }

    /// <summary>The key that identifies <paramref name="component"/> among the components of this type.</summary>
    /// <exception cref="ArgumentException">The component is not of <see cref="ModelType"/>.</exception>
    public abstract string? GetKey(MetadataBase component);

    /// <summary>The key of the <see cref="Parent"/> component <paramref name="component"/> belongs to, if any.</summary>
    /// <exception cref="ArgumentException">The component is not of <see cref="ModelType"/>.</exception>
    public abstract string? GetParentKey(MetadataBase component);

    /// <summary>The identity of <paramref name="component"/>, or <see langword="null"/> when it has no key yet.</summary>
    public ComponentIdentity? GetIdentity(MetadataBase component)
    {
        var key = GetKey(component);
        return string.IsNullOrWhiteSpace(key) ? null : new ComponentIdentity(Name, key!);
    }

    /// <inheritdoc/>
    public override string ToString() => Name;
}

/// <summary>A component type whose components are held as <typeparamref name="T"/>.</summary>
/// <typeparam name="T">The component's model class.</typeparam>
public sealed class SolutionComponentType<T> : SolutionComponentType where T : MetadataBase
{
    private readonly Func<T, string?> _key;
    private readonly Func<T, string?>? _parentKey;

    /// <summary>Creates a component type.</summary>
    /// <param name="name">The type's name.</param>
    /// <param name="key">Reads the key that identifies a component among the components of this type.</param>
    /// <param name="parent">The type this one belongs to, if any.</param>
    /// <param name="parentKey">Reads the key of the parent component; required with <paramref name="parent"/>.</param>
    public SolutionComponentType(string name, Func<T, string?> key, SolutionComponentType? parent = null, Func<T, string?>? parentKey = null)
        : base(name, parent)
    {
        _key = key ?? throw new ArgumentNullException(nameof(key));
        if ((parent == null) != (parentKey == null))
            throw new ArgumentException("A parent type and the parent key go together.", nameof(parentKey));
        _parentKey = parentKey;
    }

    /// <inheritdoc/>
    public override Type ModelType => typeof(T);

    /// <summary>The key that identifies <paramref name="component"/> among the components of this type.</summary>
    public string? GetKey(T component) => _key(component ?? throw new ArgumentNullException(nameof(component)));

    /// <summary>The key of the <see cref="SolutionComponentType.Parent"/> component, if any.</summary>
    public string? GetParentKey(T component) =>
        _parentKey?.Invoke(component ?? throw new ArgumentNullException(nameof(component)));

    /// <inheritdoc/>
    public override string? GetKey(MetadataBase component) => GetKey(Cast(component));

    /// <inheritdoc/>
    public override string? GetParentKey(MetadataBase component) => GetParentKey(Cast(component));

    internal T Cast(MetadataBase component) => component as T
        ?? throw new ArgumentException($"A {Name} component is a {typeof(T).Name}, not a {component?.GetType().Name ?? "null"}.", nameof(component));
}
