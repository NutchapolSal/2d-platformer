using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Objects;

public class Token : PlatformerObject
{
    private AnimatedTexture2D? _sprite;
    private AnimatedTexture2D? _spriteCollected;
    public readonly Guid Guid;
    public bool PreviouslyCollected;
    public Token(TileMap referenceMap, Guid guid) : base(referenceMap)
    {
        Size = new Vector2(2f, 2f);
        Origin = new Vector2(0.5f, 0.5f);
        Guid = guid;
    }

    public override void LoadContent(ContentManager content)
    {
        base.LoadContent(content);
        var tex = content.Load<Texture2D>("Graphics/token");
        var texCollected = content.Load<Texture2D>("Graphics/token-collected");
        _sprite = new AnimatedTexture2D(tex, 2, 3, 0.08f, true);
        _spriteCollected = new AnimatedTexture2D(texCollected, 2, 3, 0.08f, true);
    }

    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        base.Update(gameTime, parentTranslate);
    }

    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        base.Draw(spriteBatch, gameTime);

        Debug.Assert(_sprite != null, "Token sprite sheet should be loaded");
        Debug.Assert(_spriteCollected != null, "Token sprite sheet should be loaded");

        (PreviouslyCollected ? _spriteCollected : _sprite).Draw(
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
