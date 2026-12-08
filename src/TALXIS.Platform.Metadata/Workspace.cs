using TALXIS.Platform.Metadata.Solutions;

namespace TALXIS.Platform.Metadata;

/// <summary>
/// The metadata of one or more solutions: their manifests, their components by type, and their layers. A format's
/// reader fills it; rules, writers and tools read it through <see cref="SolutionComponentType"/>s.
/// </summary>
public sealed class Workspace
{
    private readonly List<Solution> _solutions = new();
    private readonly List<SolutionComponentMembership> _memberships = new();
    private readonly List<ComponentSourceSnapshot> _snapshots = new();
    private readonly Dictionary<SolutionComponentType, List<MetadataBase>> _components = new();
    private readonly List<Diagnostic> _diagnostics = new();

    /// <summary>Creates an empty workspace.</summary>
    /// <param name="rootPath">Where the workspace was loaded from, such as a solution folder.</param>
    /// <param name="types">The component types it can hold; a new <see cref="SolutionComponentTypeRegistry"/> when omitted.</param>
    public Workspace(string rootPath, SolutionComponentTypeRegistry? types = null)
    {
        RootPath = rootPath ?? throw new ArgumentNullException(nameof(rootPath));
        Types = types ?? new SolutionComponentTypeRegistry();
    }

    /// <summary>Where the workspace was loaded from.</summary>
    public string RootPath { get; }

    /// <summary>The component types this workspace can hold.</summary>
    public SolutionComponentTypeRegistry Types { get; }

    /// <summary>The loaded solution manifests.</summary>
    public IReadOnlyList<Solution> Solutions => _solutions;

    /// <summary>Which solution each root component belongs to, separate from the component layers.</summary>
    public IReadOnlyList<SolutionComponentMembership> SolutionComponentMemberships => _memberships;

    /// <summary>The components each loaded solution holds, as that solution holds them.</summary>
    public IReadOnlyList<ComponentSourceSnapshot> ComponentSourceSnapshots => _snapshots;

    /// <summary>The component layers of the loaded solutions.</summary>
    public SolutionLayerManager Layers { get; } = new();

    /// <summary>
    /// Problems found while reading the workspace, such as files that cannot be parsed and component rules that the
    /// reader checks. A component with a problem is still loaded when it can be; a file that cannot be read is skipped.
    /// </summary>
    public IReadOnlyList<Diagnostic> Diagnostics => _diagnostics;

    internal ICollection<Diagnostic> DiagnosticSink => _diagnostics;

    internal void CopyDiagnosticsFrom(Workspace source) => _diagnostics.AddRange(source.Diagnostics);

    /// <summary>Adds a solution manifest.</summary>
    /// <exception cref="InvalidOperationException">A solution with the same unique name is loaded.</exception>
    public void AddSolution(Solution solution)
    {
        if (solution == null) throw new ArgumentNullException(nameof(solution));
        if (FindSolution(solution.UniqueName) != null)
            throw new InvalidOperationException($"A solution with unique name '{solution.UniqueName}' already exists in the workspace.");
        _solutions.Add(solution);
    }

    /// <summary>Finds a solution by unique name, ignoring case.</summary>
    public Solution? FindSolution(string uniqueName) =>
        _solutions.FirstOrDefault(s => string.Equals(s.UniqueName, uniqueName, StringComparison.OrdinalIgnoreCase));

    /// <summary>Removes a solution with its memberships, snapshots and layers.</summary>
    public bool RemoveSolution(string uniqueName)
    {
        var solution = FindSolution(uniqueName);
        if (solution == null) return false;

        _solutions.Remove(solution);
        _memberships.RemoveAll(m => string.Equals(m.SolutionUniqueName, uniqueName, StringComparison.OrdinalIgnoreCase));
        _snapshots.RemoveAll(s => string.Equals(s.SourceSolutionUniqueName, uniqueName, StringComparison.OrdinalIgnoreCase));
        Layers.RemoveSolutionLayers(uniqueName);
        return true;
    }

    /// <summary>Adds a solution membership row.</summary>
    public void AddSolutionComponentMembership(SolutionComponentMembership membership) =>
        _memberships.Add(membership ?? throw new ArgumentNullException(nameof(membership)));

    /// <summary>Adds a solution's copy of a component.</summary>
    public void AddComponentSourceSnapshot(ComponentSourceSnapshot snapshot) =>
        _snapshots.Add(snapshot ?? throw new ArgumentNullException(nameof(snapshot)));

    /// <summary>
    /// Records what <paramref name="solution"/> holds: a membership per root component, a snapshot per component, and
    /// its layer (managed) or its share of the Active layer (unmanaged).
    /// </summary>
    /// <param name="solution">The solution.</param>
    /// <param name="importOrder">Where the solution comes in the import order.</param>
    /// <param name="sourceRootPath">The solution's source folder, if any.</param>
    /// <param name="components">The solution's components.</param>
    public void RegisterSolutionSource(Solution solution, int importOrder, string? sourceRootPath, IEnumerable<LayerComponentDescriptor> components)
    {
        if (solution == null) throw new ArgumentNullException(nameof(solution));
        if (components == null) throw new ArgumentNullException(nameof(components));

        var componentList = components.ToArray();

        foreach (var rootComponent in solution.RootComponents)
        {
            var key = rootComponent.Id?.ToString("D") ?? rootComponent.SchemaName;
            if (string.IsNullOrWhiteSpace(key)) continue;

            AddSolutionComponentMembership(new SolutionComponentMembership
            {
                SolutionUniqueName = solution.UniqueName,
                Identity = new ComponentIdentity(rootComponent.Type.ToString(), key!),
                SourceRootPath = sourceRootPath,
            });
        }

        foreach (var component in componentList)
        {
            AddComponentSourceSnapshot(new ComponentSourceSnapshot
            {
                SourceSolutionUniqueName = solution.UniqueName,
                Identity = component.Identity,
                Metadata = component.Metadata,
                SourceRootPath = sourceRootPath,
                SourceOrder = importOrder,
                IsManaged = solution.IsManaged
            });
        }

        if (solution.IsManaged)
            Layers.ImportManagedLayer(solution, importOrder, componentList, sourceRootPath);
        else
            Layers.ImportActiveLayerSnapshot(solution, importOrder, componentList, sourceRootPath);
    }

