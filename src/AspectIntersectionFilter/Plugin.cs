using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using SecretHistories.Entities;
using SecretHistories.Enums;
using SecretHistories.Events;
using SecretHistories.Services;
using SecretHistories.UI;
using SecretHistories.UI.Aspects;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace AspectIntersectionFilter;

public sealed class Plugin : MonoBehaviour
{
    public const string Id = "bookofhours.aspectintersectionfilter";
    public const string Name = "Aspect Intersection Filter";
    public const string Version = "0.1.1";
    internal static Plugin? Instance;
    internal readonly AspectSelection Selection = new AspectSelection();
    private readonly HashSet<ElementStack> observed = new HashSet<ElementStack>();
    private readonly Dictionary<UnityEngine.UI.Image, ArtworkOutline> outlines = new Dictionary<UnityEngine.UI.Image, ArtworkOutline>();
    private readonly HashSet<BackgroundCancel> backgrounds = new HashSet<BackgroundCancel>();
    private readonly HashSet<string> warnings = new HashSet<string>();
    private Coroutine? pending;
    private Harmony? harmony;
    private bool debug;

    public static void Initialise()
    {
        if (Instance != null) return;
        var host = new GameObject(Name);
        DontDestroyOnLoad(host);
        host.AddComponent<Plugin>();
    }

    private void Awake()
    {
        try
        {
            ArtworkOutline.Validate();
            debug = Environment.GetEnvironmentVariable("BOH_ASPECT_FILTER_DEBUG") == "1";
            Instance = this;
            harmony = new Harmony(Id);
            harmony.PatchAll(typeof(Plugin).Assembly);
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            Debug.Log($"[{Name}] {Version} enabled through the native DLL loader. Middle-click aspects to combine presence criteria.");
        }
        catch (Exception error)
        {
            harmony?.UnpatchAll(Id);
            Instance = null;
            Debug.LogError($"[{Name}] Disabled: unsupported game/UI version. {error}");
        }
    }

    internal void Guard(string operation, Action action)
    {
        try { action(); }
        catch (Exception error)
        {
            // Never leave stale markings after a failed refresh.
            Clear();
            if (warnings.Add(operation + ":" + error.Message))
                Debug.LogWarning($"[{Name}] {operation} failed; filter cleared, native behaviour continues. {error}");
        }
    }

    internal Element? FindAspect(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        var compendium = Watchman.Get<Compendium>();
        if (compendium == null || !compendium.EntityExists<Element>(id)) return null;
        var aspect = compendium.GetEntityById<Element>(id);
        return aspect.IsAspect && !aspect.IsHidden ? aspect : null;
    }

    internal bool Toggle(ElementFrame frame, PointerEventData eventData)
    {
        var aspect = FindAspect(frame.ElementId);
        if (aspect == null) return false;
        // Stop this frame's pre-existing repeating single-aspect hover pulse.
        frame.OnPointerExit(eventData);
        Selection.Toggle(aspect.Id);
        if (Selection.Count == 0) Clear();
        else
        {
            var cameraBackground = Watchman.Get<CameraDragRect>();
            if (cameraBackground != null) AttachBackground(cameraBackground);
            RequestRefresh();
        }
        if (debug) Debug.Log($"[{Name}] ALL: {string.Join(", ", Selection.Ids)}");
        return true;
    }

    internal void AttachBackground(CameraDragRect target)
    {
        var component = target.GetComponent<BackgroundCancel>() ?? target.gameObject.AddComponent<BackgroundCancel>();
        backgrounds.Add(component);
    }

    internal void RequestRefresh()
    {
        if (Selection.Count == 0 || pending != null || !isActiveAndEnabled) return;
        pending = StartCoroutine(RefreshNextFrame());
    }

    internal void InvalidateContent()
    {
        RequestRefresh();
    }

    private IEnumerator RefreshNextFrame()
    {
        yield return null; // Leave native catalogue and payload mutation loops first.
        pending = null;
        Guard("Refreshing matches", Refresh);
    }

