// Development-only native integration fixture. Never include in player packages.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AspectIntersectionFilter;
using HarmonyLib;
using SecretHistories.Core;
using SecretHistories.Entities;
using SecretHistories.Enums;
using SecretHistories.Logic;
using SecretHistories.Manifestations;
using SecretHistories.Services;
using SecretHistories.Spheres;
using SecretHistories.UI;
using SecretHistories.UI.Aspects;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class AspectIntersectionFilterProbe
{
    public static void Initialise()
    {
        var host = new GameObject("Aspect Filter Probe");
        UnityEngine.Object.DontDestroyOnLoad(host);
        host.AddComponent<AspectProbe>();
    }
}

public sealed class AspectProbe : MonoBehaviour
{
    private string Root => Path.GetDirectoryName(Application.dataPath)!;
    private string Output => Path.Combine(Root, "aspect-filter-result.txt");
    private int checks;
    private AspectSelection Selection => (AspectSelection)AccessTools.Field(typeof(Plugin), "Selection").GetValue(FindObjectOfType<Plugin>());
    private void Awake()
    {
        // UI-only fixture bypasses normal new/load flow. Do not ship this error-scene suppression.
        new Harmony("bookofhours.aspectfilter.probe").Patch(AccessTools.Method(typeof(StageHand), nameof(StageHand.LoadInfoScene)),
            prefix: new HarmonyMethod(typeof(AspectProbe), nameof(KeepScene)));
        StartCoroutine(SafeRun());
    }
    private static bool KeepScene() => false;
    private void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
        File.AppendAllText(Output, "PASS " + message + "\n"); checks++;
    }
    private IEnumerator SafeRun()
    {
        File.WriteAllText(Output, "Profile: " + Application.persistentDataPath + "\n");
        var run = Run();
        while (true)
        {
            object? next = null;
            bool more = false;
            try { more = run.MoveNext(); if (more) next = run.Current; }
            catch (Exception error) { File.AppendAllText(Output, "FAIL " + error + "\n"); Application.Quit(1); yield break; }
            if (!more) break;
            yield return next;
        }
    }

    private IEnumerator Run()
    {
        Check(Application.persistentDataPath.Contains("BMH Test"), "isolated profile, original saves never loaded");
        Check(FindObjectOfType<Plugin>() != null, "native loader initialises production mod");
        Check(!AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "BepInEx"), "no BepInEx");
        Compendium? compendium = null;
        for (int i = 0; i < 120 && compendium == null; i++)
        {
            try { var c = Watchman.Get<Compendium>(); if (c != null && c.GetEntitiesAsList<Element>().Count > 2500) compendium = c; } catch { }
            if (compendium == null) yield return new WaitForSecondsRealtime(1);
        }
        Check(compendium != null, "current game content imported");
        var load = SceneManager.LoadSceneAsync("S4Library", LoadSceneMode.Additive);
        while (!load.isDone) yield return null;
        yield return new WaitForSecondsRealtime(2);
        var canvas = new GameObject("Aspect filter fixture", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 80;
        var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        var world = new GameObject("AspectProbeWorld").AddComponent<AspectProbeWorld>();
        world.transform.SetParent(canvas.transform, false);
        world.GoverningSphereSpec = new SphereSpec(typeof(Sphere), "aspectprobe.world");
        Watchman.Get<HornedAxe>().RegisterSphere(world);
        var elements = compendium!.GetEntitiesAsList<Element>().Where(e => !e.IsAspect && !e.IsHidden && !e.Metafictional).ToList();
        var bothElement = elements.First(e => e.Aspects.AspectValue("forge") > 0 && e.Aspects.AspectValue("tool") > 0);
        var forgeElement = elements.First(e => e.Aspects.AspectValue("forge") > 0 && e.Aspects.AspectValue("tool") == 0 && e.Aspects.AspectValue("memory") > 0);
        var toolElement = elements.First(e => e.Aspects.AspectValue("forge") == 0 && e.Aspects.AspectValue("tool") > 0);
        var emptyElement = elements.First(e => e.Aspects.AspectValue("forge") == 0 && e.Aspects.AspectValue("tool") == 0 && e.Aspects.AspectValue("memory") > 0);
        var both = world.Create(bothElement, canvas.transform, new Vector2(-530, 100));
        var forge = world.Create(forgeElement, canvas.transform, new Vector2(-180, 100));
        var tool = world.Create(toolElement, canvas.transform, new Vector2(170, 100));
        var neither = world.Create(emptyElement, canvas.transform, new Vector2(520, 100), 10);
        var book = world.Create(elements.First(e => e.Aspects.AspectValue("readable") > 0), canvas.transform, new Vector2(-350, -220), type: typeof(BookManifestation));
        var physical = world.Create(bothElement, canvas.transform, new Vector2(100, -220), type: typeof(ThingManifestation));
        var hidden = world.Create(bothElement, canvas.transform, new Vector2(500, -220));
        ((ElementStack)hidden.Payload).IsShrouded = true;
        ((ElementStack)book.Payload).SetMutation("forge", 1, false);
        ((ElementStack)book.Payload).SetMutation("tool", 1, false);
        string initial = Signature(both) + Signature(forge) + Signature(tool) + Signature(neither) + Signature(book) + Signature(physical);
        var title = Label(canvas.transform, "Middle-click Forge + Tool / 铸 + 工具", new Vector2(0, 420), 34);
        var clicked = Watchman.Get<PrefabFactory>().CreateLocallyFromFolder<AureateElementFrame>(canvas.transform, "AspectsDisplay");
        clicked.transform.localPosition = new Vector3(-80, 330, 0);
        clicked.PopulateDisplay(compendium.GetEntityById<Element>("forge"), 6);
        clicked.SetSpacerVisibility(false);
        var second = Watchman.Get<PrefabFactory>().CreateLocallyFromFolder<AureateElementFrame>(canvas.transform, "AspectsDisplay");
        second.transform.localPosition = new Vector3(80, 330, 0);
        second.PopulateDisplay(compendium.GetEntityById<Element>("tool"), 1); second.SetSpacerVisibility(false);
        yield return null;
        DumpPointerRoute(clicked);
        var background = Watchman.Get<CameraDragRect>();
        Check(background != null && background!.GetComponent<BackgroundCancel>() != null, "real camera background receives owned empty-click handler");
        var image = Art(both);
        var originalMaterial = image.material;
        var originalColor = image.color;
        Click(clicked);
        yield return null; yield return null;
        Check(Selection.Count == 1 && Marked(both) && Marked(forge) && !Marked(tool), "native icon middle click selects Forge presence, regardless of shown six");
        Click(second);
        yield return null; yield return null;
        Check(Selection.Count == 2 && Marked(both) && !Marked(forge) && !Marked(tool) && !Marked(neither), "native middle clicks combine Forge AND Tool");
        Check(Marked(book) && Marked(physical), "native book and physical manifestations receive owned outlines");
        Check(!Marked(hidden), "shrouded item is not revealed");
        Check(image.material == originalMaterial && image.color == originalColor, "original artwork material and colour unchanged");
        Check(Art(both).GetComponentsInChildren<ArtworkOutline>().All(o => !o.GetComponent<AspectBorder>().raycastTarget), "owned outline never intercepts item clicks");
        Check(GameObject.Find("Aspect filter status") == null, "filter adds no condition bar or extra panel");
        var icon = ((Image)AccessTools.Field(typeof(ElementFrame), "aspectImage").GetValue(second)).gameObject;
        Check(ExecuteEvents.GetEventHandler<IPointerClickHandler>(icon).GetComponent<Button>() != null,
            "real native icon route targets child Button rather than parent ElementFrame");
        second.OnPointerEnter(new PointerEventData(EventSystem.current));
        Check(!(bool)AccessTools.Field(typeof(AureateElementFrame), "cyclingPulse").GetValue(second), "active filter keeps native tooltip without repeating single-aspect pulses");
        second.OnPointerExit(new PointerEventData(EventSystem.current));
        Click(second, PointerEventData.InputButton.Left); Click(second, PointerEventData.InputButton.Right); Click(second, dragging: true);
        Check(Selection.Count == 2, "left/right and dragging icons do not toggle criteria");
        new GameObject("Forwarded click catcher").AddComponent<ClickCatcher>().OnPointerClick(new PointerEventData(EventSystem.current)
            { button = PointerEventData.InputButton.Left, pointerPressRaycast = new RaycastResult { gameObject = icon } });
        Check(Selection.Count == 2, "forwarded aspect click is not mistaken for empty-space cancel");
        var unrelated = new GameObject("Unrelated native button").AddComponent<Button>();
        unrelated.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Middle });
        Check(Selection.Count == 2, "middle-click unrelated buttons leaves filter unchanged");
        ((ElementStack)neither.Payload).SetMutation("forge", 1, false);
        ((ElementStack)neither.Payload).SetMutation("tool", 1, false);
        yield return null; yield return null;
        Check(Marked(neither), "previous nonmatch enters results after native mutation event");
        ((ElementStack)neither.Payload).SetMutation("tool", 0, false);
        yield return null; yield return null;
        Check(!Marked(neither), "losing one requirement removes owned outline immediately");
        Click(second); yield return null; yield return null;
        Check(Selection.Count == 1 && Marked(forge), "repeated middle click removes only Tool");
        Click(second); yield return null; yield return null;
        Check(Selection.Count == 2 && !Marked(forge), "re-adding requirement restores intersection");
        var added = world.Create(bothElement, canvas.transform, new Vector2(520, -220));
        Watchman.Get<HornedAxe>().OnAnySphereChanged(new SecretHistories.Events.SphereChangedArgs(world, Context.Unknown()));
        yield return null; yield return null;
        Check(Marked(added), "newly created item appears through catalogue event");
        AspectProbeWorld.Remove(world, added);
        Watchman.Get<HornedAxe>().OnAnySphereChanged(new SecretHistories.Events.SphereChangedArgs(world, Context.Unknown()));
        yield return null; yield return null;
        Check(!Marked(added), "removed item loses its outline");
        Destroy(added.gameObject);
        Watchman.Get<Concursum>().SetNewCulture(compendium.GetEntityById<Culture>("en"));
        yield return new WaitForSecondsRealtime(2);
        Check(Selection.Count == 2 && Marked(both) && !Marked(forge), "English language refresh preserves intersection");
        SavePreview(canvas, "aspect-filter-preview-en.png");
        Watchman.Get<Concursum>().SetNewCulture(Watchman.Get<Compendium>().GetEntityById<Culture>("zh-hans"));
        yield return new WaitForSecondsRealtime(2);
        Check(Selection.Count == 2 && Marked(both) && !Marked(forge), "Chinese language refresh preserves intersection");
        title.font = Font(); title.text = "铸 + 工具：同时满足所有条件";
        SavePreview(canvas, "aspect-filter-preview-zh.png");
        new GameObject("Blank panel probe").AddComponent<ClickCatcher>().OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Right });
        background!.GetComponent<BackgroundCancel>().OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, dragging = true });
        Check(Selection.Count == 2, "right-click background and camera dragging do not clear filter");
        background!.GetComponent<BackgroundCancel>().OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
        Check(Selection.Count == 0 && !Marked(both) && !Marked(book), "left-click real empty background clears markers synchronously");
        yield return null;
        Check(GameObject.Find("Aspect filter status") == null, "clear leaves no extra panel");
        Click(clicked); yield return null; yield return null;
        new GameObject("Blank panel probe").AddComponent<ClickCatcher>().OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
        Check(Selection.Count == 0 && !Marked(both), "native blank UI backdrop also clears");
        Click(clicked); Click(clicked);
        Check(Selection.Count == 0, "removing final criterion clears immediately, including before queued refresh");
        ((ElementStack)neither.Payload).SetMutation("forge", 0, false);
        string after = Signature(both) + Signature(forge) + Signature(tool) + Signature(neither) + Signature(book) + Signature(physical);
        Check(initial == after, "filter leaves actual aspects/quantities untouched");
        Click(clicked); yield return null; yield return null;
        Destroy(FindObjectOfType<Plugin>().gameObject);
        yield return null; yield return null;
        Check(!Marked(both) && background!.GetComponent<BackgroundCancel>() == null, "unload removes own components and graphics");
        Check(image.material == originalMaterial && image.color == originalColor, "native visual state survives filter unload");
        File.AppendAllText(Output, $"COMPLETE {checks} runtime checks\n");
        Application.Quit(0);
    }

    private static TMP_FontAsset Font()
    {
        var culture = Watchman.Get<Compendium>().GetEntityById<Culture>(Watchman.Get<Config>().GetConfigValue("Culture"));
        return Watchman.Get<LanguageManager>().GetFont(LanguageManager.eFontStyle.BodyText, culture.FontScript);
    }

    private void DumpPointerRoute(ElementFrame frame)
    {
        foreach (var es in Resources.FindObjectsOfTypeAll<EventSystem>())
        {
            File.AppendAllText(Output, $"INPUT system={es.name} active={es.isActiveAndEnabled} current={es.currentInputModule?.GetType().FullName}\n");
            foreach (var module in es.GetComponents<BaseInputModule>())
            {
                File.AppendAllText(Output, $"INPUT module={module.GetType().FullName} enabled={module.isActiveAndEnabled}\n");
                foreach (string name in new[] { "leftClick", "rightClick", "middleClick", "point", "actionsAsset" })
                {
                    var value = module.GetType().GetProperty(name)?.GetValue(module, null);
                    var action = value?.GetType().GetProperty("action")?.GetValue(value, null);
                    File.AppendAllText(Output, $"INPUT {name}={value} action={action} enabled={action?.GetType().GetProperty("enabled")?.GetValue(action, null)}\n");
                }
            }
        }
        foreach (var t in frame.GetComponentsInChildren<Transform>(true))
            File.AppendAllText(Output, $"FRAME {t.name} active={t.gameObject.activeInHierarchy} components={string.Join(",", t.GetComponents<Component>().Select(c => c?.GetType().FullName))} raycast={t.GetComponent<Graphic>()?.raycastTarget} handler={ExecuteEvents.GetEventHandler<IPointerClickHandler>(t.gameObject)?.name}\n");
    }
    private static TMP_Text Label(Transform parent, string text, Vector2 pos, int size)
    {
        var host = new GameObject("Probe label", typeof(RectTransform), typeof(TextMeshProUGUI));
        host.transform.SetParent(parent, false);
        var rect = host.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(1400, 65); rect.anchoredPosition = pos;
        var label = host.GetComponent<TextMeshProUGUI>(); label.font = Font(); label.text = text; label.fontSize = size;
        label.color = UIStyle.gold; label.alignment = TextAlignmentOptions.Center;
        return label;
    }
    private static string Signature(Token token) => token.Quantity + ":" + string.Join(";", token.GetAspects(false).Where(p => p.Value != 0).OrderBy(p => p.Key).Select(p => p.Key + "=" + p.Value));
    private static Image Art(Token token) => (Image)AccessTools.Field(token.GetManifestation() is BookManifestation ? typeof(BookManifestation) : token.GetManifestation() is PhysicalManifestation ? typeof(PhysicalManifestation) : typeof(CardManifestation),
        token.GetManifestation() is BookManifestation ? "frontCoverImage" : "artwork").GetValue(token.GetManifestation());
    private static bool Marked(Token token) => token.GetComponentsInChildren<ArtworkOutline>(true).Any(o => o.gameObject.activeSelf);
    private static void Click(ElementFrame frame, PointerEventData.InputButton button = PointerEventData.InputButton.Middle, bool dragging = false)
    {
        var icon = ((Image)AccessTools.Field(typeof(ElementFrame), "aspectImage").GetValue(frame)).gameObject;
        var hit = new RaycastResult { gameObject = icon };
        // Use Unity's hierarchy dispatch from the actual raycast artwork, not a direct
        // call to frame.OnPointerClick, which bypasses the native child Button.
        ExecuteEvents.ExecuteHierarchy(icon, new PointerEventData(EventSystem.current)
            { button = button, dragging = dragging, pointerPressRaycast = hit, pointerCurrentRaycast = hit }, ExecuteEvents.pointerClickHandler);
    }

    private void SavePreview(Canvas fixture, string name)
    {
        // Render native artwork + native aspect prefabs, not a synthetic UI recreation.
        var camera = new GameObject("Aspect probe camera").AddComponent<Camera>(); camera.enabled = false;
        camera.cullingMask = 1 << 31; camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.11f, 0.10f, 0.08f); camera.orthographic = true;
        var texture = new RenderTexture(1920, 1080, 24); camera.targetTexture = texture;
        var canvases = new[] { fixture };
        foreach (var canvas in canvases)
        {
            foreach (var child in canvas.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 31;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
        }
        Canvas.ForceUpdateCanvases(); camera.Render();
        var previous = RenderTexture.active; RenderTexture.active = texture;
        var pixels = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        pixels.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); pixels.Apply();
        File.WriteAllBytes(Path.Combine(Root, name), pixels.EncodeToPNG()); RenderTexture.active = previous;
        foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
        camera.targetTexture = null; Destroy(texture); Destroy(pixels); Destroy(camera.gameObject);
    }
}

