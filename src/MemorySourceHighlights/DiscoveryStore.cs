using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MemorySourceHighlights;

/// <summary>Optional, character-scoped knowledge. Never opens or edits a game save.</summary>
public sealed class DiscoveryStore
{
    private readonly Dictionary<string, HashSet<string>> items = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
    private readonly string path;
    private readonly Action<string> warning;
    private bool readOnly;
    private bool reportedFailure;

    public DiscoveryStore(string path, Action<string>? warning = null)
    {
        this.path = path;
        this.warning = warning ?? (_ => { });
        try
        {
            if (!File.Exists(path)) return;
            var document = JObject.Parse(File.ReadAllText(path));
            if ((int?)document["format"] != 1 || !(document["items"] is JObject entries))
                throw new InvalidDataException("Unsupported discovery file format.");
            var loaded = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (!(entry.Value is JArray values) || values.Any(v => v.Type != JTokenType.String))
                    throw new InvalidDataException("Invalid discovery entry.");
                loaded.Add(entry.Key, new HashSet<string>(values.Values<string>().Where(v => !string.IsNullOrEmpty(v))!, StringComparer.Ordinal));
            }
            foreach (var entry in loaded) items.Add(entry.Key, entry.Value);
        }
        catch (Exception ex)
        {
            // Preserve an unreadable/future-format file; session-only discoveries still work.
            readOnly = true;
            Report("Reading discoveries failed; using session-only discoveries and preserving the file", ex);
        }
    }

    public static string CharacterKey(DateTime created, string legacyId)
    {
        if (created == default || string.IsNullOrEmpty(legacyId))
            throw new ArgumentException("A formed character is required.");
        // Both fields are native persisted identity. Name, profession and language can change.
        string identity = created.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture) + "\n" + legacyId;
        using (var hash = SHA256.Create())
            return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(identity))).Replace("-", "").ToLowerInvariant();
    }

    public bool Contains(string itemId, string memoryId) =>
        items.TryGetValue(itemId, out var memories) && memories.Contains(memoryId);

    public bool Record(string itemId, IEnumerable<string> memoryIds)
    {
        bool changed = false;
        foreach (string memoryId in memoryIds.Where(id => !string.IsNullOrEmpty(id)))
        {
            if (!items.TryGetValue(itemId, out var memories))
                items.Add(itemId, memories = new HashSet<string>(StringComparer.Ordinal));
            changed |= memories.Add(memoryId);
        }
        if (changed && !readOnly) Save();
        return changed;
    }

    private void Save()
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var entries = new JObject();
            foreach (var entry in items.OrderBy(p => p.Key, StringComparer.Ordinal))
                entries.Add(entry.Key, new JArray(entry.Value.OrderBy(id => id, StringComparer.Ordinal)));
            string json = new JObject { ["format"] = 1, ["items"] = entries }.ToString(Formatting.Indented);
            File.WriteAllText(temporary, json, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
            else File.Move(temporary, path);
        }
        catch (Exception ex) { Report("Saving discoveries failed; discoveries remain available in this session", ex); }
        finally
        {
            try { if (File.Exists(temporary)) File.Delete(temporary); }
            catch (Exception ex) { Report("Could not remove temporary discovery file", ex); }
        }
    }

    private void Report(string message, Exception error)
    {
        if (reportedFailure) return;
        reportedFailure = true;
        warning(message + ": " + path + "; " + error.Message);
    }
}
