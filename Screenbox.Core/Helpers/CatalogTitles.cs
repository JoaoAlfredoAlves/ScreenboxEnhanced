using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Screenbox.Core.Helpers;

/// <summary>One tile of the catalog.</summary>
/// <param name="Path">The title's folder, or the file of a video that sits loose in a collection.</param>
/// <param name="IsFile">Whether <paramref name="Path"/> is a file.</param>
/// <param name="Section">The collections the title is in, such as "Animation › Saga", or empty for none.</param>
public sealed record CatalogEntry(string Path, bool IsFile, string Section);

/// <summary>
/// Turns a library of nested folders into a flat list of titles. A folder that holds other titles is a collection and
/// becomes a section; a folder with only videos, seasons or extras is a title. Pure logic with no I/O.
/// </summary>
public static partial class CatalogTitles
{
    private const string SectionSeparator = " › ";

    // "Season 2", "Temp 1", "DARK 3ª Temporada (2020)", "Show S02".
    [GeneratedRegex(@"\b(?:season|temporada|temp)\b\.?\s*\d|\d\s*[ªºa]?\s*\b(?:temporada|temp)\b|\bS\d{1,2}$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SeasonRegex();

    // Folders that only hold a piece of the title above them.
    [GeneratedRegex(@"^(?:epis[oó]dios?|episodes?|ovas?|oads?|legendas?|subs|subtitles|extras?|especiais|specials|samples?|featurettes|bonus|nova pasta|new folder)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PartRegex();

    // What follows the parent's own name: "Saga II", "Saga - 2".
    [GeneratedRegex(@"^[\s\-_.:]*(?:[IVX]{1,4}|\d{1,2})?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NumberSuffixRegex();

    /// <summary>The library's titles, by section and then by name.</summary>
    /// <param name="videoPaths">Every video in the library.</param>
    /// <param name="libraryRoots">The library's own folders.</param>
    public static IReadOnlyList<CatalogEntry> Build(IEnumerable<string> videoPaths, IEnumerable<string> libraryRoots)
    {
        List<Node> roots = libraryRoots.Select(path => path.TrimEnd('\\'))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => new Node(path, path.Substring(path.LastIndexOf('\\') + 1)))
            .ToList();

        // The longest first, so a library folder inside another keeps its own videos.
        List<Node> deepestFirst = roots.OrderByDescending(root => root.Path.Length).ToList();
        foreach (string video in videoPaths)
        {
            Node? node = deepestFirst.FirstOrDefault(root => video.StartsWith(root.Path + '\\', StringComparison.OrdinalIgnoreCase));
            if (node is null) continue;

            string[] parts = video.Substring(node.Path.Length + 1).Split('\\');
            if (parts.Take(parts.Length - 1).Any(part => part.StartsWith(".", StringComparison.Ordinal))) continue;
            foreach (string part in parts.Take(parts.Length - 1))
            {
                if (!node.Folders.TryGetValue(part, out Node? child))
                {
                    node.Folders[part] = child = new Node(node.Path + '\\' + part, part);
                }

                node = child;
            }

            node.Files.Add(video);
        }

        List<CatalogEntry> entries = [];
        foreach (Node root in roots)
        {
            if (root.Files.Count > 0 || root.Folders.Count > 0) Add(root, string.Empty, entries);
        }

        return entries.OrderBy(entry => entry.Section, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(entry => Path.GetFileName(entry.Path), StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>Whether a folder is only part of the title in the folder above it.</summary>
    public static bool IsPart(string name, string parentName)
    {
        string trimmed = name.Trim();
        if (SeriesNameNormalizer.Normalize(trimmed).Length == 0) return true;
        if (SeasonRegex().IsMatch(trimmed) || PartRegex().IsMatch(trimmed)) return true;

        string parent = parentName.Trim();
        return trimmed.StartsWith(parent, StringComparison.OrdinalIgnoreCase)
            && NumberSuffixRegex().IsMatch(trimmed.Substring(parent.Length));
    }

    private static void Add(Node node, string section, List<CatalogEntry> entries)
    {
        List<Node> titles = node.Folders.Values.Where(child => !IsPart(child.Name, node.Name)).ToList();
        if (titles.Count == 0)
        {
            entries.Add(new CatalogEntry(node.Path, false, section));
            return;
        }

        string inside = section.Length == 0 ? node.Name : section + SectionSeparator + node.Name;
        entries.AddRange(node.Files.Select(file => new CatalogEntry(file, true, inside)));
        foreach (Node child in node.Folders.Values) Add(child, inside, entries);
    }

    private sealed class Node(string path, string name)
    {
        public string Path { get; } = path;

        public string Name { get; } = name;

        public Dictionary<string, Node> Folders { get; } = new(StringComparer.OrdinalIgnoreCase);

        public List<string> Files { get; } = [];
    }
}
