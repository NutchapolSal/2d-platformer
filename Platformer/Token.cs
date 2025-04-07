using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer;

public class Token : PlatformerObject
{
    public readonly Guid Guid;
    public Token(TileMap referenceMap, Guid guid) : base(referenceMap)
    {
        Size = new Vector2(1.5f, 1.5f);
        Origin = new Vector2(0.5f, 0.5f);
        Guid = guid;
    }

    public override void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("Graphics/rect-cornered");
    }
}