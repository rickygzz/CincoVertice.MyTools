using System.Text.Json;
using CincoVertice.MyTools.Ui.FileExplorer.Models;

namespace CincoVertice.MyTools.Ui.FileExplorer.Services;

/// <summary>
///     Reads a VS Code file icon theme (Material Icon Theme's dist\material-icons.json, as its release has it) and the
///     user's associations, which come first, in the form of Material Icon Theme's settings:
///     <c>{ "folders": { "build": "dist" }, "files": { "*.mts": "javascript", "hotkeys.cfg": "settings" } }</c>.
///     A folder's icon is named without its "folder-" ("dist" is folder-dist, folder-dist-open when open); a file's
///     key is "*." and an extension, or a whole name. Associations to icons the theme hasn't are left out.
/// </summary>
public static class FileIconThemeReader
{
    private const string FolderPrefix = "folder-";
    private const string OpenSuffix = "-open";
    private const string LightSuffix = "_light";

    private static readonly JsonDocumentOptions _options = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <param name="manifest">The theme's JSON.</param>
    /// <param name="iconsFolder">Where its SVG files are: each icon's is found by its file's name.</param>
    /// <param name="associations">The user's JSON; null or broken for none.</param>
    /// <returns>The theme; null when the manifest isn't one.</returns>
    public static FileIconTheme? Read(string manifest, string iconsFolder, string? associations)
    {
        Dictionary<string, string> paths;
        Names dark;
        Names light;

        try
        {
            using JsonDocument document = JsonDocument.Parse(manifest, _options);
            JsonElement root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("iconDefinitions", out JsonElement definitions)
                || definitions.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            paths = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (JsonProperty definition in definitions.EnumerateObject())
            {
                if (definition.Value.ValueKind == JsonValueKind.Object
                    && definition.Value.TryGetProperty("iconPath", out JsonElement iconPath)
                    && iconPath.ValueKind == JsonValueKind.String
                    && Path.GetFileName(iconPath.GetString()) is { Length: > 0 } file)
                {
                    paths[definition.Name] = Path.Combine(iconsFolder, file);
                }
            }

            dark = Names.Of(root);
            light = dark.Copy();

            if (root.TryGetProperty("light", out JsonElement lightNames) && lightNames.ValueKind == JsonValueKind.Object)
            {
                light.Add(Names.Of(lightNames));
            }
        }
        catch (JsonException)
        {
            return null;
        }

        if (associations is not null)
        {
            AddAssociations(associations, paths, dark, light);
        }

        return new FileIconTheme(paths, dark.Model(), light.Model());
    }

