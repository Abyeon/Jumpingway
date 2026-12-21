using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine;
using Jumpingway.Puzzle.Schemas;

namespace Jumpingway.Services;

public class FixtureService : IAsyncDisposable
{
    private readonly List<Fixture> interiorFixtureCache = [];
    private bool isPreviewingFixtures;
    
    public void LoadFixtures(List<Fixture> fixtures)
    {
        if (!isPreviewingFixtures) CopyCurrentFixtures();

        foreach (var fixture in fixtures)
            LayoutWorld.SetInteriorFixture(fixture.Floor, fixture.Part, 0, fixture.Id);

        isPreviewingFixtures = true;
    }

    public unsafe void PlaceOldFixtures()
    {
        if (!isPreviewingFixtures) return;
        
        isPreviewingFixtures = false;

        if (!Service.PuzzleManager.InPuzzle || !HousingManager.Instance()->IsInside())
        {
            interiorFixtureCache.Clear();
            return;
        }

        foreach (var fixture in interiorFixtureCache)
        {
            LayoutWorld.SetInteriorFixture(fixture.Floor, fixture.Part, 0, fixture.Id, fixture.Stain);
        }
        
        interiorFixtureCache.Clear();
    }
    
    private void CopyCurrentFixtures()
    {
        if (isPreviewingFixtures) return;
        interiorFixtureCache.Clear();

        for (byte i = 0; i < 4; i++)
        {
            var fixtures = GetInteriorFixtures(i);
            if (fixtures.Length == 0) continue;
            interiorFixtureCache.AddRange(fixtures);
        }
    }

    private static unsafe Fixture[] GetInteriorFixtures(byte floorId)
    {
        if (!HousingManager.Instance()->IsInside()) return [];

        var layout = LayoutWorld.Instance()->ActiveLayout;
        if (layout == null) return [];

        var ret = new Fixture[5];
        var floorData = (nint)layout->IndoorAreaData + 0x28 + (floorId * 0x14);
        for (byte i = 0; i < 5; i++)
        {
            var key = *(int*)(byte*)(floorData + (i * 4));
            ret[i] = new Fixture
            {
                Floor = floorId,
                Part = i,
                Id = key,
                Stain = -1
            };
        }

        return ret;
    }

    public async ValueTask DisposeAsync()
    {
        await Service.Framework.Run(PlaceOldFixtures);
    }
}
