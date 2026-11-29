// Development-only. Never include this assembly in the player package.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using MemorySourceHighlights;
using SecretHistories.Commands;
using SecretHistories.Core;
using SecretHistories.Entities;
using SecretHistories.Enums;
using SecretHistories.Logic;
using SecretHistories.Manifestations;
using SecretHistories.Services;
using SecretHistories.Spheres;
using SecretHistories.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public static class MemorySourceHighlightsProbe
{
    public static void Initialise() => UnityEngine.Object.DontDestroyOnLoad(new GameObject("Memory Source Probe", typeof(SourceProbe)));
}

public sealed class SourceProbe : MonoBehaviour
{
    private string Output => Path.Combine(Path.GetDirectoryName(Application.dataPath)!, "sources-probe-result.txt");
    private int checks;
    private SourceProbeSlot? testedSlot;
    private Token? testedBook;
    private Token? testedItem;
    private Token? testedLesson;
    private static int NativeClicks;
    private static SphereSpec? LastRequestedSpec;
    private static readonly HashSet<Token> Pulsed = new HashSet<Token>();
    private void Awake()
    {
        var harmony = new Harmony("bookofhours.memorysourcehighlights.probe");
        harmony.Patch(AccessTools.Method(typeof(StageHand), nameof(StageHand.LoadInfoScene)),
            prefix: new HarmonyMethod(typeof(SourceProbe), nameof(KeepScene)));
        harmony.Patch(AccessTools.Method(typeof(Token), nameof(Token.AttentionPls)),
            prefix: new HarmonyMethod(typeof(SourceProbe), nameof(ObservePulse)));
        harmony.Patch(AccessTools.Method(typeof(NullManifestation), nameof(NullManifestation.HandlePointerClick)),
            prefix: new HarmonyMethod(typeof(SourceProbe), nameof(ObserveNativeClick)));
        harmony.Patch(AccessTools.Method(typeof(Meniscate), "FindMatchingElementTokens"),
            prefix: new HarmonyMethod(typeof(SourceProbe), nameof(ObserveSpec)));
        StartCoroutine(Run());
    }
    private static bool KeepScene() => false;
    private static bool ObservePulse(Token __instance)
    {
        if (!(__instance is SourceProbeToken)) return true;
        Pulsed.Add(__instance);
        return false; // Test tokens intentionally have no world manifestation.
    }
    private static void ObserveSpec(SphereSpec forSlotSpec) => LastRequestedSpec = forSlotSpec;
    private static bool ObserveNativeClick(NullManifestation __instance, ref bool __result)
    {
        if (!(__instance is SourceProbeClickSurface)) return true;
        NativeClicks++;
        __result = true; // Bound native-handler passthrough without fake-card movement/UI.
        return false;
    }
    private void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
        checks++;
        File.AppendAllText(Output, "PASS " + message + "\n");
    }
    private IEnumerator Run()
    {
        File.WriteAllText(Output, "Profile: " + Application.persistentDataPath + "\n");
        if (!Application.persistentDataPath.Contains("BMH Test")) { Application.Quit(1); yield break; }
        Compendium? compendium = null;
        for (int i = 0; i < 120; i++)
        {
            try { var c = Watchman.Get<Compendium>(); if (c != null && c.GetEntitiesAsList<Element>().Count > 2500) compendium = c; } catch { }
            if (compendium != null) break;
            yield return new WaitForSecondsRealtime(1);
        }
        if (compendium == null) { File.AppendAllText(Output, "FAIL no compendium\n"); Application.Quit(1); yield break; }
        var scene = SceneManager.LoadSceneAsync("S4Library", LoadSceneMode.Additive);
        while (!scene.isDone) yield return null;
        yield return new WaitForSecondsRealtime(2);
        try { Execute(compendium); }
        catch (Exception error) { File.AppendAllText(Output, "FAIL " + error + "\n"); Application.Quit(1); yield break; }
        foreach (string culture in new[] { "en", "zh-hans" })
        {
            try { Watchman.Get<Concursum>().SetNewCulture(Watchman.Get<Compendium>().GetEntityById<Culture>(culture)); }
            catch (Exception error) { File.AppendAllText(Output, "FAIL " + error + "\n"); Application.Quit(1); yield break; }
            yield return new WaitForSecondsRealtime(1);
            try
            {
                var highlighted = Click(testedSlot!);
                Check(highlighted.Contains(testedBook!) && highlighted.Contains(testedItem!), "source matching survives culture change: " + culture);
                var lessonHighlighted = LessonClick(testedLesson!);
                Check(lessonHighlighted.Contains(testedBook!) && lessonHighlighted.Contains(testedItem!), "lesson shortcut survives culture change: " + culture);
            }
            catch (Exception error) { File.AppendAllText(Output, "FAIL " + error + "\n"); Application.Quit(1); yield break; }
        }
        yield return new WaitForSecondsRealtime(1);
        File.AppendAllText(Output, $"COMPLETE {checks} runtime checks\n");
        Application.Quit(0);
    }

    private void Execute(Compendium compendium)
    {
        Check(FindObjectOfType<Plugin>() != null, "independent production mod loaded through native entry");
        Check(!AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "BepInEx"), "no BepInEx dependency");
        var character = new GameObject("SourceProbeCharacter").AddComponent<Character>();
        character.ActiveLegacy = compendium.GetEntitiesAsList<Legacy>().First();
        character.SetCreatedAtTime(DateTime.UtcNow);
        var stable = Watchman.Get<Stable>();
        if (stable == null) { stable = new GameObject("SourceProbeStable").AddComponent<Stable>(); Watchman.Register(stable); }
        AccessTools.Field(typeof(Stable), "_protagonist").SetValue(stable, character);
        var axe = Watchman.Get<HornedAxe>();
        var world = new GameObject("SourceProbeWorld").AddComponent<SourceProbeWorld>();
        world.GoverningSphereSpec = new SphereSpec(typeof(Sphere), "sourceprobe.world");
        axe.RegisterSphere(world);
        var situation = new Situation(compendium.GetEntityById<Verb>("consider"), "sourceprobe.consider");
        situation.RehydrateState(StateEnum.Unstarted);
        SetOpen(situation, true);
        var skill = compendium.GetEntityById<Element>("s.preliminalmeter");
        var spec = skill.Slots.First(s => s.Essential.AspectValue("memory") > 0 && s.Essential.AspectValue("lesson") == 0);
        spec.MakeActiveInState(StateEnum.Unstarted);
        var target = Slot(situation, spec);
        var skillInput = Slot(situation, new SphereSpec(typeof(Sphere), "sourceprobe.skill") { Label = "Skill", Description = "" });
        SourceProbeWorld.CreateIn(skillInput, skill.Id);
        var lessonSpec = skill.Slots.First(s => s.Essential.AspectValue("lesson") > 0);
        lessonSpec.MakeActiveInState(StateEnum.Unstarted);
        var lessonInput = Slot(situation, lessonSpec);
        var lessonDefinition = compendium.GetEntitiesAsList<Element>().First(e => e.Aspects.AspectValue("lesson") > 0
            && lessonSpec.CheckPayloadAllowedHere(new ElementStack("preview", e, 1, Timeshadow.CreateTimelessShadow(), Context.Unknown())).MatchType == SlotMatchForAspectsType.Okay);
        var lesson = SourceProbeWorld.CreateIn(lessonInput, lessonDefinition.Id);
        var book = world.Create("t.thelocksmithsdreamalightthroughthekeyhole");
        var readable = (ElementStack)book.Payload;
        foreach (var a in readable.Element.Aspects.Where(p => p.Key.StartsWith("mystery.")))
            readable.SetMutation("mastery." + a.Key.Substring(8), a.Value, false);
        var compatibleBook = world.Create(compendium.GetEntitiesAsList<Element>().First(e => e.Aspects.AspectValue("readable") > 0
            && e.XTriggers.Keys.Any(k => k.StartsWith("reading.") && !k.EndsWith(".intro")
                && e.XTriggers[k].Any(m => m.MorphEffect == MorphEffectType.Spawn
                    && spec.CheckPayloadAllowedHere(new ElementStack("preview", compendium.GetEntityById<Element>(m.Id), 1, Timeshadow.CreateTimelessShadow(), Context.Unknown())).MatchType == SlotMatchForAspectsType.Okay))).Id);
        var mastered = (ElementStack)compatibleBook.Payload;
        foreach (var a in mastered.Element.Aspects.Where(p => p.Key.StartsWith("mystery."))) mastered.SetMutation("mastery." + a.Key.Substring(8), a.Value, false);
        var unread = world.Create(mastered.EntityId);
        string memoryId = mastered.Element.XTriggers.Where(k => k.Key.StartsWith("reading.") && !k.Key.EndsWith(".intro"))
            .SelectMany(k => k.Value).First(m => m.MorphEffect == MorphEffectType.Spawn).Id;
        var nativeMemory = world.Create(memoryId);
        var chair = world.Create("armchair.grail"); // Touch has Forge: incompatible with Knock/Rose.
        var matchingItem = compendium.GetEntitiesAsList<Element>().First(e => MemoryResolver.SupportsScrutiny(e.Aspects)
            && e.Aspects.AspectValue("fixed") == 0 && e.XTriggers.ContainsKey("scrutiny")
            && e.XTriggers["scrutiny"].Any(m => m.MorphEffect == MorphEffectType.Spawn
                && spec.CheckPayloadAllowedHere(new ElementStack("preview", compendium.GetEntityById<Element>(m.Id), 1, Timeshadow.CreateTimelessShadow(), Context.Unknown())).MatchType == SlotMatchForAspectsType.Okay));
        var item = world.Create(matchingItem.Id);
        var plugin = FindObjectOfType<Plugin>();
        string before = Signature(readable) + Signature(mastered) + Signature((ElementStack)item.Payload);
        var pulses = Click(target);
        Check(pulses.Contains(nativeMemory), "slot click preserves native highlighting of compatible existing memories");
        Check(pulses.Contains(compatibleBook), "actual slot click also highlights a mastered compatible book");
        Check(!pulses.Contains(unread), "unmastered instance of same book stays dark");
        Check(!pulses.Contains(book), "book whose memory has wrong principles stays dark");
        Check(!pulses.Contains(item) && !pulses.Contains(chair), "uninvestigated items stay dark");
        Check(spec.CheckPayloadAllowedHere(mastered).MatchType != SlotMatchForAspectsType.Okay, "highlighted source book still cannot be inserted into memory slot");

        string profile = Watchman.Get<MetaInfo>().PersistentDataPath;
        string characterKey = DiscoveryStore.CharacterKey(character.DateTimeCreated, character.ActiveLegacy.Id);
        string external = Path.Combine(profile, "BookMemoryHints", "discoveries", characterKey + ".json");
        var imported = new DiscoveryStore(external);
        imported.Record(matchingItem.Id, matchingItem.XTriggers["scrutiny"].Where(m => m.MorphEffect == MorphEffectType.Spawn).Select(m => m.Id));
        string externalJson = File.ReadAllText(external);
        string own = Path.Combine(profile, "MemorySourceHighlights", "discoveries", characterKey + ".json");
        Check(Click(target).Contains(item), "existing Book Memory Hints discoveries are reused through read-only import");
        Check(File.ReadAllText(external) == externalJson && !File.Exists(own), "highlighting never writes imported knowledge or infers a new own record");
        File.Delete(external); // Only the unique synthetic character's file created above.
        Check(!Click(target).Contains(item), "external discovery changes are read on the next click");

        new ElementStackXTriggerCommand(new AspectsDictionary { ["scrutiny"] = 1 }, world).ExecuteOn(item.Payload);
        pulses = Click(target);
        Check(pulses.Contains(item), "successful investigation enables matching item-source highlights");
        Check(!pulses.Contains(chair), "unrelated uninvestigated furniture remains excluded");
        string investigatedMemory = matchingItem.XTriggers["scrutiny"].First(m => m.MorphEffect == MorphEffectType.Spawn).Id;
        Check(new DiscoveryStore(own).Contains(matchingItem.Id, investigatedMemory), "standalone mod persists successful investigation separately");
        AccessTools.Method(typeof(Plugin), "Forget").Invoke(plugin, null);
        Check(Click(target).Contains(item), "discovery survives clearing in-memory caches and reloading its file");
        DateTime created = character.DateTimeCreated;
        character.SetCreatedAtTime(created.AddSeconds(1));
        Check(!Click(target).Contains(item), "another character does not inherit discovered item sources");
        character.SetCreatedAtTime(created);
        character.Name = "Renamed Source Librarian";
        Check(Click(target).Contains(item), "renaming and returning to the character preserve discoveries");
        var shrouded = world.Create(mastered.EntityId);
        var hiddenStack = (ElementStack)shrouded.Payload;
        foreach (var a in mastered.Mutations) hiddenStack.SetMutation(a.Key, a.Value, false);
        hiddenStack.IsShrouded = true;
        Check(!Click(target).Contains(shrouded), "shrouded mastered sources stay dark");
        var lessonPulses = Click(lessonInput);
        Check(!lessonPulses.Contains(compatibleBook) && !lessonPulses.Contains(item), "lesson slot does not trigger source highlights");
        SourceProbeWorld.TokensIn(lessonInput).Remove(lesson);
        Check(!Click(target).Contains(compatibleBook), "removing lesson immediately disables source highlighting");
        SourceProbeWorld.TokensIn(lessonInput).Add(lesson);
        // Two windows can share the same imported SphereSpec. Bind to the clicked
        // physical slot, so another eligible window cannot make this slot eligible.
        var secondSituation = new Situation(compendium.GetEntityById<Verb>("consider"), "sourceprobe.second-consider");
        secondSituation.RehydrateState(StateEnum.Unstarted);
        SetOpen(secondSituation, true);
        var secondTarget = Slot(secondSituation, spec);
        var secondSkillSlot = Slot(secondSituation, new SphereSpec(typeof(Sphere), "second.skill") { Label = "Skill", Description = "" });
        SourceProbeWorld.CreateIn(secondSkillSlot, skill.Id);
        var secondLessonSlot = Slot(secondSituation, lessonSpec);
        SourceProbeWorld.CreateIn(secondLessonSlot, lessonDefinition.Id);
        SetOpen(situation, false);
        Check(!Click(target).Contains(compatibleBook), "closed situation does not retain stale upgrade context");
        Check(Click(secondTarget).Contains(compatibleBook), "second window sharing the same slot definition is evaluated independently");
        SetOpen(situation, true);
        situation.RehydrateState(StateEnum.Ongoing);
        Check(!Click(target).Contains(compatibleBook), "running research does not add sources");
        situation.RehydrateState(StateEnum.Unstarted);
        target.Blocked = true;
        Check(!Click(target).Contains(compatibleBook), "blocked memory slot does not add sources");
        target.Blocked = false;
        var occupied = SourceProbeWorld.CreateIn(target, memoryId);
        Check(!Click(target).Contains(compatibleBook), "occupied memory slot does not add sources");
        SourceProbeWorld.TokensIn(target).Remove(occupied);
        var other = Slot(situation, new SphereSpec(typeof(Sphere), spec.Id) { Label = "Unrelated Memory", Description = "" });
        other.GoverningSphereSpec.Essential["memory"] = 1;
        other.GoverningSphereSpec.MakeActiveInState(StateEnum.Unstarted);
        Check(!Click(other).Contains(compatibleBook), "unrelated slot with the same ID does not inherit upgrade behavior");
        var direct = (List<Token>)AccessTools.Method(typeof(Meniscate), "FindMatchingElementTokens").Invoke(Watchman.Get<Meniscate>(), new object[] { spec });
        Check(!direct.Contains(compatibleBook), "non-click native slot queries never add sources or retain a click scope");
        Check(Click(target).Count(t => t == compatibleBook) == 1, "source tokens are deduplicated");
        Pulsed.Clear();
        target.OnPointerClick(new PointerEventData(EventSystem.current));
        Check(Pulsed.Count == 0, "source pulses share the original native click cooldown");
        Check(before == Signature(readable) + Signature(mastered) + Signature((ElementStack)item.Payload), "highlighting and observation do not add source aspects");
        Check(!mastered.Mutations.ContainsKey(memoryId), "memory hint never becomes a source mutation");
        var copy = new SourceMatcher(new MemoryResolver());
        Check(copy.CanSupply(mastered.Element, mastered.GetAspectsDividedByQuantity(false), false, spec, compendium.GetEntityById<Element>, null), "matcher works independently of the book-details mod");
        var globalLesson = world.Create("x.preliminalmeter");
        int originalClicks = NativeClicks;
        string lessonSignature = Signature((ElementStack)globalLesson.Payload);
        var shortcut = LessonClick(globalLesson);
        Check(shortcut.Contains(nativeMemory) && shortcut.Contains(compatibleBook) && shortcut.Contains(item), "middle-clicking a world lesson highlights existing memories and known sources");
        Check(!shortcut.Contains(book) && !shortcut.Contains(unread) && !shortcut.Contains(shrouded) && !shortcut.Contains(chair), "lesson shortcut retains Power and spoiler filtering");
        Check(NativeClicks == originalClicks, "handled middle click does not enter the native click/double-click/movement handler");
        Check(globalLesson.Sphere == world && globalLesson.Quantity == 1 && lessonSignature == Signature((ElementStack)globalLesson.Payload), "lesson shortcut preserves card location, quantity and aspects");
        var shortcutSpec = LastRequestedSpec!;
        var afterShortcut = (List<Token>)AccessTools.Method(typeof(Meniscate), "FindMatchingElementTokens").Invoke(Watchman.Get<Meniscate>(), new object[] { shortcutSpec });
        Check(!afterShortcut.Contains(compatibleBook), "lesson shortcut scope is cleared before later native queries");
        SetOpen(situation, false); SetOpen(secondSituation, false);
        Check(LessonClick(globalLesson).Contains(compatibleBook), "global lesson shortcut works with no open research window");
        SetOpen(situation, true); SetOpen(secondSituation, true);
        SourceProbeWorld.TokensIn(world).Remove(globalLesson);
        SourceProbeWorld.TokensIn(lessonInput).Add(globalLesson); globalLesson.Sphere = lessonInput;
        Check(LessonClick(globalLesson).Contains(compatibleBook), "lesson inside research supports the same middle-click shortcut");
        SourceProbeWorld.TokensIn(lessonInput).Remove(globalLesson);
        SourceProbeWorld.TokensIn(world).Add(globalLesson); globalLesson.Sphere = world;
        var different = compendium.GetEntitiesAsList<Element>().First(e => e.Aspects.AspectValue("lesson") > 0
            && e.Aspects.AspectValue("lantern") > 0 && e.Aspects.AspectValue("knock") == 0 && e.Aspects.AspectValue("rose") == 0);
        var differentLesson = world.Create(different.Id);
        Check(LessonClick(differentLesson).Contains(book), "shortcut follows clicked lesson Powers instead of the open skill's Powers");
        LessonClick(globalLesson);
        Check(LessonClick(globalLesson, resetCooldown: false).Count == 0, "lesson shortcut shares native highlight cooldown");
        Check(LessonClick(globalLesson, PointerEventData.InputButton.Left).Count == 0 && NativeClicks == originalClicks + 1, "left-click lesson passes through to native behavior without source pulse");
        Check(LessonClick(globalLesson, PointerEventData.InputButton.Right).Count == 0 && NativeClicks == originalClicks + 2, "right-click lesson passes through unchanged");
        Check(LessonClick(compatibleBook).Count == 0 && NativeClicks == originalClicks + 3, "middle-click non-lesson passes through unchanged");
        Check(LessonClick(globalLesson, dragging: true).Count == 0, "dragging does not activate lesson shortcut");
        ((ElementStack)globalLesson.Payload).IsShrouded = true;
        Check(LessonClick(globalLesson).Count == 0, "shrouded lesson does not reveal sources");
        ((ElementStack)globalLesson.Payload).IsShrouded = false;
        testedSlot = target;
        testedBook = compatibleBook;
        testedItem = item;
        testedLesson = globalLesson;
    }
    private static void SetOpen(Situation situation, bool value) => AccessTools.PropertySetter(typeof(Situation), "IsOpen").Invoke(situation, new object[] { value });
    private static string Signature(ElementStack stack) => string.Join(";", stack.GetAspectsDividedByQuantity(false).OrderBy(p => p.Key).Select(p => p.Key + "=" + p.Value));
    private static SourceProbeSlot Slot(Situation owner, SphereSpec spec)
    {
        var slot = new GameObject("SourceProbeSlot").AddComponent<SourceProbeSlot>();
        slot.GoverningSphereSpec = spec;
        slot.Owner(owner);
        ((HashSet<Sphere>)AccessTools.Field(typeof(Situation), "_spheres").GetValue(owner)).Add(slot);
        Watchman.Get<HornedAxe>().RegisterSphere(slot);
        return slot;
    }
    private static HashSet<Token> Click(SourceProbeSlot slot)
    {
        Pulsed.Clear();
        AccessTools.Field(typeof(Meniscate), "suitabilityPulseLastTriggered").SetValue(Watchman.Get<Meniscate>(), -10000f);
        slot.OnPointerClick(new PointerEventData(EventSystem.current));
        return new HashSet<Token>(Pulsed);
    }
    private static HashSet<Token> LessonClick(Token token, PointerEventData.InputButton button = PointerEventData.InputButton.Middle,
        bool dragging = false, bool resetCooldown = true)
    {
        Pulsed.Clear();
        if (resetCooldown) AccessTools.Field(typeof(Meniscate), "suitabilityPulseLastTriggered").SetValue(Watchman.Get<Meniscate>(), -10000f);
        token.OnPointerClick(new PointerEventData(EventSystem.current) { button = button, dragging = dragging, clickCount = 1, clickTime = 10f });
        return new HashSet<Token>(Pulsed);
    }
}

