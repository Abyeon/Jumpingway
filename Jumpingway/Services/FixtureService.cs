using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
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
    
    private unsafe void CopyCurrentFixtures()
    {
        if (isPreviewingFixtures) return;
        interiorFixtureCache.Clear();
        
        var layout = LayoutWorld.Instance()->ActiveLayout;
        if (layout == null) return;
        
        ReadOnlySpan<IndoorFloorLayoutData> floorData = new(Unsafe.AsPointer(ref layout->IndoorAreaData->Floor0), 4);
        for (byte i = 0; i < floorData.Length; i++)
        {
            var floor = floorData[i];
            ReadOnlySpan<int> parts = new(&floor, 5);
            for (byte j = 0; j < parts.Length; j++)
            {
                var id = parts[j];
                sbyte stain = -1;
                if (i == 4)
                {
                    stain = (sbyte)layout->IndoorAreaData->ExteriorStains[j];
                }
                
                var fixture = new Fixture
                {
                    Floor = i,
                    Part = j,
                    Id = id,
                    Stain = stain
                };
                
                interiorFixtureCache.Add(fixture);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        await Service.Framework.Run(PlaceOldFixtures);
    }
}
