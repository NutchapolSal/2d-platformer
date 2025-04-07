using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using LDtk;
using Microsoft.Xna.Framework;

namespace Platformer;

public class RoomData
{
    public string Name;
    public Vector2 Position;
    public Vector2 BottomRight;

    /// <summary>
    /// Position of the player spawn in the room as World coordinates.
    /// </summary>
    public Vector2 PlayerSpawnPosition;

    /// <summary>
    /// List of functions that will create entities in the room.
    /// </summary>
    public List<Func<TileMap, GameObject>> Entities = [];

    public RoomData(string name)
    {
        Name = name;
    }
}

public class WorldData
{
    private const int LDTK_PX_PER_UNIT = 16;
    private const int LDTK_PX_PER_TILE = LDTK_PX_PER_UNIT * 4;
    public int[,] EntireMap { get; private set; }
    public Point MapTopLeftOffset { get; private set; }
    public List<RoomData> Rooms;

    public WorldData(int[,] map, Point mapTopLeftOffset, List<RoomData> rooms)
    {
        EntireMap = map;
        MapTopLeftOffset = mapTopLeftOffset;
        Rooms = rooms;
    }

    public static WorldData FromLDtk(Definitions defs, LDtkWorld world)
    {
        int intGridLayerDefUid = defs.Layers.First(layer => layer.Identifier == "IntGrid").Uid;
        int entityLayerDefUid = defs.Layers.First(layer => layer.Identifier == "Entities").Uid;


        var firstLevel = world.Levels.First();
        Debug.Assert(firstLevel != null, "There should be at least one level in the world.");

        int minXPx = firstLevel.Position.X;
        int minYPx = firstLevel.Position.Y;
        int maxXPx = firstLevel.Position.X + firstLevel.Size.X;
        int maxYPx = firstLevel.Position.Y + firstLevel.Size.Y;

        foreach (var level in world.Levels)
        {
            minXPx = Math.Min(minXPx, level.Position.X);
            minYPx = Math.Min(minYPx, level.Position.Y);
            maxXPx = Math.Max(maxXPx, level.Position.X + level.Size.X);
            maxYPx = Math.Max(maxYPx, level.Position.Y + level.Size.Y);
        }


        int totalWidth = (maxXPx - minXPx) / LDTK_PX_PER_TILE;
        int totalHeight = (maxYPx - minYPx) / LDTK_PX_PER_TILE;
        Point mapTopLeftOffset = new(minXPx / LDTK_PX_PER_TILE, minYPx / LDTK_PX_PER_TILE);

        var map = new int[totalHeight, totalWidth];
        var rooms = new List<RoomData>();

        foreach (var level in world.Levels)
        {
            var startX = level.Position.X / LDTK_PX_PER_TILE;
            var startY = level.Position.Y / LDTK_PX_PER_TILE;
            var endX = startX + level.Size.X / LDTK_PX_PER_TILE;
            var endY = startY + level.Size.Y / LDTK_PX_PER_TILE;

            var room = new RoomData(level.Identifier)
            {
                Position = new Vector2(startX, startY),
                BottomRight = new Vector2(endX, endY)
            };

            Debug.Assert(level.LayerInstances != null, "LayerInstances should not be null");
            foreach (var layer in level.LayerInstances)
            {
                if (layer.LayerDefUid == intGridLayerDefUid)
                {
                    var intGrid = layer.IntGridCsv;

                    for (int i = 0; i < intGrid.Length; i++)
                    {
                        var v = intGrid[i];

                        var y = i / layer._CWid;
                        var x = i % layer._CWid;

                        map[startY + y - mapTopLeftOffset.Y, startX + x - mapTopLeftOffset.X] = v;
                    }
                }

                if (layer.LayerDefUid == entityLayerDefUid)
                {
                    var entities = layer.EntityInstances;

                    foreach (var entity in entities)
                    {
                        if (entity._Identifier == "PlayerSpawn")
                        {
                            room.PlayerSpawnPosition = new Vector2(startX + entity._Grid.X, startY + entity._Grid.Y);
                        }
                        else if (entity._Identifier == "Box")
                        {
                            room.Entities.Add(
                                (tileMap) =>
                                {
                                    var box = new Box(tileMap)
                                    {
                                        Position = new Vector2(startX + entity._Grid.X, startY + entity._Grid.Y),
                                    };
                                    return box;
                                }
                            );
                        }
                        else if (entity._Identifier == "Token")
                        {
                            room.Entities.Add(
                                (tileMap) =>
                                {
                                    var token = new Token(tileMap, entity.Iid)
                                    {
                                        Position = new Vector2(startX + entity._Grid.X, startY + entity._Grid.Y),
                                    };
                                    return token;
                                }
                            );
                        }
                    }
                }

            }

            rooms.Add(room);
        }

        return new WorldData(map, mapTopLeftOffset, rooms);
    }
}