// Bounded test doubles for catalogue contents; original slot click, native search,
// production hooks and Token.AttentionPls dispatch all execute normally.
public sealed class SourceProbeWorld : Sphere
{
    public override SphereCategory SphereCategory => SphereCategory.World;
    public override void Awake() { }
    public override void OnDestroy() { }
    public SourceProbeToken Create(string id) => CreateIn(this, id);
    public static List<Token> TokensIn(Sphere sphere) => (List<Token>)AccessTools.Field(typeof(Sphere), "_allTokens").GetValue(sphere);
    public static SourceProbeToken CreateIn(Sphere sphere, string id, int count = 1)
    {
        var token = new GameObject("SourceProbeToken").AddComponent<SourceProbeToken>();
        var stack = new ElementStack("sourceprobe-" + Guid.NewGuid().ToString("N"), Watchman.Get<Compendium>().GetEntityById<Element>(id), count, Timeshadow.CreateTimelessShadow(), Context.Unknown());
        token.Sphere = sphere;
        AccessTools.Field(typeof(Token), "_manifestation").SetValue(token, new GameObject("SourceProbeClickSurface").AddComponent<SourceProbeClickSurface>());
        AccessTools.Field(typeof(Token), "_payload").SetValue(token, stack);
        stack.SetToken(token);
        TokensIn(sphere).Add(token);
        return token;
    }
    public override int IncreaseElement(string elementId, int quantityChange) { CreateIn(this, elementId, quantityChange); return quantityChange; }
}
public sealed class SourceProbeSlot : ThresholdSphere
{
    public bool Blocked;
    public override void Awake() { }
    public override void Start() { }
    public override void OnDestroy() { }
    public override bool CurrentlyBlockedForDirectionWithAnyReasonExcept(BlockDirection direction, BlockReason reason) => Blocked;
    public void Owner(Situation owner) { _container = owner; }
}
public sealed class SourceProbeToken : Token
{
    public override void Awake() { }
    public override OccupiesSpaceAs OccupiesSpaceAs() => default;
}
public sealed class SourceProbeClickSurface : NullManifestation { }
