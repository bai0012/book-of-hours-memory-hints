// Development-only integration probe. Never distribute this assembly to players.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using SecretHistories.Core;
using SecretHistories.Commands;
using SecretHistories.Entities;
using SecretHistories.Enums;
using SecretHistories.Logic;
using SecretHistories.Services;
using SecretHistories.Spheres;
using SecretHistories.UI;
using SecretHistories.UI.Aspects;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BookMemoryHintsProbe
{
    public static void Initialise()
    {
        var host = new GameObject("Memory Hints Runtime Probe");
        UnityEngine.Object.DontDestroyOnLoad(host);
        host.AddComponent<RuntimeProbe>();
    }
}

public sealed class RuntimeProbe : MonoBehaviour
{
    private string GameRoot => Path.GetDirectoryName(Application.dataPath)!;
    private string Output => Path.Combine(GameRoot, "probe-result.txt");
    private int checks;
    private ElementStack? selectedStack;
    private string memoryId = "";
    private ElementStack? investigatedStack;
    private string investigatedMemoryId = "";
    private void Awake()
    {
        // UI-only scene loading bypasses the game's new/load flow. Keep its error scene from
        // unloading the native panel before this probe can inspect it. Never shipped.
        new Harmony("bookofhours.bookmemoryhints.runtimeprobe").Patch(
            AccessTools.Method(typeof(StageHand), nameof(StageHand.LoadInfoScene)),
            prefix: new HarmonyMethod(typeof(RuntimeProbe), nameof(KeepProbeScene)));
        StartCoroutine(Run());
    }
    private static bool KeepProbeScene() => false;
    private void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
        File.AppendAllText(Output, "PASS " + message + "\n");
    }

    private IEnumerator Run()
    {
        File.WriteAllText(Output, "Probe starting. Persistent path: " + Application.persistentDataPath + "\n");
        Check(!AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "BepInEx"),
            "native loader runs without BepInEx assembly");
        Check(FindObjectOfType<BookMemoryHints.Plugin>() != null, "production mod was initialized by the native loader");
        // Test copy must have a different Unity product/company; abort before any UI work otherwise.
        if (!Application.persistentDataPath.Contains("BMH Test"))
        {
            File.AppendAllText(Output, "FAIL: test profile isolation missing\n");
            Application.Quit(1);
            yield break;
        }
        Compendium? compendium = null;
        for (int i = 0; i < 120; i++)
        {
            try
            {
                var candidate = Watchman.Get<Compendium>();
                if (candidate != null && candidate.GetEntitiesAsList<Element>().Count > 2500)
                    compendium = candidate;
            }
            catch { }
            if (compendium != null) break;
            yield return new WaitForSecondsRealtime(1);
        }
        if (compendium == null) { File.AppendAllText(Output, "FAIL no imported Compendium\n"); Application.Quit(1); yield break; }
        yield return new WaitForSecondsRealtime(2);
        // The actual details panel is scene-owned rather than a standalone Resources prefab.
        var sceneLoad = SceneManager.LoadSceneAsync("S4Library", LoadSceneMode.Additive);
        while (!sceneLoad.isDone) yield return null;
        yield return new WaitForSecondsRealtime(2);
        AureateMasterDetailWindow? window = null;
        try
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                File.AppendAllText(Output, $"SCENE {scene.name} loaded={scene.isLoaded} roots={scene.rootCount}\n");
            }
            foreach (var behaviour in Resources.FindObjectsOfTypeAll<MonoBehaviour>().Where(b => b != null
                         && (b.GetType().Name.Contains("MasterDetail") || b.GetType().Name == "AureateNotifier")))
                File.AppendAllText(Output, $"COMPONENT {behaviour.GetType().FullName} {behaviour.GetType().Assembly.Location}, equals={behaviour.GetType()==typeof(AureateMasterDetailWindow)}\n");
            var source = Resources.FindObjectsOfTypeAll<AureateMasterDetailWindow>().FirstOrDefault();
            if (source == null)
            {
                var prefabs = Resources.LoadAll<GameObject>("prefabs");
                File.AppendAllText(Output, "Prefab roots: " + string.Join(",", prefabs.Select(p => p.name)) + "\n");
                source = prefabs.Select(p => p.GetComponentInChildren<AureateMasterDetailWindow>(true)).FirstOrDefault(p => p != null);
            }
            if (source == null) throw new Exception("No native details prefab found");
            var canvasObject = new GameObject("ProbeCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.GetComponent<Canvas>().sortingOrder = 32767;
            window = Instantiate(source, canvasObject.transform, false);
            window.gameObject.SetActive(true);
            var rect = (RectTransform)window.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(1, 1);
            rect.anchoredPosition = new Vector2(-30, -30);
            File.AppendAllText(Output, "Window cloned: " + source.name + "\n");
            var notifier = Watchman.Get<AureateNotifier>();
            if (notifier == null)
            {
                notifier = new GameObject("ProbeNotifier").AddComponent<AureateNotifier>();
                Watchman.Register(notifier);
            }
            AccessTools.Field(typeof(AureateNotifier), "masterDetailWindow").SetValue(notifier, window);
        }
        catch (Exception error) { File.AppendAllText(Output, "FAIL " + error + "\n"); Application.Quit(1); yield break; }
        yield return null;
        yield return null;
        try { Execute(window!, compendium); }
        catch (Exception error) { File.AppendAllText(Output, "FAIL " + error + "\n"); Application.Quit(1); yield break; }
        yield return InvestigationChecks(window!, compendium);
        yield return new WaitForSecondsRealtime(1);
        // Capture the Chinese layout before native language changes can start screen fades.
        SavePreview(window!);
        yield return new WaitForSecondsRealtime(1);
        selectedStack!.SetMutation("mastery.moon", 0, false);
        yield return null;
        yield return null;
        try
        {
            Check(!Frames(window!).Any(f => f.ElementId == memoryId), "selected mutation event removes locked reward");
            selectedStack.SetMutation("mastery.moon", selectedStack.GetAspectsDividedByQuantity(false)["mystery.moon"], false);
        }
        catch (Exception error) { File.AppendAllText(Output, "FAIL " + error + "\n"); Application.Quit(1); yield break; }
        yield return null;
        yield return null;
        try
        {
            Check(Frames(window!).Count(f => f.ElementId == memoryId) == 1, "selected mutation event unlocks reward without reselection");
            Watchman.Get<Concursum>().SetNewCulture(Watchman.Get<Compendium>().GetEntityById<Culture>("en"));
        }
        catch (Exception error) { File.AppendAllText(Output, "FAIL " + error + "\n"); Application.Quit(1); yield break; }
        yield return new WaitForSecondsRealtime(1);
        try
        {
            var english = Watchman.Get<Compendium>().GetEntityById<Element>(memoryId);
            var frame = Frames(window!).Single(f => f.ElementId == memoryId);
            frame.OnPointerEnter(new PointerEventData(EventSystem.current));
            Check(((TMP_Text)AccessTools.Field(typeof(AureateMasterDetailWindow), "aspectDetailLabel").GetValue(window)).text == english.Label,
                "culture event refreshes native preview from current compendium");
            File.AppendAllText(Output, "English memory label: " + english.Label + "\n");
            frame.OnPointerExit(new PointerEventData(EventSystem.current));
            window.ShowDetailable(investigatedStack!);
            Frames(window).Single(f => f.ElementId == investigatedMemoryId).OnPointerEnter(new PointerEventData(EventSystem.current));
            Check(((TMP_Text)AccessTools.Field(typeof(AureateMasterDetailWindow), "aspectDetailLabel").GetValue(window)).text
                == Watchman.Get<Compendium>().GetEntityById<Element>(investigatedMemoryId).Label,
                "investigation memory preview follows English culture without losing discovery");
            window.ShowDetailable(selectedStack!);
            Watchman.Get<Concursum>().SetNewCulture(Watchman.Get<Compendium>().GetEntityById<Culture>("zh-hans"));
        }
        catch (Exception error) { File.AppendAllText(Output, "FAIL " + error + "\n"); Application.Quit(1); yield break; }
        yield return new WaitForSecondsRealtime(1);
        try
        {
            var chinese = Watchman.Get<Compendium>().GetEntityById<Element>(memoryId);
            Frames(window!).Single(f => f.ElementId == memoryId).OnPointerEnter(new PointerEventData(EventSystem.current));
            Check(((TMP_Text)AccessTools.Field(typeof(AureateMasterDetailWindow), "aspectDetailLabel").GetValue(window)).text == chinese.Label,
                "switching language back refreshes preview");
            File.AppendAllText(Output, "Chinese memory label: " + chinese.Label + "\n");
            window.ShowDetailable(investigatedStack!);
            Frames(window).Single(f => f.ElementId == investigatedMemoryId).OnPointerEnter(new PointerEventData(EventSystem.current));
            Check(((TMP_Text)AccessTools.Field(typeof(AureateMasterDetailWindow), "aspectDetailLabel").GetValue(window)).text
                == Watchman.Get<Compendium>().GetEntityById<Element>(investigatedMemoryId).Label,
                "investigation memory preview follows Chinese culture without losing discovery");
        }
        catch (Exception error) { File.AppendAllText(Output, "FAIL " + error + "\n"); Application.Quit(1); yield break; }
        yield return new WaitForSecondsRealtime(1);
        try
        {
            var expectedAspects = investigatedStack!.GetAspectsDividedByQuantity(false)
                .Where(p => !compendium.GetEntityById<Element>(p.Key).IsHidden).Select(p => p.Key)
                .Concat(new[] { investigatedMemoryId }).OrderBy(id => id).ToArray();
            var display = (AureateAspectsDisplay)AccessTools.Field(typeof(AureateMasterDetailWindow), "aspectsPresentDisplay").GetValue(window);
            Check(display.GetComponentsInChildren<AureateElementFrame>().Select(f => f.ElementId).OrderBy(id => id).SequenceEqual(expectedAspects),
                "settled furniture UI contains only its own aspects and unlocked memory");
            SavePreview(window!, "probe-investigation-preview.png");
        }
        catch (Exception error) { File.AppendAllText(Output, "FAIL " + error + "\n"); Application.Quit(1); yield break; }
        yield return new WaitForSecondsRealtime(2);
        File.AppendAllText(Output, $"COMPLETE {checks} runtime checks\n");
        Application.Quit(0);
    }

    private void Execute(AureateMasterDetailWindow window, Compendium compendium)
    {
        var book = compendium.GetEntitiesAsList<Element>().First(e => e.Aspects.AspectValue("readable") > 0
            && e.XTriggers.ContainsKey("reading.moon") && !e.IsHidden
            && compendium.GetEntityById<Element>(e.XTriggers["reading.moon"].Single().Id).Aspects.AspectValue("numen") == 0);
        var stack = new ElementStack("runtime-probe", book, 1, Timeshadow.CreateTimelessShadow(), Context.Unknown());
        var display = (AureateAspectsDisplay)AccessTools.Field(typeof(AureateMasterDetailWindow), "aspectsPresentDisplay").GetValue(window);
        List<AureateElementFrame> Frames() => (List<AureateElementFrame>)AccessTools.Field(typeof(AureateAspectsDisplay), "currentlyDisplayed").GetValue(display);
        var memory = compendium.GetEntityById<Element>(book.XTriggers["reading.moon"].Single().Id);
        selectedStack = stack;
        memoryId = memory.Id;
        window.ShowDetailable(stack);
        Check(!Frames().Any(f => f.ElementId == memory.Id), "unread book has no memory icon");
        stack.SetMutation("mastery.moon", stack.GetAspectsDividedByQuantity(false)["mystery.moon"], false);
        string before = string.Join(";", stack.GetAspectsDividedByQuantity(false).OrderBy(p => p.Key).Select(p => p.Key + "=" + p.Value));
        window.ShowDetailable(stack);
        Check(Frames().Count(f => f.ElementId == memory.Id) == 1, "mastered book has one native memory icon");
        var frame = Frames().Single(f => f.ElementId == memory.Id);
        Check(((Image)AccessTools.Field(typeof(ElementFrame), "aspectImage").GetValue(frame)).sprite != null,
            "native image is populated");
        window.ShowDetailable(stack);
        Check(!frame.gameObject.activeSelf && Frames().Count(f => f.ElementId == memory.Id) == 1, "same-frame repeated selection disables previous icon");
        frame = Frames().Single(f => f.ElementId == memory.Id);
        frame.OnPointerEnter(new PointerEventData(EventSystem.current));
        string desc = ((TMP_Text)AccessTools.Field(typeof(AureateMasterDetailWindow), "aspectDetailDescription").GetValue(window)).text;
        var row = window.GetComponentInChildren<BookMemoryHints.MemoryAspectRow>();
        var expected = BookMemoryHints.MemoryPreview.VisibleAspects(memory, id => compendium.GetEntityById<Element>(id));
        var glyphs = row.GetComponentsInChildren<AureateElementFrame>();
        Check(glyphs.Length == expected.Count && expected.All(p => glyphs.Any(g => g.ElementId == p.Key)),
            "memory preview renders all visible aspects as native image frames");
        Check(glyphs.All(g => !ResourcesManager.SpriteIsPlaceholder(((Image)AccessTools.Field(typeof(ElementFrame), "aspectImage").GetValue(g)).sprite)),
            "every memory aspect uses a real game sprite");
        Check(glyphs.All(g => ((TMP_Text)AccessTools.Field(typeof(ElementFrame), "quantityText").GetValue(g)).text
            == expected[g.ElementId].ToString()), "native quantity labels match the memory aspect values");
        Check(!desc.Contains(" · "), "description no longer appends text-only aspect list");
        frame.OnPointerEnter(new PointerEventData(EventSystem.current));
        Check(window.GetComponentsInChildren<BookMemoryHints.MemoryAspectRow>(true).Length == 1
            && row.GetComponentsInChildren<AureateElementFrame>().Length == expected.Count
            && glyphs.All(g => !g.gameObject.activeSelf),
            "repeated memory preview reuses one row and disables old glyphs immediately");
        string label = ((TMP_Text)AccessTools.Field(typeof(AureateMasterDetailWindow), "aspectDetailLabel").GetValue(window)).text;
        Check(label == memory.Label, "native hover preview uses current localized memory label");
        frame.OnPointerExit(new PointerEventData(EventSystem.current));
        Check(!row.gameObject.activeSelf, "memory aspect row hides with native preview");
        var ordinary = compendium.GetEntitiesAsList<Element>().First(e => !e.IsHidden && e.Aspects.AspectValue("readable") == 0 && e.Aspects.Count > 0 && !e.IsAspect);
        window.ShowDetailable(new ElementStack("runtime-other", ordinary, 1, Timeshadow.CreateTimelessShadow(), Context.Unknown()));
        Check(!frame.gameObject.activeSelf && !Frames().Any(f => f.ElementId == memory.Id), "non-book switch removes memory icon");
        Check(!row.gameObject.activeSelf, "non-book switch clears memory aspect row");
        Check(before == string.Join(";", stack.GetAspectsDividedByQuantity(false).OrderBy(p => p.Key).Select(p => p.Key + "=" + p.Value)), "UI did not mutate real book aspects");
        Check(!stack.Mutations.ContainsKey(memory.Id) && !book.Aspects.ContainsKey(memory.Id), "no extra mutation or definition aspect");
        window.ShowDetailable(stack);
        frame = Frames().Single(f => f.ElementId == memory.Id);
        window.HideAll();
        Check(!frame.gameObject.activeSelf, "HideAll clears memory UI");
        window.ShowDetailable(stack);
        Frames().Single(f => f.ElementId == memory.Id).OnPointerEnter(new PointerEventData(EventSystem.current));
    }

    private static List<AureateElementFrame> Frames(AureateMasterDetailWindow window)
    {
        var display = (AureateAspectsDisplay)AccessTools.Field(typeof(AureateMasterDetailWindow), "aspectsPresentDisplay").GetValue(window);
        return (List<AureateElementFrame>)AccessTools.Field(typeof(AureateAspectsDisplay), "currentlyDisplayed").GetValue(display);
    }

    private IEnumerator InvestigationChecks(AureateMasterDetailWindow window, Compendium compendium)
    {
        ProbeOutputSphere? output = null;
        ElementStack? chair = null;
        string chairMemory = "";
        Character? character = null;
        DateTime created = DateTime.UtcNow;
        try
        {
            var stable = Watchman.Get<Stable>();
            if (stable == null) { stable = new GameObject("ProbeStable").AddComponent<Stable>(); Watchman.Register(stable); }
            character = new GameObject("ProbeCharacter").AddComponent<Character>();
            character.ActiveLegacy = compendium.GetEntitiesAsList<Legacy>().First();
            character.SetCreatedAtTime(created);
            AccessTools.Field(typeof(Stable), "_protagonist").SetValue(stable, character);
            output = new GameObject("ProbeOutput").AddComponent<ProbeOutputSphere>();
            chair = output.CreateStack("armchair.grail");
            chairMemory = chair.Element.XTriggers["scrutiny"].Single(m => m.MorphEffect == MorphEffectType.Spawn).Id;
            investigatedStack = chair;
            investigatedMemoryId = chairMemory;
            window.ShowDetailable(chair);
            Check(!Frames(window).Any(f => f.ElementId == chairMemory), "uninvestigated furniture stays locked");
            output.IncreaseElement(chairMemory, 1);
            window.ShowDetailable(chair);
            Check(!Frames(window).Any(f => f.ElementId == chairMemory), "acquiring a memory outside scrutiny does not unlock furniture");
            new ElementStackXTriggerCommand(new AspectsDictionary { ["dist"] = 1 }, output).ExecuteOn(chair);
            window.ShowDetailable(chair);
            Check(!Frames(window).Any(f => f.ElementId == chairMemory), "non-scrutiny effects do not unlock furniture");
            output.SuppressSpawns = true;
            new ElementStackXTriggerCommand(new AspectsDictionary { ["scrutiny"] = 1 }, output).ExecuteOn(chair);
            window.ShowDetailable(chair);
            Check(!Frames(window).Any(f => f.ElementId == chairMemory), "scrutiny without an actual new memory stays locked");
            output.SuppressSpawns = false;
            string before = string.Join(";", chair.GetAspectsDividedByQuantity(false).OrderBy(p => p.Key));
            new ElementStackXTriggerCommand(new AspectsDictionary { ["scrutiny"] = 1 }, output).ExecuteOn(chair);
            Check(before == string.Join(";", chair.GetAspectsDividedByQuantity(false).OrderBy(p => p.Key))
                && !chair.Mutations.ContainsKey(chairMemory), "discovery adds no item aspects or mutations");
        }
        catch (Exception error) { File.AppendAllText(Output, "FAIL investigation " + error + "\n"); Application.Quit(1); yield break; }
        yield return null;
        yield return null;
        try
        {
            Check(Frames(window).Count(f => f.ElementId == chairMemory) == 1, "successful scrutiny refreshes selected furniture without reselection");
            var frame = Frames(window).Single(f => f.ElementId == chairMemory);
            frame.OnPointerEnter(new PointerEventData(EventSystem.current));
            var memory = compendium.GetEntityById<Element>(chairMemory);
            Check(((TMP_Text)AccessTools.Field(typeof(AureateMasterDetailWindow), "aspectDetailLabel").GetValue(window)).text == memory.Label
                && window.GetComponentInChildren<BookMemoryHints.MemoryAspectRow>() != null,
                "furniture memory uses native localized preview and aspect icons");
            var key = BookMemoryHints.DiscoveryStore.CharacterKey(created, character!.ActiveLegacy.Id);
            string path = Path.Combine(Watchman.Get<MetaInfo>().PersistentDataPath, "BookMemoryHints", "discoveries", key + ".json");
            string json = File.ReadAllText(path);
            new ElementStackXTriggerCommand(new AspectsDictionary { ["scrutiny"] = 1 }, output!).ExecuteOn(chair!);
            Check(File.ReadAllText(path) == json, "repeated scrutiny does not rewrite discovered rewards");
            window.ShowDetailable(output!.CreateStack(chair!.EntityId));
            Check(Frames(window).Count(f => f.ElementId == chairMemory) == 1, "other instances of investigated furniture share knowledge");
            var candle = output.CreateStack("candle.aglaophotis");
            string candleMemory = candle.Element.XTriggers["scrutiny"].Single(m => m.MorphEffect == MorphEffectType.Spawn).Id;
            window.ShowDetailable(candle);
            Check(!Frames(window).Any(f => f.ElementId == candleMemory), "different item types remain locked");
            new ElementStackXTriggerCommand(new AspectsDictionary { ["scrutiny"] = 1 }, output).ExecuteOn(candle);
            window.ShowDetailable(candle);
            Check(Frames(window).Count(f => f.ElementId == candleMemory) == 1, "consumable scrutiny memories also unlock");
            var canvas = output.CreateStack("canvas");
            string canvasMemory = canvas.Element.XTriggers["scrutiny"].Single(m => m.MorphEffect == MorphEffectType.Spawn).Id;
            canvas.IsShrouded = true;
            new ElementStackXTriggerCommand(new AspectsDictionary { ["scrutiny"] = 1 }, output).ExecuteOn(canvas);
            canvas.IsShrouded = false;
            window.ShowDetailable(canvas);
            Check(!Frames(window).Any(f => f.ElementId == canvasMemory), "shrouded investigation does not record hidden objects");
            character.SetCreatedAtTime(created.AddTicks(1));
            window.ShowDetailable(chair);
            Check(!Frames(window).Any(f => f.ElementId == chairMemory), "new character cannot inherit previous investigation knowledge");
            character.SetCreatedAtTime(created);
            character.Name = "Renamed librarian";
            var plugin = FindObjectOfType<BookMemoryHints.Plugin>();
            AccessTools.Method(typeof(BookMemoryHints.Plugin), "ForgetDiscoveries").Invoke(plugin, null);
            window.ShowDetailable(chair);
            Check(Frames(window).Count(f => f.ElementId == chairMemory) == 1, "renaming and reloading discovery file retain character knowledge");
            AccessTools.Method(typeof(BookMemoryHints.Plugin), "Invalidate").Invoke(plugin, null);
            window.ShowDetailable(chair);
            Check(Frames(window).Count(f => f.ElementId == chairMemory) == 1, "content cache invalidation preserves discoveries");
            frame = Frames(window).Single(f => f.ElementId == chairMemory);
            window.ShowDetailable(selectedStack!);
            Check(!frame.gameObject.activeSelf && !Frames(window).Any(f => f.ElementId == chairMemory), "switching back to a book clears furniture annotations");
            Frames(window).Single(f => f.ElementId == memoryId).OnPointerEnter(new PointerEventData(EventSystem.current));
        }
        catch (Exception error) { File.AppendAllText(Output, "FAIL investigation " + error + "\n"); Application.Quit(1); }
    }

    private void SavePreview(AureateMasterDetailWindow window, string fileName = "probe-preview.png")
    {
        // Hidden Windows players may return a black screen capture. Render the real canvas
        // explicitly to a texture; this does not depend on foreground-window repainting.
        var canvas = window.GetComponentInParent<Canvas>();
        var camera = new GameObject("ProbeRenderCamera").AddComponent<Camera>();
        camera.enabled = false;
        camera.cullingMask = 1 << 31;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.11f, 0.10f, 0.08f);
        camera.orthographic = true;
        bool focused = fileName == "probe-investigation-preview.png";
        var windowRect = (RectTransform)window.transform;
        Vector2 oldMin = windowRect.anchorMin, oldMax = windowRect.anchorMax, oldPivot = windowRect.pivot, oldPosition = windowRect.anchoredPosition;
        if (focused)
        {
            windowRect.anchorMin = windowRect.anchorMax = windowRect.pivot = new Vector2(0, 1);
            windowRect.anchoredPosition = new Vector2(50, -40);
        }
        var texture = new RenderTexture(focused ? 700 : Screen.width, focused ? 500 : Screen.height, 24);
        camera.targetTexture = texture;
        foreach (var child in canvas.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 31;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1;
        Canvas.ForceUpdateCanvases();
        camera.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = texture;
        var image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
        image.Apply();
        File.WriteAllBytes(Path.Combine(GameRoot, fileName), image.EncodeToPNG());
        RenderTexture.active = previous;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.worldCamera = null;
        camera.targetTexture = null;
        windowRect.anchorMin = oldMin; windowRect.anchorMax = oldMax; windowRect.pivot = oldPivot; windowRect.anchoredPosition = oldPosition;
        Destroy(texture); Destroy(image); Destroy(camera.gameObject);
    }
}

