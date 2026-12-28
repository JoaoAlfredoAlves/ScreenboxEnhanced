using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Screenbox.Core.Helpers;

namespace Screenbox.Core.Tests.Helpers;

public sealed class CatalogTitlesTests
{
    private const string Root = @"D:\Media";

    private static List<string> Build(params string[] videos) =>
        CatalogTitles.Build(videos.Select(video => $@"{Root}\{video}"), [Root])
            .Select(entry => $"{entry.Section}|{entry.Path.Substring(Root.Length).TrimStart('\\')}")
            .ToList();

    [Test]
    public async Task NestedSagas_AreTitlesUnderTheirCollections()
    {
        List<string> entries = Build(
            @"Saga\Classic\1. Sanctuary\Episódios 01 - 73\01.mkv",
            @"Saga\Classic\1. Sanctuary\Episódio Zero\00.mkv",
            @"Saga\Classic\2. North\Episódio 78 ao 99\78.mkv",
            @"Saga\Lost Page\Lost Page I\01.mkv",
            @"Saga\Lost Page\Lost Page II\14.mkv");

        await Assert.That(entries).IsEquivalentTo(new List<string>
        {
            @"Media › Saga|Saga\Lost Page",
            @"Media › Saga › Classic|Saga\Classic\1. Sanctuary",
            @"Media › Saga › Classic|Saga\Classic\2. North",
        });
    }

    [Test]
    public async Task Seasons_AreOneTitle()
    {
        List<string> entries = Build(
            @"Harbor\Harbor\Harbor 6ª Temporada\01.avi",
            @"Harbor\Temp 1\01.mp4",
            @"Night\NIGHT 3ª Temporada (2020) WEB-DL\01.mkv",
            @"Other\01.mkv");

        await Assert.That(entries).IsEquivalentTo(new List<string>
        {
            "Media|Harbor",
            "Media|Night",
            "Media|Other",
        });
    }

    [Test]
    public async Task LooseVideosInACollection_EachGetATile()
    {
        List<string> entries = Build(@"Films\Loose (2003).mkv", @"Films\Kestrel Road (2007)\Kestrel Road.mkv");

        await Assert.That(entries).IsEquivalentTo(new List<string>
        {
            @"Media › Films|Films\Loose (2003).mkv",
            @"Media › Films|Films\Kestrel Road (2007)",
        });
    }

    [Test]
    public async Task ALibraryFolderThatIsOneShow_IsOneTitle()
    {
        List<string> entries = Build(@"Season 1\01.mkv", @"Extras\clip.mkv");

        await Assert.That(entries).IsEquivalentTo(new List<string> { "|" });
    }
}
