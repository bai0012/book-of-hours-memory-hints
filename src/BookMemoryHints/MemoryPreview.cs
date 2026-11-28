using System;
using SecretHistories.Core;
using SecretHistories.Entities;

namespace BookMemoryHints;

public static class MemoryPreview
{
    /// <summary>An independent UI dictionary, never a writable game cache.</summary>
    public static AspectsDictionary VisibleAspects(Element memory, Func<string, Element?> findElement)
    {
        var result = new AspectsDictionary();
        foreach (var aspect in memory.Aspects)
        {
            if (aspect.Value <= 0) continue;
            var element = findElement(aspect.Key);
            if (element != null && !element.IsHidden) result[aspect.Key] = aspect.Value;
        }
        return result;
    }
}
