using System;
using System.Linq;
using AspectIntersectionFilter;
using SecretHistories.Core;

internal static class Program
{
    private static int checks;
    private static void Check(bool result, string message)
    {
        if (!result) throw new Exception(message);
        checks++;
    }

    private static void Main()
    {
        var selection = new AspectSelection();
        var both = new AspectsDictionary { ["forge"] = 2, ["tool"] = 1 };
        var forge = new AspectsDictionary { ["forge"] = 6 };
        var tool = new AspectsDictionary { ["tool"] = 1 };
        Check(!selection.Matches(both), "Empty filter must not mark everything");
        selection.Toggle("forge");
        Check(selection.Matches(both) && selection.Matches(forge) && !selection.Matches(tool), "One presence criterion");
        selection.Toggle("tool");
        Check(selection.Matches(both) && !selection.Matches(forge) && !selection.Matches(tool), "Forge AND Tool, not OR");
        Check(selection.Ids.SequenceEqual(new[] { "forge", "tool" }), "Stable insertion order for status icons");
        foreach (int a in new[] { -10, -1, 0, 1, 2, 100 })
        foreach (int b in new[] { -10, -1, 0, 1, 2, 100 })
        {
            var aspects = new AspectsDictionary { ["forge"] = a, ["tool"] = b, ["unrelated"] = 5 };
            Check(selection.Matches(aspects) == (a > 0 && b > 0), "Presence truth table including nonpositive aspects");
            Check(aspects["forge"] == a && aspects["tool"] == b && aspects.Count == 3, "No input aspect mutation");
        }
        selection.Toggle("forge");
        Check(selection.Count == 1 && selection.Matches(tool), "Toggle removes exactly one criterion");
        selection.Toggle("tool");
        Check(selection.Count == 0 && !selection.Matches(both), "Removing last criterion disables filter");
        selection.Toggle("other.mod.aspect");
        Check(selection.Matches(new AspectsDictionary { ["other.mod.aspect"] = 1 }), "Custom content IDs work without a fixed list");
        Check(!selection.Matches(both), "Missing criterion is not satisfied");
        selection.Toggle("Other.Mod.Aspect");
        Check(selection.Count == 2, "IDs use ordinal case-sensitive equality");
        selection.Clear(); selection.Clear();
        Check(selection.Count == 0, "Clear is idempotent");
        bool rejected = false;
        try { selection.Toggle(" "); } catch (ArgumentException) { rejected = true; }
        Check(rejected && selection.Count == 0, "Invalid IDs cannot poison active state");
        Console.WriteLine($"PASS {checks} aspect selection checks");
    }
}
