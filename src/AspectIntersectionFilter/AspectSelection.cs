using System;
using System.Collections.Generic;
using System.Linq;
using SecretHistories.Core;

namespace AspectIntersectionFilter;

/// <summary>Presence criteria, combined with AND. No content IDs or displayed quantities.</summary>
public sealed class AspectSelection
{
    private readonly List<string> ids = new List<string>();
    public IReadOnlyList<string> Ids => ids.AsReadOnly();
    public int Count => ids.Count;

    public void Toggle(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("An aspect ID is required.", nameof(id));
        if (!ids.Remove(id)) ids.Add(id);
    }

    public bool Matches(AspectsDictionary aspects) => ids.Count > 0 && ids.All(id => aspects.AspectValue(id) > 0);
    public void Clear() => ids.Clear();
}
