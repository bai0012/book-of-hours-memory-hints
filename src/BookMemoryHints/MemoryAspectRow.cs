using SecretHistories.Core;
using SecretHistories.UI.Aspects;
using UnityEngine;
using UnityEngine.UI;

namespace BookMemoryHints;

/// <summary>The native present-aspects grid cloned below the memory description.</summary>
public sealed class MemoryAspectRow : MonoBehaviour
{
    private AureateAspectsDisplay display = null!;

    internal void Initialise()
    {
        display = GetComponent<AureateAspectsDisplay>();
        RemoveOldFrames();
        var grid = GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            grid.constraint = GridLayoutGroup.Constraint.Flexible;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;
        }
        // A flexible grid's preferred width is roughly sqrt(count) columns. Let the
        // native vertical description layout stretch this row to its available width.
        var layout = GetComponent<LayoutElement>() ?? gameObject.AddComponent<LayoutElement>();
        layout.flexibleWidth = 1;
        var group = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
        // Do not steal the pointer from the icon whose native hover owns this preview.
        group.blocksRaycasts = false;
        group.interactable = false;
        display.ShowHeader(false);
    }

    internal void Show(AspectsDictionary aspects)
    {
        RemoveOldFrames();
        display.DisplayAspects(aspects);
        display.ShowHeader(false);
        gameObject.SetActive(aspects.Count > 0);
        display.ForceLayoutRebuildImmediate();
        if (transform.parent is RectTransform parent) LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
        if (GetComponentInParent<SecretHistories.UI.AureateMasterDetailWindow>()?.transform is RectTransform window)
            LayoutRebuilder.ForceRebuildLayoutImmediate(window);
    }

    internal void Hide() => gameObject.SetActive(false);

    private void RemoveOldFrames()
    {
        // Cloning the selected book's grid also clones its existing frames. They belong
        // only to this clone; disable immediately because Destroy is deferred.
        foreach (var frame in GetComponentsInChildren<AspectsDisplayEntry>(true))
        {
            frame.gameObject.SetActive(false);
            Destroy(frame.gameObject);
        }
    }
}
