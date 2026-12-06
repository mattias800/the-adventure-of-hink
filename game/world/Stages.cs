using System.Collections.Generic;

namespace Theadventureofhink.world;

public enum Stage
{
    Overworld,
    Hometown,
    HometownOldManHouseInterior,
    HometownWesternForest,
    HometownEasternForest,
    HometownFields,
    HometownUnderground,
    WesternWindMill,
    WesternWindMillInterior,
    TestStage,
    BrokenBridge,
    // The chapters after the broken bridge (game/design/game.md), built by tools/challenge_rooms/build.py.
    OldFort,
    MountainPass,
    DigSite,
    SunkenRuins,
    DyingNorth,
    StormPeak,
    InsideTheMountain
}

public static class Stages
{
    private static Dictionary<Stage, StageInfo> _stageInfos = new()
    {
        {
            Stage.Overworld, new StageInfo(
                "Overworld",
                "Overworld",
                "res://world/overworld_01/overworld_01.tscn"
            )
        },
        {
            Stage.Hometown, new StageInfo(
                "Hometown",
                "Village",
                "res://world/world_01/hometown/hometown.tscn"
            )
        },
        {
            Stage.HometownOldManHouseInterior,
            new StageInfo(
                "Hometown old man house",
                "Old mans house",
                "res://world/world_01/hometown/houses/old_man_house.tscn"
            )
        },
        {
            Stage.HometownWesternForest,
            new StageInfo(
                "Hometown western forest",
                "Western forest",
                "res://world/world_01/center/hometown-western-forest/level_01.tscn"
            )
        },
        {
            Stage.HometownEasternForest,
            new StageInfo(
                "Hometown eastern forest",
                "Eastern forest",
                "res://world/world_01/center/hometown-easter-forest/hometown_easter_forest.tscn"
            )
        },
        {
            Stage.HometownFields,
            new StageInfo(
                "Hometown fields",
                "Wheat fields",
                "res://world/world_01/center/hometown-fields/hometown_fields.tscn"
            )
        },
        {
            Stage.HometownUnderground,
            new StageInfo(
                "Hometown underground",
                "Underground",
                "res://world/world_01/underground_01/underground_01.tscn"
            )
        },
        {
            Stage.WesternWindMill,
            new StageInfo(
                "Western windmill",
                "Windmill",
                "res://world/world_01/left/western_windmill/western_windmill.tscn"
            )
        },
        {
            Stage.WesternWindMillInterior,
            new StageInfo(
                "Windmill interior",
                "Windmill",
                "res://world/world_01/left/western_windmill/western_windmill_indoors.tscn"
            )
        },
        {
            Stage.TestStage,
            new StageInfo(
                "Test forest",
                "Test forest",
                "res://world/world_01/level_02/level_02.tscn"
            )
        },
        {
            Stage.BrokenBridge,
            new StageInfo(
                "Broken bridge",
                "Broken bridge",
                "res://world/world_01/left/broken_bridge/broken_bridge.tscn"
            )
        },
        {
            Stage.OldFort,
            new StageInfo(
                "The old fort",
                "The old fort",
                "res://world/chapters/03_old_fort/chapter.tscn"
            )
        },
        {
            Stage.MountainPass,
            new StageInfo(
                "The mountain pass",
                "The mountain pass",
                "res://world/chapters/04_mountain_pass/chapter.tscn"
            )
        },
        {
            Stage.DigSite,
            new StageInfo(
                "The dig site",
                "The dig site",
                "res://world/chapters/05_dig_site/chapter.tscn"
            )
        },
        {
            Stage.SunkenRuins,
            new StageInfo(
                "The sunken ruins",
                "The sunken ruins",
                "res://world/chapters/06_sunken_ruins/chapter.tscn"
            )
        },
        {
            Stage.DyingNorth,
            new StageInfo(
                "The dying north",
                "The dying north",
                "res://world/chapters/07_dying_north/chapter.tscn"
            )
        },
        {
            Stage.StormPeak,
            new StageInfo(
                "The storm peak",
                "The storm peak",
                "res://world/chapters/08_storm_peak/chapter.tscn"
            )
        },
        {
            Stage.InsideTheMountain,
            new StageInfo(
                "Inside the mountain",
                "Inside the mountain",
                "res://world/chapters/09_inside_the_mountain/chapter.tscn"
            )
        }
    };

    public static StageInfo GetStateInfo(Stage stage)
    {
        return _stageInfos[stage];
    }
}

public record StageInfo(string Name, string MapLabel, string FilePath);