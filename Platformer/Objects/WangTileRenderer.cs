// AKA. Dual-Grid tiles

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Objects;

public class WangTileRenderer : GameObject
{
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

    private readonly TileMap _map;
    private readonly Texture2D tileTexture;
    private readonly int _value;

    public WangTileRenderer(TileMap map, Texture2D texture, int value)
    {
        _map = map;
        tileTexture = texture;
        _value = value;
    }

    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        var startPoint = -ScreenPosition / PIXELS_PER_UNIT;
        var endPoint = (Game1.ScreenSize - ScreenPosition) / PIXELS_PER_UNIT;

        var startTile = _map.WorldToTile(startPoint);
        var endTile = _map.WorldToTile(endPoint);
        var startTileX = (int)startTile.X - 1;
        var startTileY = (int)startTile.Y - 1;
        var endTileY = (int)endTile.Y + 1;
        var endTileX = (int)endTile.X + 1;


        for (var v = startTileY; v <= endTileY; v++)
        {
            for (var u = startTileX; u <= endTileX; u++)
            {
                int downRight;
                int downLeft;
                int upRight;
                int upLeft;
                if (_value == -1)
                {
                    downRight = _map.GetDrawTile(u, v) != 0 ? 1 : 0;
                    downLeft = _map.GetDrawTile(u - 1, v) != 0 ? 1 : 0;
                    upRight = _map.GetDrawTile(u, v - 1) != 0 ? 1 : 0;
                    upLeft = _map.GetDrawTile(u - 1, v - 1) != 0 ? 1 : 0;
                }
                else
                {
                    downRight = _map.GetDrawTile(u, v) == _value ? 1 : 0;
                    downLeft = _map.GetDrawTile(u - 1, v) == _value ? 1 : 0;
                    upRight = _map.GetDrawTile(u, v - 1) == _value ? 1 : 0;
                    upLeft = _map.GetDrawTile(u - 1, v - 1) == _value ? 1 : 0;
                }

                var cornerValue = upLeft * 1 + upRight * 2 + downLeft * 4 + downRight * 8;
                var (uTile, vTile) = cornerValueToTileMapping[cornerValue];

                var sourceRectangle = new Rectangle(uTile * tileTexture.Width / 4, vTile * tileTexture.Height / 4, tileTexture.Width / 4, tileTexture.Height / 4);
                var destinationPos = ScreenPositionO(
                    new Vector2(u * TileMap.TILE_SIZE - TileMap.HALF_TILE_SIZE,
                    v * TileMap.TILE_SIZE - TileMap.HALF_TILE_SIZE)
                );

                spriteBatch.Draw(
                    tileTexture,
                    destinationPos,
                    sourceRectangle,
                    Color.White,
                    0f,
                    Vector2.Zero,
                    new Vector2(4f / tileTexture.Width, 4f / tileTexture.Height) * TileMap.TILE_SIZE * GameObject.PIXELS_PER_UNIT,
                    SpriteEffects.None,
                    0f
                );
            }
        }
    }


}