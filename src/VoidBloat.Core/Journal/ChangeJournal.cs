using System.Text.Json;
using System.Text.Json.Serialization;
using VoidBloat.Core.Reg;

namespace VoidBloat.Core.Journal;

/// <summary>The state of one registry value before VoidBloat changed it. Used to undo the change.</summary>
public sealed record RegistrySnapshot(
    RegHive Hive, string SubKey, string Name, bool Existed, RegType? PreviousType, string? PreviousData);

/// <summary>Everything that was changed for one tweak.</summary>
public sealed record JournalEntry(string TweakId, List<RegistrySnapshot> Snapshots);

/// <summary>One "Apply" operation. Stored as JSON so it survives restarts and crashes.</summary>
public sealed class ApplySession
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.Now;
    public List<JournalEntry> Entries { get; init; } = new();
    public bool Reverted { get; set; }
}

/// <summary>Persists apply sessions as one JSON file each.</summary>
public sealed class ChangeJournal
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _directory;

    public ChangeJournal(string directory)
    {
        _directory = directory;
        Directory.CreateDirectory(directory);
    }

    public void Save(ApplySession session)
    {
        var path = PathFor(session.Id);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(session, Json));
        File.Move(temp, path, overwrite: true); // atomic replace
    }

    public ApplySession? Load(Guid id)
    {
        var path = PathFor(id);
        return File.Exists(path) ? JsonSerializer.Deserialize<ApplySession>(File.ReadAllText(path), Json) : null;
    }

    /// <summary>All sessions, newest first. Corrupt files are ignored.</summary>
    public IReadOnlyList<ApplySession> List()
    {
        var result = new List<ApplySession>();
        foreach (var file in Directory.EnumerateFiles(_directory, "*.json"))
        {
            try
            {
                var s = JsonSerializer.Deserialize<ApplySession>(File.ReadAllText(file), Json);
                if (s is not null) result.Add(s);
            }
            catch (JsonException) { }
            catch (IOException) { }
        }
        return result.OrderByDescending(s => s.Timestamp).ToList();
    }

    private string PathFor(Guid id) => Path.Combine(_directory, id.ToString("N") + ".json");
}
