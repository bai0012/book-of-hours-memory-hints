using System.Collections;
using System.Collections.Generic;
using SecretHistories.Events;
using SecretHistories.UI;
using SecretHistories.UI.Aspects;
using SecretHistories.Entities;
using TMPro;
using UnityEngine;

namespace BookMemoryHints;

/// <summary>Lifetime follows the native details window, including cloned windows.</summary>
public sealed class WindowAnnotations : MonoBehaviour
{
    private Plugin? plugin;
    private AureateMasterDetailWindow? window;
    private AureateAspectsDisplay? display;
    private ElementStack? selected;
    private Coroutine? pendingRefresh;
    private readonly List<AureateElementFrame> added = new List<AureateElementFrame>();
    private MemoryAspectRow? previewRow;

    internal void Populate(Plugin owner, AureateMasterDetailWindow target, ElementStack stack)
    {
        plugin = owner;
        window = target;
        display = (AureateAspectsDisplay)UiBindings.PresentDisplay.GetValue(target);
        selected = stack;
        owner.Windows.Add(this);
        // Event subscription is confined to the currently selected readable item.
        var aspects = stack.GetAspectsDividedByQuantity(false);
        if (!aspects.TryGetValue("readable", out int readable) || readable <= 0) return;
        stack.OnChanged += OnSelectedChanged;
        var definition = owner.FindElement(stack.EntityId) ?? stack.Element;
        var rewards = owner.Resolver.Resolve(definition, aspects, stack.IsShrouded, owner.FindElement);
        if (rewards.Count == 0 || display == null) return;
        var nativeFrames = (List<AureateElementFrame>)UiBindings.DisplayedFrames.GetValue(display);
        foreach (var reward in rewards)
        {
            var memory = owner.FindElement(reward.Id);
            if (memory == null) continue;
            // If another UI mod already displays this element, don't duplicate its icon.
            if (nativeFrames.Exists(frame => frame != null && frame.gameObject.activeSelf && frame.ElementId == reward.Id))
                continue;
            int before = nativeFrames.Count;
            display.DisplayAspect(reward.Id, reward.Quantity);
            if (nativeFrames.Count != before + 1) continue;
            var frame = nativeFrames[nativeFrames.Count - 1];
            added.Add(frame); // Track before any further call that could throw.
            frame.PopulateDisplay(memory, reward.Quantity);
        }
        // The base DisplayAspect has inconsistent spacer handling; use the established order.
        for (int i = 0; i < nativeFrames.Count; i++)
            if (nativeFrames[i] != null)
                nativeFrames[i].SetSpacerVisibility(i < nativeFrames.Count - 1 || display.showSpacerForLastItemInDisplay);
        display.ForceLayoutRebuildImmediate();
    }

    private void OnSelectedChanged(TokenPayloadChangedArgs args) => RequestRefresh();

    internal void Preview(Element? aspect)
    {
        if (aspect == null || plugin == null || window == null || display == null
            || !added.Exists(frame => frame != null && frame.ElementId == aspect.Id))
        {
            previewRow?.Hide();
            return;
        }
        if (previewRow == null)
        {
            var description = (TextMeshProUGUI)UiBindings.PreviewDescription.GetValue(window);
            var clone = Instantiate(display.gameObject, description.transform.parent, false);
            clone.name = "Book Memory Aspect Icons";
            previewRow = clone.AddComponent<MemoryAspectRow>();
            previewRow.Initialise();
        }
        previewRow.Show(MemoryPreview.VisibleAspects(aspect, plugin.FindElement));
    }

    internal void RequestRefresh()
    {
        if (selected == null || window == null || !isActiveAndEnabled || pendingRefresh != null) return;
        pendingRefresh = StartCoroutine(RefreshNextFrame());
    }

    private IEnumerator RefreshNextFrame()
    {
        yield return null; // Never render from inside the game's mutation/event loop.
        pendingRefresh = null;
        if (plugin == null || selected == null || selected.Defunct || window == null) yield break;
        if (!ReferenceEquals(UiBindings.CurrentDetailable.GetValue(window), selected)) yield break;
        var stack = selected;
        plugin.Guard("Refreshing selected book", () => window.ShowDetailable(stack));
    }

    internal void Reset()
    {
        if (pendingRefresh != null) { StopCoroutine(pendingRefresh); pendingRefresh = null; }
        if (selected != null) selected.OnChanged -= OnSelectedChanged;
        selected = null;
        previewRow?.Hide();
        var nativeFrames = display != null
            ? (List<AureateElementFrame>)UiBindings.DisplayedFrames.GetValue(display) : null;
        foreach (var frame in added)
        {
            if (frame == null) continue;
            frame.gameObject.SetActive(false); // Destroy is deferred; stop raycasts immediately.
            nativeFrames?.Remove(frame);
            Destroy(frame.gameObject);
        }
        added.Clear();
    }

    private void OnDisable() => plugin?.Guard("Disabling memory annotations", Reset);
    private void OnDestroy()
    {
        plugin?.Guard("Destroying memory annotations", Reset);
        plugin?.Windows.Remove(this);
        if (previewRow != null) Destroy(previewRow.gameObject);
    }
}
