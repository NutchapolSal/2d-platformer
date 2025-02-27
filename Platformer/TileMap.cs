using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer;

public class TileMap
{
    private readonly int[,] _map;

    private Texture2D? tileTexture;

    public TileMap()
    {
        _map = new int[,]
        {
            {0, 0, 0, 0, 0, 0, 0},
            {0, 0, 0, 1, 0, 0, 0},
            {0, 1, 0, 1, 1, 1, 0},
            {0, 0, 1, 1, 1, 0, 0},
            {0, 0, 0, 0, 1, 0, 0},
            {0, 0, 0, 1, 0, 0, 0},
            {0, 0, 0, 0, 0, 0, 0},
        };
    }

    public void LoadContent(ContentManager content)
    {
        tileTexture = content.Load<Texture2D>("Graphics/tileset-test");
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        for (var y = 0; y < _map.GetLength(0); y++)
        {
            for (var x = 0; x < _map.GetLength(1); x++)
            {
                var v = _map[y, x];
                if (v == 0) { continue; }

                var sourceRectangle = new Rectangle(32, 16, 16, 16);
                var destinationRectangle = new Rectangle(x * 48, y * 48, 48, 48);

                spriteBatch.Draw(tileTexture, destinationRectangle, sourceRectangle, Color.White);
            }
        }
    }
}