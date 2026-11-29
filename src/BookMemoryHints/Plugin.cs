using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using SecretHistories.Entities;
using SecretHistories.Services;
using SecretHistories.UI;
using UnityEngine;

namespace BookMemoryHints;

public sealed class Plugin : MonoBehaviour
{
    public const string Id = "bookofhours.bookmemoryhints";
    public const string Name = "Book Memory Hints";
    public const string Version = "0.3.0";
    internal static Plugin? Instance;
    internal readonly HashSet<WindowAnnotations> Windows = new HashSet<WindowAnnotations>();
    internal MemoryResolver Resolver = null!;
    private Harmony? harmony;
    private readonly HashSet<string> reportedErrors = new HashSet<string>();
    private string? discoveryKey;
    private DiscoveryStore? discoveries;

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
            UiBindings.Validate();
            bool debug = Environment.GetEnvironmentVariable("BOH_MEMORY_HINTS_DEBUG") == "1";
            Resolver = new MemoryResolver(message => { if (debug) Debug.Log($"[{Name}] {message}"); });
            Instance = this;
            harmony = new Harmony(Id);
            harmony.PatchAll(typeof(Plugin).Assembly);
            Debug.Log($"[{Name}] {Version} enabled through the game's native DLL loader. UI only.");
        }
        catch (Exception error)
        {
            harmony?.UnpatchAll(Id);
            Instance = null;
            Debug.LogError($"[{Name}] Disabled: this game/UI version is unsupported. {error}");
        }
    }

    internal void Guard(string operation, Action action)
    {
        try { action(); }
        catch (Exception error)
        {
            string key = operation + ":" + error.GetType().FullName + ":" + error.Message;
            if (reportedErrors.Add(key))
                Debug.LogWarning($"[{Name}] {operation} failed; original game behaviour continues. {error}");
        }
    }

    internal void Invalidate()
    {
        Resolver.Clear();
        foreach (var window in new List<WindowAnnotations>(Windows))
            if (window != null) window.RequestRefresh();
    }

    internal DiscoveryStore? CurrentDiscoveries()
    {
        var character = Watchman.Get<Stable>()?.Protag();
        var meta = Watchman.Get<MetaInfo>();
        if (character == null || character.DateTimeCreated == default
            || character.ActiveLegacy == null || string.IsNullOrEmpty(character.ActiveLegacy.Id) || meta == null)
            return null;
        string key = Path.Combine(meta.PersistentDataPath, "BookMemoryHints", "discoveries",
            DiscoveryStore.CharacterKey(character.DateTimeCreated, character.ActiveLegacy.Id) + ".json");
        if (discoveryKey != key)
        {
            discoveries = new DiscoveryStore(key, message => Debug.LogWarning($"[{Name}] {message}"));
            discoveryKey = key;
        }
        return discoveries;
    }

    internal bool HasDiscovered(string itemId, string memoryId) =>
        CurrentDiscoveries()?.Contains(itemId, memoryId) == true;

    internal void DiscoveriesChanged()
    {
        foreach (var window in new List<WindowAnnotations>(Windows))
            if (window != null) window.RequestRefresh();
    }

    internal void ForgetDiscoveries() { discoveries = null; discoveryKey = null; }

    internal Element? FindElement(string id)
    {
        var compendium = Watchman.Get<Compendium>();
        return compendium != null && compendium.EntityExists<Element>(id)
            ? compendium.GetEntityById<Element>(id) : null;
    }

    private void OnDestroy()
    {
        harmony?.UnpatchAll(Id);
        foreach (var window in new List<WindowAnnotations>(Windows))
        {
            if (window == null) continue;
            Guard("Unloading annotations", window.Reset);
            Destroy(window);
        }
        Windows.Clear();
        Resolver?.Clear();
        if (ReferenceEquals(Instance, this)) Instance = null;
    }
}

[HarmonyPatch(typeof(AureateMasterDetailWindow), nameof(AureateMasterDetailWindow.PreviewAspect),
    new[] { typeof(Element), typeof(Sprite) })]
internal static class MemoryPreviewPatch
{
    private static void Postfix(AureateMasterDetailWindow __instance, Element aspect) =>
        Plugin.Instance?.Guard("Displaying memory aspect icons", () =>
            __instance.GetComponent<WindowAnnotations>()?.Preview(aspect));
}

[HarmonyPatch(typeof(AureateMasterDetailWindow), nameof(AureateMasterDetailWindow.ShowDetailable))]
internal static class ShowDetailsPatch
{
    private static void Prefix(AureateMasterDetailWindow __instance)
    {
        Plugin.Instance?.Guard("Clearing previous memory icons", () =>
            __instance.GetComponent<WindowAnnotations>()?.Reset());
    }

    private static void Postfix(AureateMasterDetailWindow __instance, IDetailable detailable)
    {
        var plugin = Plugin.Instance;
        if (plugin == null) return;
        plugin.Guard("Displaying item memories", () =>
        {
            if (!(detailable is ElementStack stack) || stack.Defunct) return;
            var state = __instance.GetComponent<WindowAnnotations>()
                ?? __instance.gameObject.AddComponent<WindowAnnotations>();
            try { state.Populate(plugin, __instance, stack); }
            catch { state.Reset(); throw; }
        });
    }
}

[HarmonyPatch(typeof(AureateMasterDetailWindow), nameof(AureateMasterDetailWindow.HideAll))]
internal static class HideDetailsPatch
{
    private static void Postfix(AureateMasterDetailWindow __instance) =>
        Plugin.Instance?.Guard("Hiding item memories", () =>
            __instance.GetComponent<WindowAnnotations>()?.Reset());
}

[HarmonyPatch(typeof(Compendium), nameof(Compendium.OnPostImportFinal))]
internal static class ContentReloadPatch
{
    private static void Postfix() => Plugin.Instance?.Guard("Reloading memory definitions", () => Plugin.Instance?.Invalidate());
}

[HarmonyPatch(typeof(Concursum), nameof(Concursum.SetNewCulture))]
internal static class CultureChangedPatch
{
    private static void Postfix() => Plugin.Instance?.Guard("Refreshing memory language", () => Plugin.Instance?.Invalidate());
}

[HarmonyPatch(typeof(Watchman), nameof(Watchman.ForgetEverything))]
internal static class ForgetServicesPatch
{
    private static void Prefix()
    {
        var plugin = Plugin.Instance;
        if (plugin == null) return;
        plugin.Guard("Clearing memory UI for scene change", () =>
        {
            foreach (var window in new List<WindowAnnotations>(plugin.Windows))
                if (window != null) window.Reset();
            plugin.Resolver.Clear();
            plugin.ForgetDiscoveries();
        });
    }
}
