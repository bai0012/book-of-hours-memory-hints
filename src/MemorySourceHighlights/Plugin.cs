using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using SecretHistories.Entities;
using SecretHistories.Enums;
using SecretHistories.Services;
using SecretHistories.Spheres;
using SecretHistories.UI;
using UnityEngine;

namespace MemorySourceHighlights;

public sealed class Plugin : MonoBehaviour
{
    public const string Id = "bookofhours.memorysourcehighlights";
    public const string Name = "Memory Source Highlights";
    public const string Version = "0.1.1";
    internal static Plugin? Instance;
    internal MemoryResolver Resolver = null!;
    private SourceMatcher matcher = null!;
    private Harmony? harmony;
    private readonly HashSet<string> reportedErrors = new HashSet<string>();
    private string? characterDirectory;
    private DiscoveryStore? discoveries;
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
            debug = Environment.GetEnvironmentVariable("BOH_MEMORY_SOURCES_DEBUG") == "1";
            Resolver = new MemoryResolver(message => { if (debug) Debug.Log($"[{Name}] {message}"); });
            matcher = new SourceMatcher(Resolver);
            Instance = this;
            harmony = new Harmony(Id);
            harmony.PatchAll(typeof(Plugin).Assembly);
            Debug.Log($"[{Name}] {Version} enabled through the game's native DLL loader.");
        }
        catch (Exception error)
        {
            harmony?.UnpatchAll(Id);
            Instance = null;
            Debug.LogError($"[{Name}] Disabled: unsupported game/highlight version. {error}");
        }
    }

    internal void Guard(string operation, Action action)
    {
        try { action(); }
        catch (Exception error)
        {
            string key = operation + ":" + error.GetType().FullName + ":" + error.Message;
            if (reportedErrors.Add(key)) Debug.LogWarning($"[{Name}] {operation} failed; original highlighting continues. {error}");
        }
    }

    internal Element? FindElement(string id)
    {
        var compendium = Watchman.Get<Compendium>();
        return compendium != null && compendium.EntityExists<Element>(id) ? compendium.GetEntityById<Element>(id) : null;
    }

    internal DiscoveryStore? CurrentDiscoveries()
    {
        var character = Watchman.Get<Stable>()?.Protag();
        var meta = Watchman.Get<MetaInfo>();
        if (character == null || character.DateTimeCreated == default || character.ActiveLegacy == null
            || string.IsNullOrEmpty(character.ActiveLegacy.Id) || meta == null) return null;
        string path = Path.Combine(meta.PersistentDataPath, "MemorySourceHighlights", "discoveries",
            DiscoveryStore.CharacterKey(character.DateTimeCreated, character.ActiveLegacy.Id) + ".json");
        if (characterDirectory != path)
        {
            discoveries = new DiscoveryStore(path, Warn);
            characterDirectory = path;
        }
        return discoveries;
    }

    private void Warn(string message)
    {
        if (reportedErrors.Add("discovery:" + message)) Debug.LogWarning($"[{Name}] {message}");
    }

    private DiscoveryStore? ReadBookMemoryHintsKnowledge()
    {
        if (characterDirectory == null) return null;
        var meta = Watchman.Get<MetaInfo>();
        string path = Path.Combine(meta.PersistentDataPath, "BookMemoryHints", "discoveries", Path.GetFileName(characterDirectory));
        // Read once per click, outside the source loop. Never write another mod's records.
        return File.Exists(path) ? new DiscoveryStore(path, Warn) : null;
    }

    internal List<Token> AddSources(SphereSpec slotSpec, List<Token> nativeMatches)
    {
        var axe = Watchman.Get<HornedAxe>();
        if (axe == null || (!ReferenceEquals(LessonShortcutScope.Current, slotSpec)
            && !HasUpgradeContext(SlotClickScope.Current, slotSpec))) return nativeMatches;
        var ownKnowledge = CurrentDiscoveries();
        var importedKnowledge = ownKnowledge != null ? ReadBookMemoryHintsKnowledge() : null;
        bool Known(string item, string memory) => ownKnowledge?.Contains(item, memory) == true
            || importedKnowledge?.Contains(item, memory) == true;
        var result = new List<Token>(nativeMatches);
        var seen = new HashSet<Token>(nativeMatches);
        // Same world/threshold catalogue as the game's native highlighting; no scene-wide scans.
        foreach (var sphere in axe.GetSpheresOfCategory(SphereCategory.World)
            .Concat(axe.GetSpheresOfCategory(SphereCategory.Threshold)))
        {
            if (sphere == null || sphere.Defunct || sphere.Shrouded || sphere.ContentsHidden) continue;
            foreach (var token in sphere.GetElementTokens())
            {
                if (token == null || token.Defunct || seen.Contains(token) || !(token.Payload is ElementStack stack)
                    || stack.Defunct || stack.Quantity <= 0 || stack.IsShrouded) continue;
                var source = FindElement(stack.EntityId) ?? stack.Element;
                if (matcher.CanSupply(source, stack.GetAspectsDividedByQuantity(false), stack.IsShrouded, slotSpec, FindElement, Known))
                {
                    seen.Add(token);
                    result.Add(token);
                }
            }
        }
        if (debug) Debug.Log($"[{Name}] Upgrade memory slot: {nativeMatches.Count} native matches, {result.Count - nativeMatches.Count} sources.");
        return result;
    }

    private bool HasUpgradeContext(ThresholdSphere? slot, SphereSpec spec)
    {
        if (slot == null || slot.Defunct || !ReferenceEquals(slot.GoverningSphereSpec, spec)
            || !slot.IsEmpty() || slot.CurrentlyBlockedFor(BlockDirection.Inward)
            || !(slot.GetContainer() is Situation situation) || situation.Defunct || !situation.IsOpen
            || situation.StateIdentifier != StateEnum.Unstarted
            || !situation.GetSpheresActiveForCurrentState().Contains(slot)) return false;
        var stacks = situation.GetElementTokens(SphereCategory.Threshold).Select(t => t.Payload).OfType<ElementStack>();
        return SourceMatcher.IsUpgradeMemorySlot(spec, stacks, FindElement);
    }

    internal bool HighlightLesson(Token token)
    {
        if (token.Defunct || !(token.Payload is ElementStack lesson) || lesson.Defunct || lesson.IsShrouded
            || lesson.Quantity <= 0 || token.Sphere == null || token.Sphere.Defunct
            || token.Sphere.Shrouded || token.Sphere.ContentsHidden) return false;
        var aspects = lesson.GetAspectsDividedByQuantity(false);
        if (aspects.AspectValue("lesson") <= 0) return false;
        var compendium = Watchman.Get<Compendium>();
        var meniscate = Watchman.Get<Meniscate>();
        if (compendium == null || meniscate == null) return false;
        var filter = SourceMatcher.LessonMemorySlot(aspects, compendium.GetEntitiesAsList<Element>());
        if (filter == null) return false;
        var previous = LessonShortcutScope.Current;
        try
        {
            LessonShortcutScope.Current = filter;
            meniscate.AttentionPlsOnElementsThatFitSlotSpec(filter);
        }
        finally { LessonShortcutScope.Current = previous; }
        return true;
    }

    internal void Invalidate() => Resolver.Clear();
    internal void Forget() { Resolver.Clear(); discoveries = null; characterDirectory = null; }
    private void OnDestroy()
    {
        harmony?.UnpatchAll(Id);
        if (ReferenceEquals(Instance, this)) Instance = null;
    }
}

