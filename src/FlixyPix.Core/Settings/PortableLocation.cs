using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace FlixyPix.Core;

public sealed record PortableLocation(string Library, string Application, string Volume)
{
    /// <summary>The catalog was searched once for paths into an earlier library folder that no record names.</summary>
    public bool ManagedPathsChecked { get; init; }
}

/// <summary>Apply the longest matching anchor exactly once, including unchanged anchors.</summary>
internal sealed class StoragePathMap
{
    private readonly PathPrefixMapping[] mappings;
    internal StoragePathMap(IEnumerable<PathPrefixMapping> mappings)
    {
        this.mappings = mappings.Select(m =>
        {
            if (!Path.IsPathFullyQualified(m.From) || !Path.IsPathFullyQualified(m.To)) throw new InvalidDataException("Storage anchors must be absolute.");
            return new PathPrefixMapping(Path.GetFullPath(m.From).TrimEnd('\\', '/'), Path.GetFullPath(m.To).TrimEnd('\\', '/'));
        }).DistinctBy(m => m.From, StringComparer.OrdinalIgnoreCase).OrderByDescending(m => m.From.Length).ToArray();
    }
    internal string Map(string path)
    {
        if (!Path.IsPathFullyQualified(path)) return path;
        foreach (var m in mappings)
            if (path.Equals(m.From, StringComparison.OrdinalIgnoreCase) || path.StartsWith(m.From + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || path.StartsWith(m.From + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                return m.From.Equals(m.To, StringComparison.OrdinalIgnoreCase) ? path : m.To + path[m.From.Length..]; // An unchanged anchor keeps the path as it is spelled.
        return path;
    }
    internal string? Optional(string? path) => path == null ? null : Map(path);
    internal bool Rewrite(JsonNode? node, bool manifest = false, bool pathArray = false)
    {
        var changed = false;
        if (node is JsonObject obj) foreach (var pair in obj.ToArray())
        {
            var key = pair.Key.ToLowerInvariant();
            if (key == "extra" && !manifest) continue;
            var isPath = manifest || key is "path" or "directory" or "folder" or "folderprefix" or "thumbnailpath" or "subtitlepath" or "input" or "output";
            if (isPath && pair.Value is JsonValue scalar && scalar.TryGetValue<string>(out var text))
            {
                var mapped = Map(text);
                if (mapped != text) { obj[pair.Key] = mapped; changed = true; }
            }
            else changed |= Rewrite(pair.Value, manifest, manifest || key is "expandedfolders" or "ignoredpaths" or "inputs");
        }
        else if (node is JsonArray array) for (var i = 0; i < array.Count; i++)
            if (pathArray && array[i] is JsonValue scalar && scalar.TryGetValue<string>(out var text))
            {
                var mapped = Map(text);
                if (mapped != text) { array[i] = mapped; changed = true; }
            }
            else changed |= Rewrite(array[i], manifest, pathArray);
        return changed;
    }
}

public sealed partial class CatalogRepository
{
    private const string LocationId = "686b9ac2-46b9-45f3-8758-a82f97ad9e23";
    private const string RelocationCommitId = "686b9ac2-46b9-45f3-8758-a82f97ad9e24";
    internal Action<string>? RelocationCheckpoint { get; set; }
    private string RelocationJournal => Path.Combine(Path.GetDirectoryName(DatabasePath)!, ".relocation-pending");

    public void PreparePortableLocation(string applicationDirectory, bool portable) => PreparePortableLocation(applicationDirectory, portable, CancellationToken.None);

    public void PreparePortableLocation(string applicationDirectory, bool portable, CancellationToken token, Action<string>? mark = null)
    {
        database.Run(token, () =>
        {
            RecoverRelocation();
            var current = new PortableLocation(Path.GetDirectoryName(DatabasePath)!, Path.GetFullPath(applicationDirectory), Path.GetPathRoot(Path.GetFullPath(applicationDirectory))!);
            var previous = ReadLocation();
            var mappings = new List<PathPrefixMapping>();
            if (previous != null)
            {
                mappings.Add(new(previous.Library, current.Library));
                var copied = !LibraryCatalogs.SameDirectory(previous.Library, current.Library)
                    && File.Exists(Path.Combine(previous.Library, "catalog.db"));
                if (portable && !copied) { mappings.Add(new(previous.Application, current.Application)); mappings.Add(new(previous.Volume, current.Volume)); }
            }
            // Catalogs from before the location was recorded never learned their first folder, so a later move kept
            // pointing into it (thumbnails of a takeover in the profile, opened again from a portable copy).
            if (previous?.ManagedPathsChecked != true && FormerLibraryFolder(current.Library) is { } former) mappings.Add(new(former, current.Library));
            current = current with { ManagedPathsChecked = true };
            if (mappings.Any(m => !LibraryCatalogs.SameDirectory(m.From, m.To))) ApplyRelocation(new(mappings), current, token, mark);
            else if (previous != current && (previous?.ManagedPathsChecked != true ||
                !LibraryCatalogs.SameDirectory(previous.Application, current.Application))) WriteLocation(current, null);
            return true;
        });
    }
    public void RelocateLibraryPaths(string previous, string current) => RelocateStoragePaths([new(previous, current)]);
    public void RelocateStoragePaths(IReadOnlyList<PathPrefixMapping> mappings)
    {
        lock (gate)
        {
            RecoverRelocation();
            var map = new StoragePathMap(mappings);
            var location = ReadLocation();
            ApplyRelocation(map, location == null ? null : location with { Library = map.Map(location.Library) });
        }
    }
    // The legacy transition already publishes its complete staging folder atomically.
    internal void RemapManagedLibraryPaths(string previous, string current, CancellationToken token) => ApplyDatabaseRelocation(new([new(previous, current)]), null, null, token);

    /// <summary>The earlier library folder that thumbnails still point into: the parent of their "thumbnails" folder,
    /// when that folder is gone and the same file lies in this library's "thumbnails" folder.</summary>
    private string? FormerLibraryFolder(string library)
    {
        var found = new Dictionary<string, (int Count, string File)>(StringComparer.OrdinalIgnoreCase);
        using (var read = Command("SELECT json_extract(document,'$.thumbnailPath') FROM media WHERE json_extract(document,'$.thumbnailPath') IS NOT NULL", null))
        using (var reader = read.ExecuteReader())
            while (reader.Read())
            {
                if (reader.GetValue(0) is not string path || !Path.IsPathFullyQualified(path)) continue;
                var folder = Path.GetDirectoryName(path);
                if (folder == null || !Path.GetFileName(folder).Equals("thumbnails", StringComparison.OrdinalIgnoreCase) || Path.GetDirectoryName(folder) is not { } origin) continue;
                if (LibraryCatalogs.SameDirectory(origin, library)) continue;
                found[origin] = found.TryGetValue(origin, out var seen) ? (seen.Count + 1, seen.File) : (1, Path.GetFileName(path));
            }
        if (found.Count == 0) return null;
        var (former, (_, file)) = found.MaxBy(pair => pair.Value.Count);
        return !Directory.Exists(Path.Combine(former, "thumbnails")) && File.Exists(Path.Combine(library, "thumbnails", file)) ? former : null;
    }

    private PortableLocation? ReadLocation()
    {
        using var read = Command("SELECT document FROM ui_state WHERE id=$id", null, ("$id", LocationId));
        return read.ExecuteScalar() is string value ? JsonSerializer.Deserialize<PortableLocation>(value) : null;
    }
    private void WriteLocation(PortableLocation location, SqliteTransaction? tx)
    {
        using var write = Command("INSERT INTO ui_state(id,document) VALUES($id,$document) ON CONFLICT(id) DO UPDATE SET document=excluded.document", tx, ("$id", LocationId), ("$document", JsonSerializer.Serialize(location))); write.ExecuteNonQuery();
    }
    private void RecoverRelocation()
    {
        StorageJournal.CleanupCompleted(Path.GetDirectoryName(DatabasePath)!, ".relocation-pending");
        if (!Directory.Exists(RelocationJournal)) return;
        if (StorageJournal.RemoveUninitialized(RelocationJournal)) return;
        var journal = StorageJournal.Open(RelocationJournal, new Dictionary<string, string> { ["library"] = Path.GetDirectoryName(DatabasePath)! });
        using var read = Command("SELECT document FROM ui_state WHERE id=$id", null, ("$id", RelocationCommitId));
        if (read.ExecuteScalar() is string committed && committed == JsonSerializer.Serialize(journal.Id)) journal.Commit();
        else if (!journal.IsCommitting) journal.Discard();
        else throw new InvalidDataException("The relocation journal does not match the catalog commit.");
    }
    private void ApplyRelocation(StoragePathMap map, PortableLocation? location, CancellationToken token = default, Action<string>? mark = null)
    {
        var library = Path.GetDirectoryName(DatabasePath)!;
        var journal = StorageJournal.Begin(RelocationJournal, new Dictionary<string, string> { ["library"] = library }, "relocation");
        journal.Checkpoint = RelocationCheckpoint;
        foreach (var path in ActiveManifests(library))
        {
            token.ThrowIfCancellationRequested();
            // Other JSON files lie in the library too (a takeover keeps its migration report of many MB beside the
            // catalog); only a queue or preview manifest of that size stops the relocation.
            if (new FileInfo(path).Length > MaxManifestBytes)
            {
                if (IsManifestFormat(LeadingFormat(path))) throw new InvalidDataException("An active manifest is too large.");
                continue;
            }
            var bytes = File.ReadAllBytes(path);
            JsonNode? node; try { node = JsonNode.Parse(bytes); } catch (JsonException) { continue; }
            if (node is not JsonObject obj) continue;
            var marker = obj.FirstOrDefault(p => p.Key.Equals("format", StringComparison.OrdinalIgnoreCase)).Value;
            if (marker is not JsonValue value || !value.TryGetValue<string>(out var format) || !IsManifestFormat(format)) continue;
            if (!map.Rewrite(obj, manifest: true)) continue;
            journal.AddFile("library", Path.GetRelativePath(library, path), JsonSerializer.SerializeToUtf8Bytes(obj), true);
        }
        mark?.Invoke("relocation manifests scanned");
        CreateSafetyCopy(Path.Combine(library, "backups"), "paths-" + Guid.NewGuid().ToString("N")[..12]);
        mark?.Invoke("relocation safety copy complete");
        RelocationCheckpoint?.Invoke("prepared");
        ApplyDatabaseRelocation(map, location, journal.Id, token);
        mark?.Invoke("relocation database committed");
        RelocationCheckpoint?.Invoke("database-committed");
        journal.Commit();
        // Interrupted operations leave the journal. The token in the SQLite transaction
        // determines whether to discard preparation or finish publishing staged manifests.
    }
    private const int MaxManifestBytes = 16 * 1024 * 1024;
    private static bool IsManifestFormat(string? format) => format != null && new[] { "flixypix-media-queue", "flixypix-scene-previews" }.Any(f => ProductIdentity.IsFormat(format, f));
    /// <summary>The top-level "format" of a JSON file, read from its first 64 KB; null when it is not there or not JSON.</summary>
    internal static string? LeadingFormat(string path)
    {
        var buffer = new byte[64 * 1024]; int length;
        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) length = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
        var reader = new Utf8JsonReader(buffer.AsSpan(0, length), isFinalBlock: false, state: default);
        try
        {
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject) return null;
            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                var isFormat = reader.GetString()!.Equals("format", StringComparison.OrdinalIgnoreCase);
                if (!reader.Read()) return null;
                if (isFormat) return reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray && !reader.TrySkip()) return null;
            }
        }
        catch (JsonException) { }
        return null;
    }
    private static IEnumerable<string> ActiveManifests(string directory)
    {
        var folder = new DirectoryInfo(directory);
        foreach (var child in folder.EnumerateDirectories())
        {
            if ((child.Attributes & FileAttributes.ReparsePoint) != 0 || child.Name == "backups" ||
                child.Name.StartsWith(".", StringComparison.Ordinal)) continue;
            foreach (var path in ActiveManifests(child.FullName)) yield return path;
        }
        foreach (var file in folder.EnumerateFiles("*.json"))
            if ((file.Attributes & FileAttributes.ReparsePoint) == 0 && file.Extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
                yield return file.FullName;
    }
    // Inspect only the path-bearing fields before materializing a complete media record.
    private static bool MediaPathsChange(JsonElement document, StoragePathMap map)
    {
        bool Changes(JsonElement value) => value.ValueKind == JsonValueKind.String &&
            value.GetString() is { } path && map.Map(path) != path;
        bool PropertyChanges(JsonElement value, string name) => value.ValueKind == JsonValueKind.Object &&
            value.EnumerateObject().Any(property => property.Name.Equals(name, StringComparison.OrdinalIgnoreCase) && Changes(property.Value));
        foreach (var property in document.EnumerateObject())
        {
            switch (property.Name.ToLowerInvariant())
            {
                case "path" or "thumbnailpath" or "subtitlepath" when Changes(property.Value): return true;
                case "contactsheet" when PropertyChanges(property.Value, "sourcePath"): return true;
                case "extra" when property.Value.ValueKind == JsonValueKind.Object &&
                    property.Value.TryGetProperty("archivePath", out var archive) && Changes(archive): return true;
                case "files" when property.Value.ValueKind == JsonValueKind.Array &&
                    property.Value.EnumerateArray().Any(file => PropertyChanges(file, "path")): return true;
            }
        }
        return false;
    }

    private void ApplyDatabaseRelocation(StoragePathMap map, PortableLocation? location, string? commitId, CancellationToken token)
    {
        lock (gate)
        {
            ThrowIfDisposed();
            using var tx = connection.BeginTransaction();
            var changed = new List<(MediaItem Item, bool MainKeyChanged)>();
            var thumbnails = new List<(Guid Id, string Path)>();
            using (var select = Command("SELECT document FROM media", tx)) using (var reader = select.ExecuteReader()) while (reader.Read())
            {
                token.ThrowIfCancellationRequested();
                var json = reader.GetString(0);
                using var document = JsonDocument.Parse(json);
                if (!MediaPathsChange(document.RootElement, map)) continue;
                var item = JsonSerializer.Deserialize<MediaItem>(json, Json)!;
                var path = map.Map(item.Path);
                var thumbnail = map.Optional(item.ThumbnailPath);
                var subtitle = map.Optional(item.SubtitlePath);
                var files = item.Files.Select(file => file with { Path = map.Map(file.Path) }).ToList();
                var sheet = item.ContactSheet;
                var sheetPath = map.Optional(sheet?.SourcePath);
                item.Extra.TryGetValue("archivePath", out var archive);
                var archivePath = map.Optional(archive);
                if (path == item.Path && subtitle == item.SubtitlePath && sheetPath == sheet?.SourcePath &&
                    archivePath == archive && files.SequenceEqual(item.Files))
                {
                    if (thumbnail != item.ThumbnailPath && thumbnail is not null)
                    {
                        if (document.RootElement.TryGetProperty("thumbnailPath", out _)) thumbnails.Add((item.Id, thumbnail));
                        else changed.Add((item with { ThumbnailPath = thumbnail }, false));
                    }
                    continue;
                }
                if (archivePath != archive) item.Extra["archivePath"] = archivePath;
                var updated = item with { Path = path, ThumbnailPath = thumbnail, SubtitlePath = subtitle, Files = files,
                    ContactSheet = sheet is not null && sheetPath != sheet.SourcePath ? sheet with { SourcePath = sheetPath! } : sheet };
                changed.Add((updated, PathKey(path) != PathKey(item.Path)));
            }
            changed.Sort((left, right) => left.Item.Id.CompareTo(right.Item.Id));
            foreach (var (item, mainKeyChanged) in changed)
            {
                if (!mainKeyChanged) continue;
                token.ThrowIfCancellationRequested();
                using var reserve = Command("UPDATE media SET path_key=$key WHERE id=$id", tx, ("$key", "relocation:" + Guid.NewGuid()), ("$id", item.Id.ToString()));
                reserve.ExecuteNonQuery();
            }
            foreach (var (item, _) in changed) { token.ThrowIfCancellationRequested(); UpsertCore(item, tx); }
            // A thumbnail has no bearing on the media path or its versions. Preserve the existing document and indexes.
            using (var write = Command("UPDATE media SET document=json_set(document,'$.thumbnailPath',$path) WHERE id=$id", tx,
                ("$path", ""), ("$id", "")))
            {
                write.Prepare();
                foreach (var (id, path) in thumbnails)
                {
                    token.ThrowIfCancellationRequested();
                    write.Parameters["$path"].Value = path;
                    write.Parameters["$id"].Value = id.ToString();
                    write.ExecuteNonQuery();
                }
            }
            foreach (var source in ReadDocuments<StashSourceProfile>("stash_sources", tx))
            {
                token.ThrowIfCancellationRequested(); var directory = map.Map(source.SourceDirectory);
                var mappings = source.PathMappings.Select(mapping => mapping with { TargetPrefix = map.Map(mapping.TargetPrefix) }).ToList();
                if (directory == source.SourceDirectory && mappings.SequenceEqual(source.PathMappings)) continue;
                var updated = source with { SourceDirectory = directory, PathMappings = mappings, Revision = checked(source.Revision + 1) };
                ValidateStashSource(updated); SaveDocument("stash_sources", source.Id, updated, tx);
            }
            foreach (var table in new[] { "preferences", "ui_state", "saved_searches", "scenes", "bookmarks", "media_assets" })
            {
                var rows = new List<(string Id, string Document)>();
                using (var select = Command("SELECT id,document FROM " + table, tx)) using (var reader = select.ExecuteReader()) while (reader.Read()) rows.Add((reader.GetString(0), reader.GetString(1)));
                foreach (var row in rows)
                {
                    // A cleared value is stored as the document "null" and holds no path.
                    var node = JsonNode.Parse(row.Document); if (node == null) continue;
                    token.ThrowIfCancellationRequested();
                    if (!map.Rewrite(node)) continue;
                    using var update = Command("UPDATE " + table + " SET document=$document WHERE id=$id", tx, ("$document", node.ToJsonString()), ("$id", row.Id)); update.ExecuteNonQuery();
                }
            }
            if (location != null) WriteLocation(location, tx);
            if (commitId != null)
            { using var marker = Command("INSERT INTO ui_state(id,document) VALUES($id,$document) ON CONFLICT(id) DO UPDATE SET document=excluded.document", tx, ("$id", RelocationCommitId), ("$document", JsonSerializer.Serialize(commitId))); marker.ExecuteNonQuery(); }
            token.ThrowIfCancellationRequested(); tx.Commit();
        }
    }
}
