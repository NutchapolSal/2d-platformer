using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Platformer;

public class TileMap : GameObject
{
    // TODO: break this into a dual-grid renderer and a map data structure
    // a map can have multiple renderers for different tilesets

    private readonly int[,] _map;
    public static readonly float TILE_SIZE = 4;
    public static readonly float HALF_TILE_SIZE = TILE_SIZE / 2;

    private Texture2D? tileTexture;
    private static readonly XY[] cornerValueToTileMapping =
    [
        new(0, 3),
        new(3, 3),
        new(0, 2),
        new(1, 2),
        new(0, 0),
        new(3, 2),
        new(2, 3),
        new(3, 1),
        new(1, 3),
        new(0, 1),
        new(1, 0),
        new(2, 2),
        new(3, 0),
        new(2, 0),
        new(1, 1),
        new(2, 1),
    ];

    public TileMap()
    {
        _map = new int[,]
        {
            {0, 0, 0, 0, 0, 0, 0,0,0,0,0,0,0,0,0},
            {0, 0, 0, 0, 0, 0, 0,0,0,0,0,0,0,0,0},
            {0, 1, 1, 1, 1, 0, 0,1,0,0,0,0,0,0,0},
            {0, 0, 0, 0, 1, 0, 0,1,0,0,0,0,0,0,0},
            {0, 0, 0, 0, 1, 0, 0,1,0,0,0,0,0,0,0},
            {0, 0, 0, 0, 1, 0, 0,1,0,0,0,0,0,0,0},
            {0, 0, 0, 0, 1, 0, 0,1,0,0,0,0,0,0,0},
            {0, 0, 0, 0, 1, 0, 0,1,0,0,0,0,0,0,0},
            {0, 0, 0, 0, 1, 0, 0,1,0,0,0,0,0,0,0},
            {1, 0, 0, 0, 1, 0, 0,1,0,0,0,0,1,1,1},
            {1, 0, 0, 0, 1, 0, 0,1,0,0,0,0,0,0,1},
            {1, 1, 0, 0, 0, 0, 0,0,0,0,0,0,0,0,1},
            {1, 1, 1, 0, 0, 0, 0,0,0,0,1,1,1,1,1},
            {1, 1, 1, 1, 1, 1, 1,1,1,1,1,1,1,1,1},
            {0, 0, 0, 0, 0, 0, 0,0,0,0,0,0,0,0,0},
        };
    }

    public override void LoadContent(ContentManager content)
    {
        tileTexture = content.Load<Texture2D>("Graphics/tileset-test");
    }

    private bool _demoPaintAction = false;
    private bool _lastMousePressed = false;

    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        base.Update(gameTime, parentTranslate);

        MouseState mouseState = Mouse.GetState();

        // TODO: remove this later
        if (mouseState.LeftButton == ButtonState.Pressed)
        {
            var x = (int)((mouseState.X - ScreenPosition.X) / (TILE_SIZE * GameObject.PIXELS_PER_UNIT));
            var y = (int)((mouseState.Y - ScreenPosition.Y) / (TILE_SIZE * GameObject.PIXELS_PER_UNIT));
            if (!_lastMousePressed)
            {
                _demoPaintAction = GetTile(x, y) == 0;
            }

            if (0 <= x && x < _map.GetLength(1) && 0 <= y && y < _map.GetLength(0))
            {
                _map[y, x] = _demoPaintAction ? 1 : 0;
            }
        }

        _lastMousePressed = mouseState.LeftButton == ButtonState.Pressed;
    }

    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        Debug.Assert(tileTexture != null, "tileTexture should be loaded");

        for (var v = 0; v < _map.GetLength(0) + 1; v++)
        {
            for (var u = 0; u < _map.GetLength(1) + 1; u++)
            {
                var downRight = GetTile(u, v);
                var downLeft = GetTile(u - 1, v);
                var upRight = GetTile(u, v - 1);
                var upLeft = GetTile(u - 1, v - 1);

                var cornerValue = upLeft * 1 + upRight * 2 + downLeft * 4 + downRight * 8;
                var (uTile, vTile) = cornerValueToTileMapping[cornerValue];

                var sourceRectangle = new Rectangle(uTile * tileTexture.Width / 4, vTile * tileTexture.Height / 4, tileTexture.Width / 4, tileTexture.Height / 4);
                var destinationPos = ScreenPositionO(
                    new Vector2(u * TILE_SIZE - HALF_TILE_SIZE,
                    v * TILE_SIZE - HALF_TILE_SIZE)
                );

                spriteBatch.Draw(
                    tileTexture,
                    destinationPos,
                    sourceRectangle,
                    Color.White,
                    0f,
                    Vector2.Zero,
                    new Vector2(4f / tileTexture.Width, 4f / tileTexture.Height) * TILE_SIZE * GameObject.PIXELS_PER_UNIT,
                    SpriteEffects.None,
                    0f
                );
            }
        }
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

    public bool IsSolid(int x, int y)
    {
        return GetTile(x, y) != 0;
    }

    public bool IsSolid(XY pos)
    {
        return IsSolid(pos.X, pos.Y);
    }
}
