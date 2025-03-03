using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
namespace Platformer;

// TODO: make this generally better
public class Player
{
    private Texture2D? _texture;
    private Vector2 _position;
    private Vector2 _velocity;
    private bool _isOnGround;
    private readonly TileMap _referenceMap;

    private const float GRAVITY = 10;

    public Player(TileMap referenceMap)
    {
        _referenceMap = referenceMap;
        _position = new Vector2(0, 0);
        _velocity = new Vector2(0, 0);
        _isOnGround = false;
    }

    public void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("Graphics/character");
    }

    public void Update(GameTime gameTime)
    {
        _velocity.Y += GRAVITY * (float)gameTime.ElapsedGameTime.TotalSeconds;
        _isOnGround = false;

        if (Keyboard.GetState().IsKeyDown(Keys.Space))
        {
            _velocity.Y = -4;
        }

        if (Keyboard.GetState().IsKeyDown(Keys.Left))
        {
            _velocity.X = -1;
        }
        else if (Keyboard.GetState().IsKeyDown(Keys.Right))
        {
            _velocity.X = 1;
        }
        else
        {
            _velocity.X = 0;
        }

        _position += _velocity;

        // collision detection
        int tileX = (int)_position.X / 48;
        int tileY = (int)_position.Y / 48;

        if (_referenceMap.IsSolid(tileX, tileY))
        {
            _position.Y = tileY * 48;
            _velocity.Y = 0;
            _isOnGround = true;
        }


    }

    public void Draw(SpriteBatch spriteBatch)
    {
        Debug.Assert(_texture != null, "_texture should be loaded");
        spriteBatch.Draw(_texture, new Vector2(_position.X, _position.Y), null, Color.White, 0, new Vector2(_texture.Width / 2.0f, _texture.Height), 1, SpriteEffects.None, 0);
    }
}