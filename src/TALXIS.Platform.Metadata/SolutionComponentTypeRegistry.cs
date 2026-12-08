namespace TALXIS.Platform.Metadata;

/// <summary>
/// The component types one workspace knows: the built-in types, the types its metadata declares, and the types
/// extensions add. Each workspace has its own.
/// </summary>
public sealed class SolutionComponentTypeRegistry
{
    private readonly List<SolutionComponentType> _types = new();
    private readonly Dictionary<string, SolutionComponentType> _byName = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Creates a registry holding <see cref="SolutionComponentTypes.BuiltIn"/>.</summary>
    public SolutionComponentTypeRegistry()
    {
        foreach (var type in SolutionComponentTypes.BuiltIn)
            Register(type);
    }

    /// <summary>The registered types, in the order they were registered; a parent comes before its children.</summary>
    public IReadOnlyList<SolutionComponentType> All => _types;

    /// <summary>Registers a component type.</summary>
    /// <exception cref="InvalidOperationException">
    /// A type with the same name is registered, or the type's parent is not.
    /// </exception>
    public void Register(SolutionComponentType type)
    {
        if (type == null) throw new ArgumentNullException(nameof(type));
        if (_byName.ContainsKey(type.Name))
            throw new InvalidOperationException($"A component type named '{type.Name}' is already registered.");
        if (type.Parent != null && !ReferenceEquals(Find(type.Parent.Name), type.Parent))
            throw new InvalidOperationException($"The parent type '{type.Parent.Name}' of '{type.Name}' must be registered first.");

        _types.Add(type);
        _byName.Add(type.Name, type);
    }

    /// <summary>Finds a type by name, ignoring case.</summary>
    public SolutionComponentType? Find(string name) =>
        name != null && _byName.TryGetValue(name, out var type) ? type : null;

    /// <summary>Whether <paramref name="type"/> itself is registered here.</summary>
    public bool Contains(SolutionComponentType type) =>
        type != null && _byName.TryGetValue(type.Name, out var registered) && ReferenceEquals(registered, type);

    /// <summary>The registered types that belong to <paramref name="parent"/>.</summary>
    public IEnumerable<SolutionComponentType> ChildrenOf(SolutionComponentType parent) =>
        _types.Where(type => ReferenceEquals(type.Parent, parent));
}
