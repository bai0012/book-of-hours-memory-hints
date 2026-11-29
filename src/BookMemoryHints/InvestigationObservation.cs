using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using SecretHistories.Commands;
using SecretHistories.Spheres;
using SecretHistories.UI;

namespace BookMemoryHints;

/// <summary>Observe completed scrutiny only. Never execute, cancel or change an effect.</summary>
internal sealed class InvestigationObservation
{
    private readonly string itemId;
    private readonly Sphere output;
    private readonly DiscoveryStore discoveries;
    private readonly Dictionary<string, long> before;

    private InvestigationObservation(string itemId, Sphere output, DiscoveryStore discoveries,
        Dictionary<string, long> before)
    {
        this.itemId = itemId;
        this.output = output;
        this.discoveries = discoveries;
        this.before = before;
    }

    internal static InvestigationObservation? Capture(Plugin plugin, ElementStackXTriggerCommand command, ElementStack stack)
    {
        if (stack.Defunct || stack.IsShrouded || command.SpawnOutputSphere == null
            || command.CatalystsPresent == null || !command.CatalystsPresent.TryGetValue("scrutiny", out int scrutiny)
            || scrutiny <= 0) return null;
        var aspects = stack.GetAspectsDividedByQuantity(false);
        if (!MemoryResolver.SupportsScrutiny(aspects)) return null;
        var discoveries = plugin.CurrentDiscoveries();
        if (discoveries == null) return null;
        var item = plugin.FindElement(stack.EntityId) ?? stack.Element;
        // Enumerate supported rewards before any self-transform/consumption changes EntityId.
        var candidates = plugin.Resolver.Resolve(item, aspects, false, plugin.FindElement, (_, __) => true);
        var unknown = candidates.Where(r => !discoveries.Contains(item.Id, r.Id)).Select(r => r.Id).ToArray();
        if (unknown.Length == 0) return null;
        var totals = Totals(command.SpawnOutputSphere, unknown);
        return new InvestigationObservation(item.Id, command.SpawnOutputSphere, discoveries, totals);
    }

    internal void Complete(Plugin plugin)
    {
        var after = Totals(output, before.Keys);
        string[] appeared = before.Where(p => after[p.Key] > p.Value).Select(p => p.Key).ToArray();
        if (appeared.Length > 0 && discoveries.Record(itemId, appeared)) plugin.DiscoveriesChanged();
    }

    private static Dictionary<string, long> Totals(Sphere sphere, IEnumerable<string> ids)
    {
        var stacks = sphere.GetElementStacks();
        return ids.ToDictionary(id => id, id => stacks.Where(s => !s.Defunct && s.EntityId == id).Sum(s => (long)s.Quantity));
    }
}

[HarmonyPatch(typeof(ElementStackXTriggerCommand), "RunXTriggersOnStack")]
internal static class InvestigationCompletedPatch
{
    private static void Prefix(ElementStackXTriggerCommand __instance, ElementStack stack,
        out InvestigationObservation? __state)
    {
        InvestigationObservation? observation = null;
        var plugin = Plugin.Instance;
        plugin?.Guard("Observing investigation", () => observation = InvestigationObservation.Capture(plugin, __instance, stack));
        __state = observation;
    }

    private static void Postfix(InvestigationObservation? __state, bool __runOriginal)
    {
        var plugin = Plugin.Instance;
        if (plugin == null || __state == null || !__runOriginal) return;
        plugin.Guard("Recording completed investigation", () => __state.Complete(plugin));
    }
}
