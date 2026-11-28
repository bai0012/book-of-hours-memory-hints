using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BookMemoryHints;
using Newtonsoft.Json.Linq;
using SecretHistories.Core;
using SecretHistories.Entities;
using SecretHistories.Enums;

internal static class Program
{
    private static int assertions;
    private static readonly Dictionary<string, Element> elements = new Dictionary<string, Element>(StringComparer.Ordinal);
    private static readonly MemoryResolver resolver = new MemoryResolver();
    private static Element? Find(string id) => elements.TryGetValue(id, out var element) ? element : null;

    private static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new Exception(message);
    }

    private static Element Element(string id, params (string Id, int Value)[] aspects)
    {
        var element = new Element { Label = id, Desc = "description", Sort = "groupzzz.zzz", ManifestationType = "Card" };
        element.SetId(id);
        foreach (var aspect in aspects) element.Aspects.Add(aspect.Id, aspect.Value);
        elements[id] = element;
        return element;
    }

    private static MorphDetails Spawn(string id, string level = "1", int chance = 100) =>
        new MorphDetails(id, chance, MorphEffectType.Spawn, level);

    private static IReadOnlyList<MemoryReward> Resolve(Element book, AspectsDictionary? aspects = null, bool hidden = false) =>
        resolver.Resolve(book, aspects ?? book.Aspects, hidden, Find);

    private static void Fixtures()
    {
        var memory = Element("test.memory", ("memory", 1), ("test.principle", 2));
        var principle = Element("test.principle");
        principle.Label = "性相";
        var hidden = Element("test.hidden"); hidden.IsHidden = true;
        memory.Aspects[hidden.Id] = 99;
        var lesson = Element("test.lesson", ("lesson", 1));
        var book = Element("test.book", ("readable", 1), ("mystery.test", 4));
        book.XTriggers["reading.test"] = new List<MorphDetails> { Spawn(memory.Id) };
        book.XTriggers["reading.test.intro"] = new List<MorphDetails> { Spawn(memory.Id, "999") };
        book.XTriggers["mastering.test"] = new List<MorphDetails> { Spawn(lesson.Id, "2") };
        Check(Resolve(book).Count == 0, "Unread book must remain spoiler-free");
        var mastered = new AspectsDictionary(book.Aspects) { ["mastery.test"] = 4 };
        string before = JObject.FromObject(mastered).ToString();
        Check(Resolve(book, mastered).Single().Id == memory.Id, "Old mastery must work immediately");
        Check(Resolve(book, mastered).Single().Quantity == 1, "Intro/mastering must not count as reading");
        Check(JObject.FromObject(mastered).ToString() == before, "Resolver must not mutate source aspects");
        mastered["mastery.test"] = 3;
        Check(Resolve(book, mastered).Count == 0, "Partial mastery does not unlock");
        mastered["mastery.test"] = 4;
        Check(Resolve(book, mastered, true).Count == 0, "Shrouded readable must not leak rewards");
        var other = Element("test.other", ("mastery.test", 4), ("mystery.test", 4));
        other.XTriggers = book.XTriggers;
        Check(Resolve(other).Count == 0, "Non-readable item cannot acquire a hint");

        var second = Element("test.second", ("memory", 1));
        book.XTriggers["reading.test"].AddRange(new[] { Spawn(second.Id, "2"), Spawn(memory.Id, "2"), Spawn(lesson.Id) });
        resolver.Clear();
        Check(Resolve(book, mastered).Count == 2, "Multiple memories, not lessons");
        Check(Resolve(book, mastered).Single(r => r.Id == memory.Id).Quantity == 3, "Deterministic duplicate spawns add within channel");
        book.XTriggers["reading.test"] = new List<MorphDetails>
        {
            Spawn(memory.Id, "1", 25), Spawn(memory.Id, "reading.test"), Spawn(memory.Id, "0"),
            Spawn(memory.Id, "-1"), Spawn("missing"), Spawn("test.*"),
            new MorphDetails(memory.Id, 100, MorphEffectType.Mutate, "1"),
            new MorphDetails(memory.Id, 100, MorphEffectType.Transform, "1")
        };
        resolver.Clear();
        Check(Resolve(book, mastered).Count == 0, "Skip chance/dynamic/zero/negative/missing/wildcard/non-Spawn effects");
        var sourceAspect = Element("test.source");
        sourceAspect.XTriggers["reading.test"] = new List<MorphDetails> { Spawn(second.Id) };
        mastered[sourceAspect.Id] = 1;
        Check(Resolve(book, mastered).Single().Id == second.Id, "Match engine's aspect-owned XTriggers");
        mastered[sourceAspect.Id] = 0;
        Check(Resolve(book, mastered).Count == 0, "Nonpositive aspect is not a source");
        book.XTriggers["reading.test"] = new List<MorphDetails> { Spawn(memory.Id) };
        resolver.Clear();
        Check(Resolve(book, mastered).Single().Id == memory.Id, "Cache invalidation uses new definitions");

        var preview = MemoryPreview.VisibleAspects(memory, Find);
        Check(!ReferenceEquals(preview, memory.Aspects), "UI aspect dictionary is an independent copy");
        Check(preview[principle.Id] == 2 && !preview.ContainsKey(hidden.Id), "Visible aspects and values, hidden ones excluded");
        preview[principle.Id] = 50;
        Check(memory.Desc == "description" && memory.Aspects[hidden.Id] == 99, "Preview cannot change the real element");
        memory.Label = "New language"; principle.Label = "Principle";
        Check(MemoryPreview.VisibleAspects(memory, Find)[principle.Id] == 2
            && memory.Aspects[principle.Id] == 2, "UI edits never modify the real memory aspects");
        elements.Clear(); resolver.Clear();
    }

    private static JToken? Get(JObject obj, string key) => obj.GetValue(key, StringComparison.OrdinalIgnoreCase);

    private static void InstalledData(string gameDir, string? save)
    {
        var data = new Dictionary<string, JObject>(StringComparer.Ordinal);
        string core = Path.Combine(gameDir, "bh_Data", "StreamingAssets", "bhcontent", "core", "elements");
        foreach (string path in Directory.GetFiles(core, "*.json").OrderBy(p => p, StringComparer.Ordinal))
        {
            var file = JObject.Parse(File.ReadAllText(path));
            foreach (var raw in (JArray?)file["elements"] ?? new JArray())
            {
                var obj = (JObject)raw;
                string id = (string)Get(obj, "id")!;
                if (data.TryGetValue(id, out var old)) old.Merge(obj);
                else data[id] = obj;
            }
        }
        foreach (var pair in data)
        {
            var entry = Element(pair.Key);
            entry.Label = (string?)Get(pair.Value, "label") ?? pair.Key;
            entry.Desc = (string?)Get(pair.Value, "desc") ?? "";
            entry.Sort = (string?)Get(pair.Value, "sort") ?? "groupzzz.zzz";
            entry.IsHidden = (bool?)Get(pair.Value, "ishidden") ?? false;
            entry.IsAspect = (bool?)Get(pair.Value, "isaspect") ?? false;
            entry.Inherits = (string?)Get(pair.Value, "inherits") ?? "";
            foreach (var prop in (JObject?)Get(pair.Value, "aspects") ?? new JObject())
                entry.Aspects[prop.Key] = (int)prop.Value!;
            if (Get(pair.Value, "xtriggers") is JObject triggers)
            {
                foreach (var trigger in triggers)
                {
                    if (!(trigger.Value is JArray effects)) continue;
                    entry.XTriggers[trigger.Key] = effects.OfType<JObject>().Select(effect =>
                        new MorphDetails((string)Get(effect, "id")!, (int?)Get(effect, "chance") ?? 100,
                            Enum.TryParse((string?)Get(effect, "morpheffect"), true, out MorphEffectType type) ? type : MorphEffectType.Transform,
                            Get(effect, "level")?.ToString() ?? "1")).ToList();
                }
            }
        }
        var inherited = new HashSet<string>();
        void Inherit(Element element)
        {
            if (!inherited.Add(element.Id)) return;
            if (Find(element.Inherits) is Element parent)
            {
                Inherit(parent);
                element.Aspects.CombineAspects(parent.Aspects);
                foreach (var trigger in parent.XTriggers) element.XTriggers[trigger.Key] = trigger.Value;
            }
        }
        foreach (var element in elements.Values) Inherit(element);
        int books = 0, numens = 0;
        foreach (var book in elements.Values.Where(e => e.Aspects.AspectValue("readable") > 0
                     && e.XTriggers.Keys.Any(k => k.StartsWith("reading.") && !k.EndsWith(".intro"))))
        {
            Check(Resolve(book).Count == 0, "Installed unread book remains locked: " + book.Id);
            var mastered = new AspectsDictionary(book.Aspects);
            foreach (var aspect in book.Aspects.Where(p => p.Key.StartsWith("mystery.")))
                mastered["mastery." + aspect.Key.Substring(8)] = aspect.Value;
            var reward = Resolve(book, mastered);
            Check(reward.Count == 1 && reward[0].Quantity == 1, "Installed book has one memory: " + book.Id);
            Check(book.XTriggers.Where(p => p.Key.StartsWith("reading.") && !p.Key.EndsWith(".intro"))
                .SelectMany(p => p.Value).Any(m => m.Id == reward[0].Id), "Reward matches raw XTriggers");
            if (Find(reward[0].Id)!.Aspects.AspectValue("numen") > 0) numens++;
            books++;
        }
        Check(books > 0, "Installed corpus contains books");
        Console.WriteLine($"Installed corpus: {books} books, {numens} numen rewards; all unread/mastered cases passed.");
        if (save != null)
        {
            // Only File.ReadAllText; never launch the game or write to this save.
            var saved = JObject.Parse(File.ReadAllText(save));
            int oldMastered = 0;
            foreach (var obj in saved.Descendants().OfType<JObject>())
            {
                string? id = (string?)Get(obj, "EntityId");
                if (id == null || Find(id) is not Element book || book.Aspects.AspectValue("readable") <= 0) continue;
                var aspects = new AspectsDictionary(book.Aspects);
                foreach (var mutation in (JObject?)Get(obj, "Mutations") ?? new JObject())
                    if (mutation.Key != "$type") aspects[mutation.Key] = (int)mutation.Value!;
                if (!aspects.Any(p => p.Key.StartsWith("mastery.") && p.Value > 0)) continue;
                bool shrouded = (bool?)Get(obj, "IsShrouded") ?? false;
                if (!shrouded && book.XTriggers.Keys.Any(k => k.StartsWith("reading.") && !k.EndsWith(".intro")))
                {
                    Check(Resolve(book, aspects).Count > 0, "Old-save mastered book resolves immediately");
                    oldMastered++;
                }
            }
            Check(oldMastered > 0, "Provided save contains existing mastered books");
            Console.WriteLine($"Read-only old-save check: {oldMastered} mastered book instances passed.");
        }
    }

    public static int Main(string[] args)
    {
        try
        {
            Fixtures();
            if (args.Length > 0) InstalledData(args[0], args.Length > 1 ? args[1] : null);
            Console.WriteLine($"PASS: {assertions} assertions, using actual game model assemblies.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
