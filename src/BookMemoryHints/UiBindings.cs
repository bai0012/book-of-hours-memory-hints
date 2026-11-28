using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SecretHistories.UI;
using SecretHistories.UI.Aspects;
using TMPro;

namespace BookMemoryHints;

/// <summary>Verified against SecretHistories.Main.dll 2026.1.f.3. No scene-path lookup.</summary>
internal static class UiBindings
{
    internal static readonly FieldInfo PresentDisplay = Field(typeof(AureateMasterDetailWindow),
        "aspectsPresentDisplay", typeof(AureateAspectsDisplay));
    internal static readonly FieldInfo CurrentDetailable = Field(typeof(AureateMasterDetailWindow),
        "_currentDetailable", typeof(IDetailable));
    internal static readonly FieldInfo DisplayedFrames = Field(typeof(AureateAspectsDisplay),
        "currentlyDisplayed", typeof(List<AureateElementFrame>));
    internal static readonly FieldInfo PreviewDescription = Field(typeof(AureateMasterDetailWindow),
        "aspectDetailDescription", typeof(TextMeshProUGUI));

    internal static void Validate()
    {
        // Force field initializers before applying any patches.
        _ = PresentDisplay;
        _ = CurrentDetailable;
        _ = DisplayedFrames;
        _ = PreviewDescription;
        if (AccessTools.Method(typeof(AureateAspectsDisplay), "DisplayAspect", new[] { typeof(string), typeof(int) }) == null)
            throw new MissingMethodException("AureateAspectsDisplay.DisplayAspect(string,int)");
    }

    private static FieldInfo Field(Type owner, string name, Type expected)
    {
        var field = AccessTools.Field(owner, name);
        if (field == null || field.FieldType != expected)
            throw new MissingFieldException(owner.FullName, name);
        return field;
    }
}
