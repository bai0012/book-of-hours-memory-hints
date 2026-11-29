using System;
using System.Collections.Generic;
using System.Linq;
using SecretHistories.Core;
using SecretHistories.Entities;
using SecretHistories.Enums;
using SecretHistories.Logic;
using SecretHistories.Spheres;
using SecretHistories.UI;

namespace MemorySourceHighlights;

/// <summary>Pure source selection using the game's exact slot predicate on a preview payload.</summary>
public sealed class SourceMatcher
{
    private readonly MemoryResolver resolver;
    public SourceMatcher(MemoryResolver resolver) { this.resolver = resolver; }

    public bool CanSupply(Element source, AspectsDictionary aspects, bool shrouded, SphereSpec slot,
        Func<string, Element?> find, Func<string, string, bool>? discovered)
    {
        if (aspects.AspectValue("fixed") > 0) return false;
        foreach (var reward in resolver.Resolve(source, aspects, shrouded, find, discovered))
        {
            var memory = find(reward.Id);
            if (memory == null) continue;
            // One prospective memory card, never a real token, never registered or saved.
            // Including its own ID is important for slots that require/forbid specific memories.
            var preview = new ElementStack("memory-source-preview", memory, 1,
                Timeshadow.CreateTimelessShadow(), Context.Unknown());
            if (slot.CheckPayloadAllowedHere(preview).MatchType == SlotMatchForAspectsType.Okay)
                return true;
        }
        return false;
    }

    public static bool IsUpgradeMemorySlot(SphereSpec slot, IEnumerable<ElementStack> inputs,
        Func<string, Element?> find)
    {
        if (slot == null || slot.Essential.AspectValue("memory") <= 0
            || slot.Essential.AspectValue("lesson") > 0) return false;
        var stacks = inputs.Where(s => !s.Defunct && !s.IsShrouded).ToArray();
        if (!stacks.Any(s => s.GetAspectsDividedByQuantity(false).AspectValue("lesson") > 0)) return false;
        var skills = stacks.Where(s => s.GetAspectsDividedByQuantity(false).AspectValue("skill") > 0).ToArray();
        if (skills.Length != 1) return false;
        var definition = find(skills[0].EntityId) ?? skills[0].Element;
        return definition.XTriggers.ContainsKey("skillingup")
            && (definition.Slots.Any(child => ReferenceEquals(child, slot))
                || skills[0].Element.Slots.Any(child => ReferenceEquals(child, slot)));
    }

    /// <summary>Infer lesson Powers from imported skill-upgrade requirements, not UI sort groups or a fixed ID list.</summary>
    public static SphereSpec? LessonMemorySlot(AspectsDictionary lesson, IEnumerable<Element> definitions)
    {
        if (lesson.AspectValue("lesson") <= 0) return null;
        var powers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var skill in definitions.Where(e => e.Aspects.AspectValue("skill") > 0 && e.XTriggers.ContainsKey("skillingup")))
            foreach (var slot in skill.Slots.Where(s => s.Essential.AspectValue("memory") > 0 && s.Essential.AspectValue("lesson") <= 0))
                foreach (var required in slot.Required)
                    if (required.Value > 0 && skill.Aspects.AspectValue(required.Key) > 0 && lesson.AspectValue(required.Key) > 0)
                        powers.Add(required.Key);
        if (powers.Count == 0) return null; // Never fall back to matching every memory.
        var filter = new SphereSpec(typeof(Sphere), "memory-source-highlights.lesson");
        filter.Essential["memory"] = 1;
        foreach (string power in powers) filter.Required[power] = 1;
        return filter;
    }
}
