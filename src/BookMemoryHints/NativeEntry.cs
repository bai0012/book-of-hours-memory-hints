// The built-in loader derives this global class and DLL name from synopsis.json's name.
public static class BookMemoryHintsNative
{
    public static void Initialise()
    {
        try { BookMemoryHints.Plugin.Initialise(); }
        catch (System.Exception error)
        {
            UnityEngine.Debug.LogError("[Book Memory Hints] Native initialisation failed: " + error);
        }
    }
}
