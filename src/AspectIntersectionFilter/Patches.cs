using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SecretHistories.Entities;
using SecretHistories.Services;
using SecretHistories.Spheres;
using SecretHistories.UI;
using SecretHistories.UI.Aspects;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AspectIntersectionFilter;

[HarmonyPatch(typeof(ElementFrame), nameof(ElementFrame.OnPointerClick))]
internal static class AspectClickPatch
{
    private static bool Prefix(ElementFrame __instance, PointerEventData eventData)
        => Handle(__instance, eventData);

    internal static bool Handle(ElementFrame frame, PointerEventData eventData)
    {
        if (eventData == null || eventData.dragging || eventData.button != PointerEventData.InputButton.Middle) return true;
        bool handled = false;
        Plugin.Instance?.Guard("Toggling aspect", () => handled = Plugin.Instance.Toggle(frame, eventData));
        return !handled;
    }
}

// The native artwork sits under a Button. ExecuteEvents chooses that child as the
// click receiver, so a patch on ElementFrame alone never sees real icon clicks.
[HarmonyPatch(typeof(Button), nameof(Button.OnPointerClick))]
internal static class AspectButtonClickPatch
{
    private static bool Prefix(Button __instance, PointerEventData eventData)
    {
        if (eventData == null || eventData.dragging || eventData.button != PointerEventData.InputButton.Middle) return true;
        var frame = __instance.GetComponentInParent<ElementFrame>();
        return frame == null || AspectClickPatch.Handle(frame, eventData);
    }
}

// Native Aureate hover repeatedly pulses the single aspect, which would obscure an AND filter.
// Retain its native tooltip/tint while our filter is active, without starting that pulse.
[HarmonyPatch(typeof(AureateElementFrame), nameof(AureateElementFrame.OnPointerEnter))]
internal static class AspectHoverPatch
{
    private static bool Prefix(AureateElementFrame __instance)
    {
        var plugin = Plugin.Instance;
        if (plugin == null || plugin.Selection.Count == 0) return true;
        bool handled = false;
        plugin.Guard("Showing aspect tooltip", () =>
        {
            var aspect = plugin.FindAspect(__instance.ElementId);
            if (aspect == null) return;
            Watchman.Get<AureateNotifier>().ShowAspectDetails(aspect);
            if (AccessTools.Field(typeof(ElementFrame), "aspectImage").GetValue(__instance) is Image image)
                image.canvasRenderer.SetColor(UIStyle.aspectHover);
            handled = true;
        });
        return !handled;
    }
}

[HarmonyPatch(typeof(CameraDragRect), nameof(CameraDragRect.Awake))]
internal static class CameraBackgroundPatch
{
    private static void Postfix(CameraDragRect __instance) =>
        Plugin.Instance?.Guard("Attaching background click", () => Plugin.Instance.AttachBackground(__instance));
}

[HarmonyPatch(typeof(ClickCatcher), nameof(ClickCatcher.OnPointerClick))]
internal static class BlankPanelPatch
{
    private static void Postfix(PointerEventData eventData) => BackgroundCancel.Handle(eventData);
}

[HarmonyPatch]
internal static class CatalogueChangedPatch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(HornedAxe), nameof(HornedAxe.OnAnySphereChanged));
        yield return AccessTools.Method(typeof(HornedAxe), nameof(HornedAxe.OnTokensChangedForAnySphere));
        yield return AccessTools.Method(typeof(HornedAxe), nameof(HornedAxe.RegisterSphere));
        yield return AccessTools.Method(typeof(HornedAxe), nameof(HornedAxe.DeregisterSphere));
        yield return AccessTools.Method(typeof(Sphere), nameof(Sphere.Shroud));
        yield return AccessTools.Method(typeof(Sphere), nameof(Sphere.Unshroud));
        yield return AccessTools.Method(typeof(Token), nameof(Token.Manifest));
        yield return AccessTools.Method(typeof(Token), nameof(Token.Remanifest));
    }
    private static void Postfix() => Plugin.Instance?.RequestRefresh();
}

[HarmonyPatch]
internal static class ContentChangedPatch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Compendium), nameof(Compendium.OnPostImportFinal));
        yield return AccessTools.Method(typeof(Concursum), nameof(Concursum.SetNewCulture));
    }
    private static void Postfix() => Plugin.Instance?.InvalidateContent();
}

[HarmonyPatch(typeof(Watchman), nameof(Watchman.ForgetEverything))]
internal static class ForgetPatch
{
    private static void Prefix() => Plugin.Instance?.Clear();
}
