using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MemorySourceHighlights;
using Newtonsoft.Json.Linq;
using SecretHistories.Core;
using SecretHistories.Entities;
using SecretHistories.Enums;
using SecretHistories.Logic;
using SecretHistories.Spheres;
using SecretHistories.UI;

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

        elements.Clear(); resolver.Clear();
    }

    private static void InvestigationFixtures()
    {
        var memory = Element("fixture.memory", ("memory", 1));
        var second = Element("fixture.second", ("memory", 1));
        var other = Element("fixture.notmemory");
        var furniture = Element("fixture.furniture", ("considerable", 1), ("comfort", 1));
        furniture.XTriggers["scrutiny"] = new List<MorphDetails> { Spawn(memory.Id), Spawn(other.Id) };
        var known = new HashSet<string>();
        IReadOnlyList<MemoryReward> Hints(Element item, AspectsDictionary? aspects = null, bool shrouded = false) =>
            resolver.Resolve(item, aspects ?? item.Aspects, shrouded, Find,
                (id, reward) => id == furniture.Id && known.Contains(reward));
        Check(Hints(furniture).Count == 0 && Resolve(furniture).Count == 0, "Investigation is locked by default, including old saves");
        known.Add(memory.Id);
        string before = JObject.FromObject(furniture.Aspects).ToString();
        Check(Hints(furniture).Single().Id == memory.Id, "Discovered furniture shows its actual scrutiny memory");
        Check(Hints(furniture, shrouded: true).Count == 0, "Shrouded furniture cannot leak discoveries");
        Check(JObject.FromObject(furniture.Aspects).ToString() == before, "Investigation display does not mutate aspects");
        var disabled = new AspectsDictionary(furniture.Aspects) { ["considerable"] = 0 };
        Check(Hints(furniture, disabled).Count == 0, "Dormant scrutiny on non-considerable decoration is excluded");
        furniture.XTriggers["scrutiny"].Add(Spawn(second.Id));
        resolver.Clear();
        Check(Hints(furniture).Count == 1, "New rewards added by content mods remain locked until observed");
        known.Add(second.Id);
        Check(Hints(furniture).Count == 2, "Multiple observed investigation memories are supported");
        furniture.XTriggers["scrutiny"].AddRange(new[] { Spawn(memory.Id, "2"), Spawn(memory.Id, "4", 50),
            Spawn(memory.Id, "scrutiny"), new MorphDetails(memory.Id, 100, MorphEffectType.Transform, "7") });
        furniture.XTriggers["scrutiny.intro"] = new List<MorphDetails> { Spawn(memory.Id, "99") };
        furniture.XTriggers["dist"] = new List<MorphDetails> { Spawn(memory.Id, "99") };
        resolver.Clear();
        Check(Hints(furniture).Single(r => r.Id == memory.Id).Quantity == 3, "Only exact deterministic scrutiny Spawn quantities count");
        var aspect = Element("fixture.source");
        aspect.XTriggers["scrutiny"] = new List<MorphDetails> { Spawn(second.Id, "3") };
        var mutated = new AspectsDictionary(furniture.Aspects) { [aspect.Id] = 1 };
        Check(Hints(furniture, mutated).Single(r => r.Id == second.Id).Quantity == 4, "Simultaneous item and aspect scrutiny sources add their spawns");
        mutated[aspect.Id] = 0;
        Check(Hints(furniture, mutated).Single(r => r.Id == second.Id).Quantity == 1, "Removed aspect source does not leave a reward");
        var book = Element("fixture.readable", ("readable", 1), ("considerable", 1), ("mystery.test", 4));
        book.XTriggers["scrutiny"] = furniture.XTriggers["scrutiny"];
        book.XTriggers["reading.scrutiny"] = new List<MorphDetails> { Spawn(memory.Id) };
        Check(resolver.Resolve(book, book.Aspects, false, Find, (_, __) => true).Count == 0,
            "Discovery never bypasses book mastery or exposes journal scrutiny");
        var customMastery = new AspectsDictionary(book.Aspects) { ["mystery.scrutiny"] = 2, ["mastery.scrutiny"] = 2 };
        Check(resolver.Resolve(book, customMastery, false, Find).Single().Id == memory.Id,
            "A custom reading channel named scrutiny still follows book mastery");
        elements.Clear(); resolver.Clear();
    }

    private static void DiscoveryPersistence()
    {
        string directory = Path.Combine(Path.GetTempPath(), "BookMemoryHints-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var created = new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);
            string key = DiscoveryStore.CharacterKey(created, "legacy");
            Check(key == DiscoveryStore.CharacterKey(created.ToLocalTime(), "legacy"), "Persisted identity uses the same instant in local and UTC time");
            Check(key != DiscoveryStore.CharacterKey(created.AddTicks(1), "legacy")
                && key != DiscoveryStore.CharacterKey(created, "other"), "Different characters have separate discovery identities");
            string path = Path.Combine(directory, key + ".json");
            var store = new DiscoveryStore(path);
            Check(!store.Contains("chair", "memory") && !File.Exists(path), "Fresh store creates no file or inferred old-save discoveries");
            Check(store.Record("chair", new[] { "memory", "memory" }), "First observed reward is recorded");
            string json = File.ReadAllText(path);
            Check(!store.Record("chair", new[] { "memory" }) && File.ReadAllText(path) == json, "Repeated investigation does not rewrite records");
            store.Record("chair", new[] { "second" });
            var reloaded = new DiscoveryStore(path);
            Check(reloaded.Contains("chair", "memory") && reloaded.Contains("chair", "second"), "Discovery survives store recreation");
            Check(!reloaded.Contains("other-chair", "memory"), "Discovery is scoped to source definition");
            Check(File.Exists(path + ".bak") && !Directory.GetFiles(directory, "*.tmp").Any(), "Atomic replacement preserves backup and leaves no temporary files");
            Check(!new DiscoveryStore(Path.Combine(directory, "other.json")).Contains("chair", "memory"), "Separate character log does not inherit knowledge");
            File.WriteAllText(path, "broken json");
            int warnings = 0;
            var broken = new DiscoveryStore(path, _ => warnings++);
            Check(!broken.Contains("chair", "memory"), "Corrupt file fails closed without guessed unlocks");
            broken.Record("chair", new[] { "memory" });
            Check(broken.Contains("chair", "memory") && warnings == 1 && File.ReadAllText(path) == "broken json",
                "Corrupt file is preserved while new session discoveries remain usable");
            File.WriteAllText(path, "{\"format\":99,\"items\":{}}");
            var future = new DiscoveryStore(path);
            future.Record("chair", new[] { "memory" });
            Check(File.ReadAllText(path).Contains("99"), "Future file format is never overwritten");
            File.WriteAllText(path, "{\"format\":1,\"items\":{\"chair\":[\"memory\"],\"broken\":[99]}}");
            Check(!new DiscoveryStore(path).Contains("chair", "memory"), "Malformed record cannot partially unlock earlier entries");
            string blocker = Path.Combine(directory, "file-not-directory");
            File.WriteAllText(blocker, "keep");
            var failed = new DiscoveryStore(Path.Combine(blocker, "record.json"), _ => warnings++);
            Check(failed.Record("chair", new[] { "memory" }) && failed.Contains("chair", "memory")
                && File.ReadAllText(blocker) == "keep", "Write failures preserve session knowledge and unrelated files");
        }
        finally { Directory.Delete(directory, true); } // Only the GUID test directory created above.
    }

    private static JToken? Get(JObject obj, string key) => obj.GetValue(key, StringComparison.OrdinalIgnoreCase);

    private static ElementStack Stack(Element element) => new ElementStack("test-" + element.Id,
        element, 1, Timeshadow.CreateTimelessShadow(), Context.Unknown());

    private static void SourceMatching()
    {
        var matcher = new SourceMatcher(resolver);
        var memory = Element("matching.memory", ("memory", 1), ("edge", 2));
        var book = Element("matching.book", ("readable", 1), ("mystery.moon", 4), ("mastery.moon", 4));
        book.XTriggers["reading.moon"] = new List<MorphDetails> { Spawn(memory.Id) };
        var slot = new SphereSpec(typeof(Sphere), "memory-slot");
        slot.Essential["memory"] = 1;
        slot.Required["edge"] = 1;
        slot.Required["winter"] = 1;
        Check(matcher.CanSupply(book, book.Aspects, false, slot, Find, null), "Slot uses native Required OR semantics, independent of book's own principle");
        slot.Essential["winter"] = 1;
        Check(!matcher.CanSupply(book, book.Aspects, false, slot, Find, null), "Native Essential aspects must all match");
        slot.Essential.Remove("winter");
        slot.Forbidden[memory.Id] = 1;
        Check(!matcher.CanSupply(book, book.Aspects, false, slot, Find, null), "Preview includes memory ID for native specific-element forbiddance");
        slot.Forbidden.Clear();
        slot.Required.Clear();
        slot.Required[memory.Id] = 1;
        Check(matcher.CanSupply(book, book.Aspects, false, slot, Find, null), "Native specific-memory requirement matches preview identity");
        var unread = new AspectsDictionary(book.Aspects) { ["mastery.moon"] = 0 };
        Check(!matcher.CanSupply(book, unread, false, slot, Find, null), "Unmastered book never highlights");
        Check(!matcher.CanSupply(book, book.Aspects, true, slot, Find, null), "Shrouded source never highlights");
        var furniture = Element("matching.chair", ("considerable", 1));
        furniture.XTriggers["scrutiny"] = new List<MorphDetails> { Spawn(memory.Id) };
        Check(!matcher.CanSupply(furniture, furniture.Aspects, false, slot, Find, null), "Uninvestigated furniture never highlights");
        Check(matcher.CanSupply(furniture, furniture.Aspects, false, slot, Find, (_, __) => true), "Discovered furniture highlights for a matching memory");
        var fixedItem = new AspectsDictionary(furniture.Aspects) { ["fixed"] = 1 };
        Check(!matcher.CanSupply(furniture, fixedItem, false, slot, Find, (_, __) => true), "Fixed sources cannot be investigated in Consider");

        var skill = Element("matching.skill", ("skill", 1));
        skill.XTriggers["skillingup"] = new List<MorphDetails>();
        skill.Slots.Add(slot);
        var lesson = Element("matching.lesson", ("memory", 1), ("lesson", 1));
        var inputs = new[] { Stack(skill), Stack(lesson) };
        Check(SourceMatcher.IsUpgradeMemorySlot(slot, inputs, Find), "Skill and lesson identify their actual dependent memory slot");
        Check(!SourceMatcher.IsUpgradeMemorySlot(slot, new[] { Stack(skill) }, Find), "Skill without lesson does not activate highlights");
        Check(!SourceMatcher.IsUpgradeMemorySlot(slot, new[] { Stack(skill), Stack(memory) }, Find), "Ordinary memory cannot replace lesson in context gate");
        var unrelated = new SphereSpec(typeof(Sphere), slot.Id);
        unrelated.Essential["memory"] = 1;
        Check(!SourceMatcher.IsUpgradeMemorySlot(unrelated, inputs, Find), "Same slot ID in a crafting station is not enough");
        slot.Essential["lesson"] = 1;
        Check(!SourceMatcher.IsUpgradeMemorySlot(slot, inputs, Find), "Clicking the lesson slot does not add memory sources");
        slot.Essential.Remove("lesson");
        slot.Essential.Remove("memory");
        slot.Essential["ability"] = 1;
        Check(!SourceMatcher.IsUpgradeMemorySlot(slot, inputs, Find), "Soul slot does not activate memory-source highlighting");
        elements.Clear(); resolver.Clear();
    }

    private static void LessonMatching()
    {
        var skill = Element("shortcut.skill", ("skill", 1), ("edge", 2), ("sky", 1), ("wisdom", 1));
        skill.XTriggers["skillingup"] = new List<MorphDetails>();
        var slot = new SphereSpec(typeof(Sphere), "shortcut.memory");
        slot.Essential["memory"] = 1; slot.Required["edge"] = 1; slot.Required["sky"] = 1;
        skill.Slots.Add(slot);
        var lesson = Element("shortcut.lesson", ("lesson", 1), ("memory", 1), ("persistent", 1), ("edge", 1), ("boost.edge", 1), ("wisdom", 99));
        var filter = SourceMatcher.LessonMemorySlot(lesson.Aspects, new[] { skill });
        Check(filter != null && filter.Essential["memory"] == 1 && filter.Required.Count == 1 && filter.Required["edge"] == 1,
            "Lesson shortcut uses Powers from skill-upgrade definitions, excluding memory/boost/persistent/wisdom traits");
        lesson.Aspects["sky"] = 1;
        var both = SourceMatcher.LessonMemorySlot(lesson.Aspects, new[] { skill })!;
        Check(both.Required.Count == 2 && both.Required["edge"] == 1 && both.Required["sky"] == 1,
            "Multi-Power lessons create native OR matching");
        var memory = Element("shortcut.memory", ("memory", 1), ("sky", 1));
        Check(both.CheckPayloadAllowedHere(Stack(memory)).MatchType == SlotMatchForAspectsType.Okay,
            "One matching Power is enough for the lesson shortcut");
        memory.Aspects.Remove("sky"); memory.Aspects["winter"] = 9;
        Check(both.CheckPayloadAllowedHere(Stack(memory)).MatchType != SlotMatchForAspectsType.Okay,
            "Unrelated memory is excluded despite high Power values");
        var ordinary = new AspectsDictionary(lesson.Aspects) { ["lesson"] = 0 };
        Check(SourceMatcher.LessonMemorySlot(ordinary, new[] { skill }) == null, "Non-lesson items never create a shortcut filter");
        var unsupported = new AspectsDictionary { ["lesson"] = 1, ["memory"] = 1, ["unknown"] = 99 };
        Check(SourceMatcher.LessonMemorySlot(unsupported, new[] { skill }) == null,
            "Lesson without supported Powers does not fall back to all memories");
        Check(SourceMatcher.LessonMemorySlot(lesson.Aspects, Array.Empty<Element>()) == null,
            "Missing upgrade definitions fail closed");
        elements.Clear(); resolver.Clear();
    }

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
            foreach (var rawSlot in ((JArray?)Get(pair.Value, "slots") ?? new JArray()).OfType<JObject>())
            {
                var slot = new SphereSpec(typeof(Sphere), (string)Get(rawSlot, "id")!);
                foreach (var prop in (JObject?)Get(rawSlot, "essential") ?? new JObject()) slot.Essential[prop.Key] = (int)prop.Value!;
                foreach (var prop in (JObject?)Get(rawSlot, "required") ?? new JObject()) slot.Required[prop.Key] = (int)prop.Value!;
                foreach (var prop in (JObject?)Get(rawSlot, "forbidden") ?? new JObject()) slot.Forbidden[prop.Key] = (int)prop.Value!;
                entry.Slots.Add(slot);
            }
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
        int investigated = 0;
        foreach (var item in elements.Values.Where(e => MemoryResolver.SupportsScrutiny(e.Aspects)))
        {
            var sources = new[] { item }.Concat(item.Aspects.Where(p => p.Value > 0).Select(p => Find(p.Key)).OfType<Element>()).Distinct();
            var expected = sources.Where(e => e.XTriggers.ContainsKey("scrutiny"))
                .SelectMany(e => e.XTriggers["scrutiny"])
                .Where(m => m.MorphEffect == MorphEffectType.Spawn && m.Chance == 100
                    && int.TryParse(m.Level, out int level) && level > 0
                    && Find(m.Id) is Element target && !target.IsAspect && !target.IsHidden && target.Aspects.AspectValue("memory") > 0)
                .Select(m => m.Id).Distinct().OrderBy(id => id).ToArray();
            if (expected.Length == 0) continue;
            Check(Resolve(item).Count == 0, "Installed investigation stays locked until observed: " + item.Id);
            var hints = resolver.Resolve(item, item.Aspects, false, Find, (id, reward) => id == item.Id && expected.Contains(reward));
            Check(hints.Select(r => r.Id).OrderBy(id => id).SequenceEqual(expected), "Installed investigation matches actual scrutiny: " + item.Id);
            Check(resolver.Resolve(item, item.Aspects, true, Find, (_, __) => true).Count == 0, "Installed shrouded item stays locked: " + item.Id);
            investigated++;
        }
        Check(investigated > 500, "Installed corpus exercises furniture, items and consumables");
        Console.WriteLine($"Installed corpus: {investigated} considerable items with deterministic memory spawns; discovery gates passed.");
        int skillCount = 0, memorySlots = 0;
        var lessonFixture = Element("corpus.lesson.fixture", ("lesson", 1), ("memory", 1));
        var sourceMatcher = new SourceMatcher(resolver);
        foreach (var skill in elements.Values.Where(e => e.Aspects.AspectValue("skill") > 0 && e.XTriggers.ContainsKey("skillingup")))
        {
            foreach (var slot in skill.Slots.Where(s => s.Essential.AspectValue("memory") > 0 && s.Essential.AspectValue("lesson") == 0))
            {
                Check(SourceMatcher.IsUpgradeMemorySlot(slot, new[] { Stack(skill), Stack(lessonFixture) }, Find), "Actual skill memory slot is recognized: " + skill.Id);
                var matching = elements.Values.Where(e => e.Aspects.AspectValue("memory") > 0 && !e.IsAspect && !e.IsHidden).ToArray();
                foreach (var memory in matching)
                {
                    var source = new Element { ManifestationType = "Book" }; source.SetId("corpus.source.fixture");
                    source.Aspects["readable"] = 1; source.Aspects["mystery.test"] = source.Aspects["mastery.test"] = 1;
                    source.XTriggers["reading.test"] = new List<MorphDetails> { Spawn(memory.Id) };
                    bool expected = slot.CheckPayloadAllowedHere(Stack(memory)).MatchType == SlotMatchForAspectsType.Okay;
                    Check(sourceMatcher.CanSupply(source, source.Aspects, false, slot, Find, null) == expected, "Source matching agrees with native predicate for " + skill.Id + "/" + memory.Id);
                }
                memorySlots++;
            }
            skillCount++;
        }
        Check(skillCount > 60 && memorySlots > 500, "Corpus covers actual skill-dependent memory slots");
        Console.WriteLine($"Native matching matrix: {skillCount} skills, {memorySlots} memory slots.");
        var skillDefinitions = elements.Values.Where(e => e.Aspects.AspectValue("skill") > 0 && e.XTriggers.ContainsKey("skillingup")).ToArray();
        int lessonCount = 0;
        foreach (var lesson in elements.Values.Where(e => e.Aspects.AspectValue("lesson") > 0 && e.Id != lessonFixture.Id))
        {
            var filter = SourceMatcher.LessonMemorySlot(lesson.Aspects, skillDefinitions);
            Check(filter != null && filter.Required.Count > 0, "Installed lesson has a safe Power filter: " + lesson.Id);
            Check(filter!.Required.Keys.All(k => lesson.Aspects.AspectValue(k) > 0
                && skillDefinitions.Any(s => s.Aspects.AspectValue(k) > 0 && s.Slots.Any(slot => slot.Essential.AspectValue("memory") > 0 && slot.Required.ContainsKey(k)))),
                "Installed lesson filter uses genuine upgrade Powers: " + lesson.Id);
            lessonCount++;
        }
        Check(lessonCount > 60, "Corpus covers native lesson shortcut filters");
        Console.WriteLine($"Lesson shortcut filters: {lessonCount} lesson definitions.");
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
            InvestigationFixtures();
            DiscoveryPersistence();
            SourceMatching();
            LessonMatching();
            if (args.Length > 0) InstalledData(args[0], args.Length > 1 ? args[1] : null);
            Console.WriteLine($"PASS: {assertions} assertions, using actual game model assemblies.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
