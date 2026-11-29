using System.Collections.Generic;
using SecretHistories.Entities;
using SecretHistories.Services;
using SecretHistories.UI;
using SecretHistories.UI.Aspects;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AspectIntersectionFilter;

public sealed class FilterBar : MonoBehaviour, IPointerClickHandler
{
    private TextMeshProUGUI label = null!;
    private RectTransform content = null!;
    private string signature = "";
    internal void Invalidate() => signature = "";

    internal static FilterBar Create()
    {
        var host = new GameObject("Aspect filter status", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(host);
        var canvas = host.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = host.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var panel = Rect("Filter", host.transform);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0);
        panel.pivot = new Vector2(0.5f, 0);
        panel.anchoredPosition = new Vector2(0, 24);
        panel.sizeDelta = new Vector2(760, 108);
        panel.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.075f, 0.055f, 0.96f);
        var border = panel.gameObject.AddComponent<Outline>();
        border.effectColor = UIStyle.gold;
        border.effectDistance = new Vector2(1, -1);
        var bar = panel.gameObject.AddComponent<FilterBar>();
        var title = Rect("Filter summary", panel);
        title.anchorMin = new Vector2(0, 1); title.anchorMax = Vector2.one;
        title.pivot = new Vector2(0.5f, 1); title.sizeDelta = new Vector2(-24, 35);
        bar.label = title.gameObject.AddComponent<TextMeshProUGUI>();
        bar.label.fontSize = 19;
        bar.label.color = UIStyle.gold;
        bar.label.alignment = TextAlignmentOptions.Center;
        bar.label.raycastTarget = false;
        var viewport = Rect("Criteria viewport", panel);
        viewport.anchorMin = Vector2.zero; viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(12, 8); viewport.offsetMax = new Vector2(-12, -38);
        viewport.gameObject.AddComponent<RectMask2D>();
        bar.content = Rect("Criteria", viewport);
        bar.content.anchorMin = Vector2.zero; bar.content.anchorMax = new Vector2(0, 1);
        bar.content.pivot = new Vector2(0, 0.5f);
        bar.content.sizeDelta = Vector2.zero;
        var layout = bar.content.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        layout.spacing = 12;
        bar.content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = panel.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = bar.content;
        scroll.horizontal = true; scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        return bar;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    internal void Show(IReadOnlyList<string> ids, int count)
    {
        string cultureId = Watchman.Get<Config>().GetConfigValue("Culture");
        var culture = Watchman.Get<Compendium>().GetEntityById<Culture>(cultureId);
        label.font = Watchman.Get<LanguageManager>().GetFont(LanguageManager.eFontStyle.BodyText, culture.FontScript);
        label.text = cultureId.StartsWith("zh")
            ? $"同时满足全部性相 · {count} 件   |   中键增减条件 · 左键点空白清除"
            : $"ALL aspects · {count} items   |   Middle-click toggles · Click empty space to clear";
        string next = cultureId + ":" + string.Join(";", ids);
        if (signature != next)
        {
            foreach (Transform child in content) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            foreach (string id in ids)
            {
                // Same prefab, resources, localisation and tooltip as native aspect rows.
                var frame = Watchman.Get<PrefabFactory>().CreateLocallyFromFolder<AureateElementFrame>(content, "AspectsDisplay");
                frame.PopulateDisplay(Watchman.Get<Compendium>().GetEntityById<Element>(id), 1);
                frame.SetSpacerVisibility(false);
            }
            signature = next;
        }
        gameObject.SetActive(true);
    }

    public void OnPointerClick(PointerEventData eventData) => BackgroundCancel.Handle(eventData);
    internal void Remove()
    {
        // This component is on the panel; destroy its dedicated canvas too.
        transform.root.gameObject.SetActive(false);
        Destroy(transform.root.gameObject);
    }
}
