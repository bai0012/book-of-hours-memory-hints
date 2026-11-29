using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SecretHistories.Manifestations;
using SecretHistories.UI;
using UnityEngine;
using UnityEngine.UI;

namespace AspectIntersectionFilter;

/// <summary>Owns only extra graphics; never calls native Highlight/Unhighlight or edits native materials.</summary>
public sealed class ArtworkOutline : MonoBehaviour
{
    private static readonly FieldInfo CardArt = Field(typeof(CardManifestation), "artwork");
    private static readonly FieldInfo BookCover = Field(typeof(BookManifestation), "frontCoverImage");
    private static readonly FieldInfo BookSpine = Field(typeof(BookManifestation), "spineImage");
    private static readonly FieldInfo PhysicalArt = Field(typeof(PhysicalManifestation), "artwork");
    private Image source = null!;
    private AspectBorder overlay = null!;
    private Sprite? lastSprite;
    private bool lastPreserveAspect;

    internal static void Validate() { _ = CardArt; _ = BookCover; _ = BookSpine; _ = PhysicalArt; }
    private static FieldInfo Field(Type owner, string name)
    {
        var field = AccessTools.Field(owner, name);
        if (field == null || field.FieldType != typeof(Image)) throw new MissingFieldException(owner.FullName, name);
        return field;
    }

    internal static IEnumerable<Image> Images(Token token)
    {
        var manifestation = token.GetManifestation();
        if (manifestation is BookManifestation)
        {
            if (BookCover.GetValue(manifestation) is Image cover) yield return cover;
            if (BookSpine.GetValue(manifestation) is Image spine) yield return spine;
        }
        else if (manifestation is CardManifestation && CardArt.GetValue(manifestation) is Image card) yield return card;
        else if (manifestation is PhysicalManifestation && PhysicalArt.GetValue(manifestation) is Image physical) yield return physical;
    }

    internal static ArtworkOutline Create(Image image)
    {
        var host = new GameObject("Aspect filter outline", typeof(RectTransform), typeof(CanvasRenderer), typeof(AspectBorder));
        host.layer = image.gameObject.layer;
        var rect = (RectTransform)host.transform;
        rect.SetParent(image.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var overlay = host.GetComponent<AspectBorder>();
        overlay.color = UIStyle.GetGlowColor(UIStyle.GlowPurpose.Hint);
        overlay.raycastTarget = false;
        overlay.Source = image;
        var component = host.AddComponent<ArtworkOutline>();
        component.source = image;
        component.overlay = overlay;
        component.Sync();
        return component;
    }

    private void LateUpdate() => Sync(); // Only bound artwork state; no catalogue/object scans.
    private void Sync()
    {
        if (source == null) { Remove(); return; }
        overlay.enabled = source.enabled && source.sprite != null && source.color.a > 0;
        overlay.maskable = source.maskable;
        if (lastSprite != source.sprite || lastPreserveAspect != source.preserveAspect)
        {
            lastSprite = source.sprite;
            lastPreserveAspect = source.preserveAspect;
            overlay.SetVerticesDirty();
        }
    }

    internal void Remove()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}

/// <summary>A hollow gold border with a soft outer edge, independent of artwork RGB/material.</summary>
public sealed class AspectBorder : MaskableGraphic
{
    internal Image Source = null!;
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (Source == null || Source.sprite == null) return;
        Rect rect = GetPixelAdjustedRect();
        if (Source.preserveAspect && Source.sprite.rect.height > 0)
        {
            float ratio = Source.sprite.rect.width / Source.sprite.rect.height;
            if (rect.height > 0 && rect.width / rect.height > ratio)
            {
                float width = rect.height * ratio;
                rect.x += (rect.width - width) * rectTransform.pivot.x; rect.width = width;
            }
            else if (ratio > 0)
            {
                float height = rect.width / ratio;
                rect.y += (rect.height - height) * rectTransform.pivot.y; rect.height = height;
            }
        }
        Ring(vh, rect, 0, 2.5f, color, color);
        var transparent = color; transparent.a = 0;
        Ring(vh, rect, 2.5f, 6, color, transparent);
    }

    private static void Ring(VertexHelper vh, Rect r, float inner, float outer, Color inside, Color outside)
    {
        int start = vh.currentVertCount;
        Vector2[] corners = { new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax),
            new Vector2(r.xMax, r.yMax), new Vector2(r.xMax, r.yMin) };
        for (int i = 0; i < 4; i++)
        {
            var direction = new Vector2(i < 2 ? -1 : 1, i == 0 || i == 3 ? -1 : 1);
            vh.AddVert(corners[i] + direction * inner, inside, Vector2.zero);
            vh.AddVert(corners[i] + direction * outer, outside, Vector2.zero);
        }
        for (int i = 0; i < 4; i++)
        {
            int a = start + i * 2, b = start + ((i + 1) % 4) * 2;
            vh.AddTriangle(a, b, a + 1); vh.AddTriangle(a + 1, b, b + 1);
        }
    }
}
