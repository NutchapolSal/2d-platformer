using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Objects;
public class FinishLine : PlatformerObject
{
    protected Texture2D? _texture;

    public FinishLine(TileMap referenceMap) : base(referenceMap)
    {
        Size = new Vector2(1, 40);
        Origin = new(0f, 1f);
    }
    public override void LoadContent(ContentManager content)
    {
        base.LoadContent(content);
        // TODO: replace with a proper texture
        _texture = content.Load<Texture2D>("Graphics/rect-cornered");
    }


    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        base.Draw(spriteBatch, gameTime);

        Debug.Assert(_texture != null, "Box texture should be loaded");

        spriteBatch.Draw(
            _texture,
            ScreenPosition,
            null,
            Color.White,
            0,
            new Vector2(_texture.Width * Origin.X, _texture.Height * Origin.Y),
            new Vector2(1.0f / _texture.Width, 1.0f / _texture.Height) * Size * GameObject.PIXELS_PER_UNIT,
            SpriteEffects.None,
            0
        );
    }
}