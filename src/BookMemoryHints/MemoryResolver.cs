using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SecretHistories.Core;
using SecretHistories.Entities;
using SecretHistories.Enums;

namespace BookMemoryHints;

/// <summary>Only reads imported definitions and per-item aspects. Never executes game effects.</summary>
public sealed class MemoryResolver
{
    private const string Reading = "reading.";
    private readonly Dictionary<Element, Candidate[]> cache = new Dictionary<Element, Candidate[]>();
    private readonly Action<string> diagnostic;

    public MemoryResolver(Action<string>? diagnostic = null)
    {
        this.diagnostic = diagnostic ?? (_ => { });
    }

    public void Clear() => cache.Clear();

    public IReadOnlyList<MemoryReward> Resolve(Element book, AspectsDictionary perItemAspects,
        bool shrouded, Func<string, Element?> findElement)
    {
        if (shrouded || Value(perItemAspects, "readable") <= 0)
            return Array.Empty<MemoryReward>();

        // The engine also checks XTriggers on the item's aspects, not only on the item itself.
        var sources = new HashSet<Element> { book };
        foreach (var aspect in perItemAspects)
        {
            if (aspect.Value <= 0 || aspect.Key == book.Id)
                continue;
            var source = findElement(aspect.Key);
            if (source != null)
                sources.Add(source);
        }

        var rewards = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var source in sources)
        {
            foreach (var candidate in CandidatesFor(source))
            {
                int difficulty = Value(perItemAspects, "mystery." + candidate.Channel);
                int mastery = Value(perItemAspects, "mastery." + candidate.Channel);
                if (difficulty <= 0 || mastery < difficulty)
                    continue;
                var memory = findElement(candidate.Id);
                if (memory == null || memory.IsHidden || memory.IsAspect || Value(memory.Aspects, "memory") <= 0)
                    continue;
                // Several channels may be alternatives. One icon per element; don't invent a sum
                // across recipes that the player may not be able to run simultaneously.
                rewards.TryGetValue(candidate.Id, out int existing);
                rewards[candidate.Id] = Math.Max(existing, candidate.Quantity);
            }
        }
        return rewards.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new MemoryReward(pair.Key, pair.Value)).ToArray();
    }

    private Candidate[] CandidatesFor(Element source)
    {
        if (cache.TryGetValue(source, out var candidates))
            return candidates;
        var result = new List<Candidate>();
        if (source.XTriggers != null)
        {
            foreach (var trigger in source.XTriggers)
            {
                if (!trigger.Key.StartsWith(Reading, StringComparison.Ordinal)
                    || trigger.Key.EndsWith(".intro", StringComparison.Ordinal)
                    || trigger.Key.Length == Reading.Length || trigger.Value == null)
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
                        diagnostic($"Skipped unsupported reading effect: {source.Id}/{trigger.Key}, " +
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
                    trigger.Key.Substring(Reading.Length), pair.Key, pair.Value)));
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
        public Candidate(string channel, string id, int quantity)
        {
            Channel = channel;
            Id = id;
            Quantity = quantity;
        }
    }
}

public sealed class MemoryReward
{
    public string Id { get; }
    public int Quantity { get; }
    public MemoryReward(string id, int quantity) { Id = id; Quantity = quantity; }
}
