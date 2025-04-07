using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer;

public class Token : PlatformerObject
{
    private AnimatedTexture2D? _sprite;
    public readonly Guid Guid;
    public Token(TileMap referenceMap, Guid guid) : base(referenceMap)
    {
        Size = new Vector2(2f, 2f);
        Origin = new Vector2(0.5f, 0.5f);
        Guid = guid;
    }

    public override void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("Graphics/rect-cornered");
        var tex = content.Load<Texture2D>("Graphics/token");
        _sprite = new AnimatedTexture2D(tex, 2, 3, 0.08f, true);
    }

    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        base.Update(gameTime, parentTranslate);
    }

    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        Debug.Assert(_sprite != null, "Token sprite sheet should be loaded");

        base.Draw(spriteBatch, gameTime);

        _sprite.Draw(
            spriteBatch,
            gameTime,
            ScreenPosition,
            Color.White,
            0,
            new Vector2(_sprite.frameWidth * Origin.X, _sprite.frameHeight * Origin.Y),
            (1 / 64f) * GameObject.PIXELS_PER_UNIT
        );

    }
}
