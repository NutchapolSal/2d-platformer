using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Platformer.Objects;

public class TileMap : GameObject
{
    private readonly int[,] _map;
    private readonly Dictionary<Point, int> _voidRenderRules = [];
    public static readonly float TILE_SIZE = 4;
    public static readonly float HALF_TILE_SIZE = TILE_SIZE / 2;

    public Point TopLeftOffset = new(0, 0);

    private static readonly int TILE_TYPES_COUNT = 4;

    public TileMap(int[,] map)
    {
        _map = map;

        for (var x = 0; x < map.GetLength(1); x++)
        {
            _voidRenderRules.Add(new Point { X = x, Y = -1 }, map[0, x]);
            _voidRenderRules.Add(new Point { X = x, Y = map.GetLength(0) }, map[map.GetLength(0) - 1, x]);
        }
        for (var y = 0; y < map.GetLength(0); y++)
        {
            _voidRenderRules.Add(new Point { X = -1, Y = y }, map[y, 0]);
            _voidRenderRules.Add(new Point { X = map.GetLength(1), Y = y }, map[y, map.GetLength(1) - 1]);
        }

        _voidRenderRules.Add(new Point { X = -1, Y = -1 }, map[0, 0]);
        _voidRenderRules.Add(new Point { X = -1, Y = map.GetLength(0) }, map[map.GetLength(0) - 1, 0]);
        _voidRenderRules.Add(new Point { X = map.GetLength(1), Y = -1 }, map[0, map.GetLength(1) - 1]);
        _voidRenderRules.Add(new Point { X = map.GetLength(1), Y = map.GetLength(0) }, map[map.GetLength(0) - 1, map.GetLength(1) - 1]);
    }

    public override void LoadContent(ContentManager content)
    {
        for (var i = 0; i < TILE_TYPES_COUNT; i++)
        {
            var tileValue = i + 1;
            children.Add(new WangTileRenderer(this, content.Load<Texture2D>($"Graphics/Tileset-{tileValue}"), tileValue));
        }
        children.Add(new WangTileRenderer(this, content.Load<Texture2D>($"Graphics/tileset-outline"), -1));
    }

    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        base.Update(gameTime, parentTranslate);

        UpdateChildren(gameTime);
    }

    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        DrawChildren(spriteBatch, gameTime);
    }

    public Vector2 WorldToTile(Vector2 worldPosition)
    {
        return worldPosition / TILE_SIZE;
    }

    public Vector2 TileToWorld(Vector2 tilePosition)
    {
        return tilePosition * TILE_SIZE;
    }
    public float WorldToTile(float worldPosition)
    {
        return worldPosition / TILE_SIZE;
    }

    public float TileToWorld(float tilePosition)
    {
        return tilePosition * TILE_SIZE;
    }

    private int GetTile(int x, int y)
    {
        if (!(0 <= x && x < _map.GetLength(1) && 0 <= y && y < _map.GetLength(0)))
        {
            return 0;
        }

        return _map[y, x];
    }

    public int GetDrawTile(int x, int y)
    {
        x -= TopLeftOffset.X;
        y -= TopLeftOffset.Y;
        if (!(0 <= x && x < _map.GetLength(1) && 0 <= y && y < _map.GetLength(0)))
        {
            if (x < 0) { x = -1; }
            if (y < 0) { y = -1; }
            if (_map.GetLength(1) <= x) { x = _map.GetLength(1); }
            if (_map.GetLength(0) <= y) { y = _map.GetLength(0); }

            return _voidRenderRules[new Point { X = x, Y = y }];
        }

        return _map[y, x];
    }

    public bool IsSolid(int x, int y)
    {
        x -= TopLeftOffset.X;
        y -= TopLeftOffset.Y;

        return GetTile(x, y) != 0;
    }

    public bool IsSolid(XY pos)
    {
        return IsSolid(pos.X, pos.Y);
    }

    public int GetWidth()
    {
        return _map.GetLength(1);
    }
    public int GetHeight()
    {
        return _map.GetLength(0);
    }
}
