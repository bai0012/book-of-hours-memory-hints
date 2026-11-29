// Name derived by the game's DLL loader from synopsis.json's name.
public static class AspectIntersectionFilterNative
{
    public static void Initialise()
    {
        try { AspectIntersectionFilter.Plugin.Initialise(); }
        catch (System.Exception error)
        {
            UnityEngine.Debug.LogError("[Aspect Intersection Filter] Native initialisation failed: " + error);
        }
    }
}