public sealed class AspectProbeWorld : Sphere
{
    public override SphereCategory SphereCategory => SphereCategory.World;
    public override void Awake() { }
    public override void OnDestroy() { }
    public static List<Token> TokensIn(Sphere sphere) => (List<Token>)AccessTools.Field(typeof(Sphere), "_allTokens").GetValue(sphere);
    public static void Remove(Sphere sphere, Token token) => TokensIn(sphere).Remove(token);
    public AspectProbeToken Create(Element element, Transform parent, Vector2 position, int quantity = 1, Type? type = null)
    {
        var host = new GameObject("AspectProbeToken", typeof(RectTransform), typeof(LayoutElement), typeof(CanvasGroup));
        host.transform.SetParent(parent, false); host.transform.localPosition = position;
        var token = host.AddComponent<AspectProbeToken>(); token.Prepare(); token.Sphere = this;
        var stack = new ElementStack("aspectprobe-" + Guid.NewGuid().ToString("N"), element, quantity, Timeshadow.CreateTimelessShadow(), Context.Unknown());
        AccessTools.Field(typeof(Token), "_payload").SetValue(token, stack); stack.SetToken(token);
        var manifestation = Watchman.Get<PrefabFactory>().CreateManifestationPrefab(type ?? typeof(CardManifestation), token.transform);
        AccessTools.Field(typeof(Token), "_manifestation").SetValue(token, manifestation);
        manifestation.Initialise(stack); manifestation.UpdateVisuals(stack, this);
        TokensIn(this).Add(token);
        if (type == typeof(BookManifestation))
        {
            var cover = (RectTransform)AccessTools.Field(typeof(BookManifestation), "frontCover").GetValue(manifestation);
            var spine = (RectTransform)AccessTools.Field(typeof(BookManifestation), "spine").GetValue(manifestation);
            cover.gameObject.SetActive(true); spine.gameObject.SetActive(false);
        }
        return token;
    }
}
public sealed class AspectProbeToken : Token
{
    public override void Awake() { }
    public override OccupiesSpaceAs OccupiesSpaceAs() => default;
    public void Prepare()
    {
        TokenRectTransform = GetComponent<RectTransform>();
        _layoutElement = GetComponent<LayoutElement>(); _canvasGroup = GetComponent<CanvasGroup>();
    }
}