    /// <summary>The components of <paramref name="type"/>, in the order they were added.</summary>
    public IReadOnlyList<T> GetComponents<T>(SolutionComponentType<T> type) where T : MetadataBase =>
        _components.TryGetValue(type ?? throw new ArgumentNullException(nameof(type)), out var items)
            ? new CastList<T>(items)
            : Array.Empty<T>();

    /// <summary>The components of <paramref name="type"/>, in the order they were added.</summary>
    public IReadOnlyList<MetadataBase> GetComponents(SolutionComponentType type) =>
        _components.TryGetValue(type ?? throw new ArgumentNullException(nameof(type)), out var items)
            ? items
            : Array.Empty<MetadataBase>();

    /// <summary>Finds the component of <paramref name="type"/> with <paramref name="key"/>.</summary>
    public T? Find<T>(SolutionComponentType<T> type, string key) where T : MetadataBase =>
        (T?)Find((SolutionComponentType)type, key);

    /// <summary>Finds the component of <paramref name="type"/> with <paramref name="key"/>.</summary>
    public MetadataBase? Find(SolutionComponentType type, string key)
    {
        if (type == null) throw new ArgumentNullException(nameof(type));
        if (!_components.TryGetValue(type, out var items)) return null;
        var index = IndexOf(type, items, key);
        return index < 0 ? null : items[index];
    }

    /// <summary>Adds a component.</summary>
    /// <exception cref="InvalidOperationException">
    /// The type is not registered in <see cref="Types"/>, the component has no key, or one with the same key exists.
    /// </exception>
    public void Add<T>(SolutionComponentType<T> type, T component) where T : MetadataBase =>
        Add((SolutionComponentType)type, component);

    /// <summary>Adds a component.</summary>
    /// <exception cref="ArgumentException">The component is not of the type's model class.</exception>
    /// <exception cref="InvalidOperationException">
    /// The type is not registered in <see cref="Types"/>, the component has no key, or one with the same key exists.
    /// </exception>
    public void Add(SolutionComponentType type, MetadataBase component)
    {
        if (type == null) throw new ArgumentNullException(nameof(type));
        if (component == null) throw new ArgumentNullException(nameof(component));
        if (!Types.Contains(type))
            throw new InvalidOperationException($"The component type '{type.Name}' is not registered in this workspace.");

        var key = type.GetKey(component);
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException($"A {type.Name} must have a key before it can be added to the workspace.");

        if (!_components.TryGetValue(type, out var items))
            _components[type] = items = new List<MetadataBase>();
        if (IndexOf(type, items, key!) >= 0)
            throw new InvalidOperationException($"A {type.Name} with key '{key}' already exists in the workspace.");

        items.Add(component);
    }

    /// <summary>
    /// Removes the component of <paramref name="type"/> with <paramref name="key"/>, and the components that belong
    /// to it, such as a table's forms.
    /// </summary>
    /// <returns>Whether the component was found.</returns>
    public bool Remove(SolutionComponentType type, string key)
    {
        if (type == null) throw new ArgumentNullException(nameof(type));
        if (!_components.TryGetValue(type, out var items)) return false;

        var index = IndexOf(type, items, key);
        if (index < 0) return false;
        items.RemoveAt(index);

        foreach (var child in Types.ChildrenOf(type))
        {
            foreach (var component in GetComponents(child).Where(c => ComponentIdentity.KeysEqual(child.GetParentKey(c), key)).ToArray())
                Remove(child, child.GetKey(component)!);
        }

        return true;
    }

    /// <summary>Every component with its type, type by type in registration order.</summary>
    public IEnumerable<LayerComponentDescriptor> EnumerateLayerComponents() =>
        from type in Types.All
        from component in GetComponents(type)
        select new LayerComponentDescriptor(type.GetIdentity(component)!, component);

    internal void MergeComponentsFrom(Workspace source, bool preferSource)
    {
        foreach (var type in source.Types.All)
        {
            var target = Types.Find(type.Name);
            if (target == null)
            {
                Types.Register(type);
                target = type;
            }

            foreach (var component in source.GetComponents(type))
            {
                if (!_components.TryGetValue(target, out var items))
                    _components[target] = items = new List<MetadataBase>();

                var index = IndexOf(target, items, target.GetKey(component)!);
                if (index < 0) items.Add(component);
                else if (preferSource) items[index] = component;
            }
        }
    }

    private static int IndexOf(SolutionComponentType type, List<MetadataBase> items, string key) =>
        items.FindIndex(item => ComponentIdentity.KeysEqual(type.GetKey(item), key));

    private sealed class CastList<T> : IReadOnlyList<T> where T : MetadataBase
    {
        private readonly List<MetadataBase> _items;

        public CastList(List<MetadataBase> items) => _items = items;

        public T this[int index] => (T)_items[index];

        public int Count => _items.Count;

        public IEnumerator<T> GetEnumerator() => _items.Cast<T>().GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
