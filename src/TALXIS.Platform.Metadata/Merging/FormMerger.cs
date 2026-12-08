namespace TALXIS.Platform.Metadata.Merging;

using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Solutions;

/// <summary>
/// Merges form layers using the tree merge engine.
/// Each layer provides a MergeableNode tree representing its form content.
/// Base layer is the full form; subsequent layers contain only diffs with MergeActions.
/// </summary>
public sealed class FormMerger : IComponentMerger
{
    public SolutionComponentType ComponentType => SolutionComponentTypes.SystemForm;

    public MetadataBase? Merge(IReadOnlyList<ComponentLayer> layers)
    {
        if (!LayerBodies.TryMerge<FormMetadata>(layers, form => form.Body, out var baseForm, out var topForm, out var current))
            return null;

        // Build result form from the base metadata with merged body
        var result = new FormMetadata
        {
            FormId = baseForm.FormId,
            FormType = baseForm.FormType,
            IntroducedVersion = baseForm.IntroducedVersion,
            FormPresentation = baseForm.FormPresentation,
            FormActivationState = baseForm.FormActivationState,
            IsCustomizable = baseForm.IsCustomizable,
            CanBeDeleted = baseForm.CanBeDeleted,
            EntityLogicalName = baseForm.EntityLogicalName,
            Body = current
        };

        // Copy labels from base
        foreach (var kvp in baseForm.DisplayName.LocalizedLabels)
            result.DisplayName[kvp.Key] = kvp.Value;
        foreach (var kvp in baseForm.Description.LocalizedLabels)
            result.Description[kvp.Key] = kvp.Value;

        // Apply top-wins for scalar properties from topmost layer
        if (!ReferenceEquals(topForm, baseForm))
        {
            result.FormType = topForm.FormType ?? result.FormType;
            result.IsCustomizable = topForm.IsCustomizable;
            result.CanBeDeleted = topForm.CanBeDeleted;
            result.FormPresentation = topForm.FormPresentation ?? result.FormPresentation;
            result.FormActivationState = topForm.FormActivationState ?? result.FormActivationState;
            result.IntroducedVersion = topForm.IntroducedVersion ?? result.IntroducedVersion;
            result.EntityLogicalName = topForm.EntityLogicalName ?? result.EntityLogicalName;
            // Labels: take from top layer if non-empty
            if (topForm.DisplayName.LocalizedLabels.Count > 0)
                result.DisplayName = topForm.DisplayName;
            if (topForm.Description.LocalizedLabels.Count > 0)
                result.Description = topForm.Description;
        }

        return result;
    }
}