// A bounded output double: run the actual game's XTrigger command, Spawn dispatch,
// self-transform and production Harmony hooks without creating world manifestations.
// Only this development assembly uses these classes; no production logic is patched.
public sealed class ProbeOutputSphere : Sphere
{
    public bool SuppressSpawns;
    public override SphereCategory SphereCategory => SphereCategory.SituationStorage;
    public override void Awake() { }
    public override void OnDestroy() { }
    public ElementStack CreateStack(string id, int quantity = 1)
    {
        var stack = new ElementStack("probe-" + Guid.NewGuid().ToString("N"), Watchman.Get<Compendium>().GetEntityById<Element>(id),
            quantity, Timeshadow.CreateTimelessShadow(), Context.Unknown());
        var token = new GameObject("ProbeToken").AddComponent<ProbeToken>();
        token.Sphere = this;
        AccessTools.Field(typeof(Token), "_payload").SetValue(token, stack);
        stack.SetToken(token);
        ((List<Token>)AccessTools.Field(typeof(Sphere), "_allTokens").GetValue(this)).Add(token);
        return stack;
    }
    public override int IncreaseElement(string elementId, int quantityChange)
    {
        if (SuppressSpawns) return 0;
        CreateStack(elementId, quantityChange);
        return quantityChange;
    }
}

public sealed class ProbeToken : Token
{
    public override void Awake() { }
    public override OccupiesSpaceAs OccupiesSpaceAs() => default;
}