    private static void AddAssociations(
        string associations, Dictionary<string, string> paths, Names dark, Names light)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(associations, _options);

            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            foreach (JsonProperty section in document.RootElement.EnumerateObject())
            {
                bool isFolders = section.Name.Equals("folders", StringComparison.OrdinalIgnoreCase);

                if ((!isFolders && !section.Name.Equals("files", StringComparison.OrdinalIgnoreCase))
                    || section.Value.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                foreach (JsonProperty association in section.Value.EnumerateObject())
                {
                    if (association.Value.ValueKind != JsonValueKind.String
                        || association.Value.GetString() is not string icon
                        || association.Name.Length == 0)
                    {
                        continue;
                    }

                    if (isFolders)
                    {
                        AddFolder(association.Name, icon, paths, dark, light);
                    }
                    else
                    {
                        AddFile(association.Name, icon, paths, dark, light);
                    }
                }
            }
        }
        catch (JsonException)
        {
            // A file being edited by hand that isn't JSON yet: the theme as shipped
        }
    }

    private static void AddFolder(
        string name, string icon, Dictionary<string, string> paths, Names dark, Names light)
    {
        string? closed = paths.ContainsKey(FolderPrefix + icon) ? FolderPrefix + icon
            : paths.ContainsKey(icon) ? icon
            : null;

        if (closed is null)
        {
            return;
        }

        string open = paths.ContainsKey(closed + OpenSuffix) ? closed + OpenSuffix : closed;
        dark.Folders[name] = closed;
        dark.OpenFolders[name] = open;
        light.Folders[name] = LightOf(closed, paths);
        light.OpenFolders[name] = LightOf(open, paths);
    }

    private static void AddFile(string key, string icon, Dictionary<string, string> paths, Names dark, Names light)
    {
        if (!paths.ContainsKey(icon))
        {
            return;
        }

        bool isExtension = key.StartsWith("*.", StringComparison.Ordinal);
        string name = isExtension ? key[2..] : key;

        if (name.Length == 0)
        {
            return;
        }

        (isExtension ? dark.Extensions : dark.FileNames)[name] = icon;
        (isExtension ? light.Extensions : light.FileNames)[name] = LightOf(icon, paths);
    }

    private static string LightOf(string icon, Dictionary<string, string> paths) =>
        paths.ContainsKey(icon + LightSuffix) ? icon + LightSuffix : icon;

    // The names of one part of the manifest, the light part laid over the rest
    private sealed class Names
    {
        public Dictionary<string, string> Folders { get; private init; } = Empty();

        public Dictionary<string, string> OpenFolders { get; private init; } = Empty();

        public Dictionary<string, string> FileNames { get; private init; } = Empty();

        public Dictionary<string, string> Extensions { get; private init; } = Empty();

        public string? Folder { get; private set; }

        public string? OpenFolder { get; private set; }

        public string? File { get; private set; }

        public static Names Of(JsonElement part) =>
            new()
            {
                Folders = MapOf(part, "folderNames"),
                OpenFolders = MapOf(part, "folderNamesExpanded"),
                FileNames = MapOf(part, "fileNames"),
                Extensions = MapOf(part, "fileExtensions"),
                Folder = TextOf(part, "folder"),
                OpenFolder = TextOf(part, "folderExpanded"),
                File = TextOf(part, "file"),
            };

        public Names Copy() =>
            new()
            {
                Folders = new(Folders, StringComparer.OrdinalIgnoreCase),
                OpenFolders = new(OpenFolders, StringComparer.OrdinalIgnoreCase),
                FileNames = new(FileNames, StringComparer.OrdinalIgnoreCase),
                Extensions = new(Extensions, StringComparer.OrdinalIgnoreCase),
                Folder = Folder,
                OpenFolder = OpenFolder,
                File = File,
            };

        public void Add(Names over)
        {
            AddTo(Folders, over.Folders);
            AddTo(OpenFolders, over.OpenFolders);
            AddTo(FileNames, over.FileNames);
            AddTo(Extensions, over.Extensions);
            Folder = over.Folder ?? Folder;
            OpenFolder = over.OpenFolder ?? OpenFolder;
            File = over.File ?? File;
        }

        public FileIconNamesModel Model() =>
            new(Folders, OpenFolders, FileNames, Extensions, Folder, OpenFolder ?? Folder, File);

        private static Dictionary<string, string> Empty() => new(StringComparer.OrdinalIgnoreCase);

        private static void AddTo(Dictionary<string, string> names, Dictionary<string, string> over)
        {
            foreach ((string name, string icon) in over)
            {
                names[name] = icon;
            }
        }

        private static Dictionary<string, string> MapOf(JsonElement part, string property)
        {
            Dictionary<string, string> names = Empty();

            if (part.TryGetProperty(property, out JsonElement map) && map.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty entry in map.EnumerateObject())
                {
                    if (entry.Value.ValueKind == JsonValueKind.String)
                    {
                        names[entry.Name] = entry.Value.GetString()!;
                    }
                }
            }

            return names;
        }

        private static string? TextOf(JsonElement part, string property) =>
            part.TryGetProperty(property, out JsonElement text) && text.ValueKind == JsonValueKind.String
                ? text.GetString()
                : null;
    }
}
