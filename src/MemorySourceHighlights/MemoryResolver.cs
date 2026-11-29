using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SecretHistories.Core;
using SecretHistories.Entities;
using SecretHistories.Enums;

namespace MemorySourceHighlights;

/// <summary>Only reads imported definitions and per-item aspects. Never executes game effects.</summary>
public sealed class MemoryResolver
{
    private const string Reading = "reading.";
    private const string Scrutiny = "scrutiny";
    private readonly Dictionary<Element, Candidate[]> cache = new Dictionary<Element, Candidate[]>();
    private readonly Action<string> diagnostic;

    public MemoryResolver(Action<string>? diagnostic = null)
    {
        this.diagnostic = diagnostic ?? (_ => { });
    }

    public void Clear() => cache.Clear();

    public IReadOnlyList<MemoryReward> Resolve(Element item, AspectsDictionary perItemAspects,
        bool shrouded, Func<string, Element?> findElement,
        Func<string, string, bool>? isDiscovered = null)
    {
        bool readable = Value(perItemAspects, "readable") > 0;
        bool considerable = SupportsScrutiny(perItemAspects);
        if (shrouded || (!readable && !considerable))
            return Array.Empty<MemoryReward>();

        // The engine also checks XTriggers on the item's aspects, not only on the item itself.
        var sources = new HashSet<Element> { item };
        foreach (var aspect in perItemAspects)
        {
            if (aspect.Value <= 0 || aspect.Key == item.Id)
                continue;
            var source = findElement(aspect.Key);
            if (source != null)
                sources.Add(source);
        }

        var rewards = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var source in sources)
        {
            foreach (var candidate in CandidatesFor(source))
            {
                if (candidate.IsScrutiny)
                {
                    if (!considerable || isDiscovered?.Invoke(item.Id, candidate.Id) != true)
                        continue;
                }
                else
                {
                    int difficulty = Value(perItemAspects, "mystery." + candidate.Channel);
                    int mastery = Value(perItemAspects, "mastery." + candidate.Channel);
                    if (!readable || difficulty <= 0 || mastery < difficulty)
                        continue;
                }
                var memory = findElement(candidate.Id);
                if (memory == null || memory.IsHidden || memory.IsAspect || Value(memory.Aspects, "memory") <= 0)
                    continue;
                rewards.TryGetValue(candidate.Id, out long existing);
                // All scrutiny sources run together. Reading channels can be alternatives.
                rewards[candidate.Id] = candidate.IsScrutiny
                    ? existing + candidate.Quantity : Math.Max(existing, candidate.Quantity);
            }
        }
        foreach (var reward in rewards.Where(pair => pair.Value > int.MaxValue))
            diagnostic($"Skipped overflowing memory quantity: {item.Id}/{reward.Key}");
        return rewards.Where(pair => pair.Value <= int.MaxValue).OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new MemoryReward(pair.Key, (int)pair.Value)).ToArray();
    }

    // A readable item must still use mastery. A dormant scrutiny field on a fixed
    // decoration or Numen is not evidence that the player can investigate it.
    public static bool SupportsScrutiny(AspectsDictionary aspects) =>
        Value(aspects, "considerable") > 0 && Value(aspects, "readable") <= 0;

    private Candidate[] CandidatesFor(Element source)
    {
        if (cache.TryGetValue(source, out var candidates))
            return candidates;
        var result = new List<Candidate>();
        if (source.XTriggers != null)
        {
            foreach (var trigger in source.XTriggers)
            {
                bool scrutiny = trigger.Key == Scrutiny;
                if ((!scrutiny && (!trigger.Key.StartsWith(Reading, StringComparison.Ordinal)
                    || trigger.Key.EndsWith(".intro", StringComparison.Ordinal)
                    || trigger.Key.Length == Reading.Length)) || trigger.Value == null)
                    continue;
                var totals = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (var effect in trigger.Value)
                {
                    if (effect == null || effect.MorphEffect != MorphEffectType.Spawn)
                        continue;
                    if (effect.Chance != 100 || !int.TryParse(effect.Level, NumberStyles.Integer,
                            CultureInfo.InvariantCulture, out int quantity) || quantity <= 0
                        || string.IsNullOrEmpty(effect.Id) || effect.Id == "^" || effect.Id.Contains("*"))
                    {
                        diagnostic($"Skipped unsupported memory effect: {source.Id}/{trigger.Key}, " +
                            $"target={effect.Id}, chance={effect.Chance}, level={effect.Level}");
                        continue;
                    }
                    totals.TryGetValue(effect.Id, out int previous);
                    long sum = (long)previous + quantity;
                    if (sum > int.MaxValue)
                    {
                        diagnostic($"Skipped overflowing reward quantity: {source.Id}/{trigger.Key}/{effect.Id}");
                        continue;
                    }
                    totals[effect.Id] = (int)sum;
                }
                result.AddRange(totals.Select(pair => new Candidate(
                    scrutiny ? "" : trigger.Key.Substring(Reading.Length), pair.Key, pair.Value, scrutiny)));
            }
        }
        candidates = result.ToArray();
        cache.Add(source, candidates);
        return candidates;
    }

    private static int Value(AspectsDictionary aspects, string key) =>
        aspects.TryGetValue(key, out int value) ? value : 0;

    private sealed class Candidate
    {
        public readonly string Channel;
        public readonly string Id;
        public readonly int Quantity;
        public readonly bool IsScrutiny;
        public Candidate(string channel, string id, int quantity, bool isScrutiny)
        {
            Channel = channel;
            Id = id;
            Quantity = quantity;
            IsScrutiny = isScrutiny;
        }
    }
}

public sealed class MemoryReward
{
    public string Id { get; }
    public int Quantity { get; }
    public MemoryReward(string id, int quantity) { Id = id; Quantity = quantity; }
}
