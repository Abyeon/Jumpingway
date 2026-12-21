using System;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace Jumpingway.Furniture;

public class FurnitureRowRef
{
    private RowRef<HousingFurniture> furniture;
    private RowRef<HousingYardObject> yardObject;
    public HousingObjectType FurnitureType { get; }

    public FurnitureRowRef(uint id, HousingObjectType type)
    {
        switch (type)
        {
            case HousingObjectType.Furniture:
                furniture = new RowRef<HousingFurniture>(Service.DataManager.Excel, id);
                break;
            case HousingObjectType.YardObject:
                yardObject = new RowRef<HousingYardObject>(Service.DataManager.Excel, id);
                break;
            default:
                throw new ArgumentOutOfRangeException(type.ToString(), "Found unexpected furniture type when creating furniture!");
        }
        
        FurnitureType = type;
    }

    public uint RowId
    {
        get
        {
            return FurnitureType switch
            {
                HousingObjectType.Furniture => furniture.RowId,
                HousingObjectType.YardObject => yardObject.RowId,
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }

    public ushort ModelKey
    {
        get
        {
            return FurnitureType switch
            {
                HousingObjectType.Furniture => furniture.Value.ModelKey,
                HousingObjectType.YardObject => yardObject.Value.ModelKey,
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }

    public string Path
    {
        get
        {
            ushort model = ModelKey;
            return FurnitureType switch
            {
                HousingObjectType.Furniture => $"bgcommon/hou/indoor/general/{model:0000}/asset/fun_b0_m{model:0000}.sgb",
                HousingObjectType.YardObject => $"bgcommon/hou/outdoor/general/{model:0000}/asset/gar_b0_m{model:0000}.sgb",
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }
    
    public byte HousingItemCategory
    {
        get
        {
            return FurnitureType switch
            {
                HousingObjectType.Furniture => furniture.Value.HousingItemCategory,
                HousingObjectType.YardObject => yardObject.Value.HousingItemCategory,
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }

    public UsageType UsageType
    {
        get
        {
            return FurnitureType switch
            {
                HousingObjectType.Furniture => (UsageType)furniture.Value.UsageType,
                HousingObjectType.YardObject => (UsageType)yardObject.Value.UsageType,
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }

    public uint UsageParameter
    {
        get
        {
            return FurnitureType switch
            {
                HousingObjectType.Furniture => furniture.Value.UsageParameter,
                HousingObjectType.YardObject => yardObject.Value.UsageParameter.RowId,
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }

    public byte PlaceLimitType
    {
        get
        {
            return FurnitureType switch
            {
                HousingObjectType.Furniture => furniture.Value.PlaceLimitType,
                HousingObjectType.YardObject => yardObject.Value.PlaceLimitType,
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }

    public byte AquariumTier
    {
        get
        {
            if (FurnitureType == HousingObjectType.Furniture)
                return furniture.Value.AquariumTier;

            return 0;
        }
    }

    public RowRef<CustomTalk> CustomTalk
    {
        get
        {
            return FurnitureType switch
            {
                HousingObjectType.Furniture => furniture.Value.CustomTalk,
                HousingObjectType.YardObject => yardObject.Value.CustomTalk,
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }

    public RowRef<Item> Item
    {
        get
        {
            return FurnitureType switch
            {
                HousingObjectType.Furniture => furniture.Value.Item,
                HousingObjectType.YardObject => yardObject.Value.Item,
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }

    public bool DestroyOnRemoval
    {
        get
        {
            return FurnitureType switch
            {
                HousingObjectType.Furniture => furniture.Value.DestroyOnRemoval,
                HousingObjectType.YardObject => yardObject.Value.DestroyOnRemoval,
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }

    public RowRef<HousingPlacement> Placement
    {
        get
        {
            return FurnitureType switch
            {
                HousingObjectType.Furniture => furniture.Value.Placement,
                HousingObjectType.YardObject => yardObject.Value.Placement,
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }

    public RowRef<HousingUnplacement> Unplacement
    {
        get
        {
            return FurnitureType switch
            {
                HousingObjectType.Furniture => furniture.Value.Unplacement,
                HousingObjectType.YardObject => yardObject.Value.Unplacement,
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }

    public RowRef<HousingUnplacement> UnplacementStorage
    {
        get
        {
            return FurnitureType switch
            {
                HousingObjectType.Furniture => furniture.Value.UnplacementStorage,
                HousingObjectType.YardObject => yardObject.Value.UnplacementStorage,
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }
}

public enum UsageType : byte
{
    General = 0,
    Garden = 2,
    Vendor = 3,
    CraftFacility = 4,
    Stable = 5,
    Retainer = 6,
    Dish = 7,
    Wheel = 8,
    TripleTriad = 9,
    Orchestrion = 10,
    PlantPot = 11,
    MaterialSwappable = 12,
    Aquarium = 13,
    VisitNote = 14,
    Mannequin = 15,
    Dummy = 16
}