[HarmonyPatch(typeof(Token), nameof(Token.OnPointerClick))]
internal static class LessonShortcutScope
{
    [ThreadStatic] internal static SphereSpec? Current;
    private static bool Prefix(Token __instance, UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (eventData == null || eventData.dragging
            || eventData.button != UnityEngine.EventSystems.PointerEventData.InputButton.Middle) return true;
        bool handled = false;
        var plugin = Plugin.Instance;
        plugin?.Guard("Highlighting lesson memory sources", () => handled = plugin.HighlightLesson(__instance));
        // Consume only a supported lesson shortcut. Other clicks retain the native handler.
        return !handled;
    }
}

[HarmonyPatch(typeof(ThresholdSphere), nameof(ThresholdSphere.OnPointerClick))]
internal static class SlotClickScope
{
    [ThreadStatic] internal static ThresholdSphere? Current;
    private static void Prefix(ThresholdSphere __instance, out ThresholdSphere? __state)
    {
        __state = Current;
        Current = __instance;
    }
    // Restore on normal return and exceptions. Never suppress the original exception.
    private static void Finalizer(ThresholdSphere? __state) => Current = __state;
}

[HarmonyPatch(typeof(Meniscate), "FindMatchingElementTokens")]
internal static class MatchingSourcesPatch
{
    private static void Postfix(SphereSpec forSlotSpec, ref List<Token> __result)
    {
        var result = __result;
        var plugin = Plugin.Instance;
        plugin?.Guard("Finding memory sources", () => result = plugin.AddSources(forSlotSpec, result));
        __result = result;
    }
}

[HarmonyPatch(typeof(Compendium), nameof(Compendium.OnPostImportFinal))]
internal static class ContentChangedPatch
{
    private static void Postfix() => Plugin.Instance?.Guard("Reloading content", () => Plugin.Instance?.Invalidate());
}

[HarmonyPatch(typeof(Concursum), nameof(Concursum.SetNewCulture))]
internal static class CultureChangedPatch
{
    private static void Postfix() => Plugin.Instance?.Guard("Reloading language", () => Plugin.Instance?.Invalidate());
}

[HarmonyPatch(typeof(Watchman), nameof(Watchman.ForgetEverything))]
internal static class SceneChangedPatch
{
    private static void Prefix() => Plugin.Instance?.Guard("Clearing source caches", () => Plugin.Instance?.Forget());
}