    private void Refresh()
    {
        if (Selection.Count == 0) return;
        if (Selection.Ids.Any(id => FindAspect(id) == null)) { Clear(); return; }
        var axe = Watchman.Get<HornedAxe>();
        if (axe == null) { Clear(); return; }
        var nextObserved = new HashSet<ElementStack>();
        var desired = new HashSet<UnityEngine.UI.Image>();
        var seen = new HashSet<Token>();
        int count = 0;
        foreach (var sphere in axe.GetSpheres())
        {
            if (sphere == null || sphere.Defunct || sphere.Shrouded || sphere.ContentsHidden
                || (sphere.SphereCategory != SphereCategory.World && sphere.SphereCategory != SphereCategory.Threshold
                    && sphere.SphereCategory != SphereCategory.Output)) continue;
            foreach (var token in sphere.GetElementTokens())
            {
                if (token == null || token.Defunct || !seen.Add(token) || !(token.Payload is ElementStack stack)
                    || stack.Defunct || stack.Quantity <= 0 || stack.Metafictional) continue;
                // Observe nonmatches and shrouded stacks too: mutations/reveals can make them eligible.
                nextObserved.Add(stack);
                if (stack.IsShrouded || !Selection.Matches(stack.GetAspectsDividedByQuantity(false))) continue;
                count++;
                foreach (var image in ArtworkOutline.Images(token)) if (image != null) desired.Add(image);
            }
        }
        foreach (var stack in observed.Except(nextObserved).ToArray()) { stack.OnChanged -= OnPayloadChanged; observed.Remove(stack); }
        foreach (var stack in nextObserved.Except(observed).ToArray()) { stack.OnChanged += OnPayloadChanged; observed.Add(stack); }
        foreach (var image in outlines.Keys.Where(i => i == null || !desired.Contains(i) || outlines[i] == null).ToArray())
        {
            if (outlines[image] != null) outlines[image].Remove();
            outlines.Remove(image);
        }
        foreach (var image in desired)
            if (!outlines.ContainsKey(image)) outlines.Add(image, ArtworkOutline.Create(image));
        if (debug) Debug.Log($"[{Name}] {Selection.Count} criteria, {count} matches, {outlines.Count} artwork outlines.");
    }

    private void OnPayloadChanged(TokenPayloadChangedArgs _) => RequestRefresh();
    private void OnSceneUnloaded(Scene _) => Clear();

    internal void Clear()
    {
        if (pending != null) { StopCoroutine(pending); pending = null; }
        Selection.Clear();
        foreach (var stack in observed) stack.OnChanged -= OnPayloadChanged;
        observed.Clear();
        foreach (var outline in outlines.Values) if (outline != null) outline.Remove();
        outlines.Clear();
    }

    private void OnDisable() => Clear();
    private void OnDestroy()
    {
        Clear();
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        harmony?.UnpatchAll(Id);
        foreach (var background in backgrounds) if (background != null) Destroy(background);
        backgrounds.Clear();
        if (ReferenceEquals(Instance, this)) Instance = null;
    }
}

public sealed class BackgroundCancel : MonoBehaviour, IPointerClickHandler
{
    public void OnPointerClick(PointerEventData eventData) => Handle(eventData);
    internal static void Handle(PointerEventData eventData)
    {
        if (eventData != null && !eventData.dragging && eventData.button == PointerEventData.InputButton.Left)
        {
            // PassthroughClick can forward an interactive child's click to a blank catcher.
            var target = eventData.pointerPressRaycast.gameObject ?? eventData.pointerCurrentRaycast.gameObject;
            if (target != null && (target.GetComponentInParent<ElementFrame>() != null
                || target.GetComponentInParent<Token>() != null
                || target.GetComponentInParent<UnityEngine.UI.Selectable>() != null)) return;
            Plugin.Instance?.Clear();
        }
    }
}
