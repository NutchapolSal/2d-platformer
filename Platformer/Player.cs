using System;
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

    private static Vector2 _size = new(2, 7);
    private static Vector2 _origin = new(0.5f, 1f);

    private const float GRAVITY = 1;

    public Player(TileMap referenceMap)
    {
        _referenceMap = referenceMap;
        _position = new Vector2(5, 0);
        _velocity = new Vector2(0, 0);
        _isOnGround = false;
    }

    public void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("Graphics/character");
    }

    public void Update(GameTime gameTime)
    {
        if (!_isOnGround)
        {
            _velocity.Y += GRAVITY * (float)gameTime.ElapsedGameTime.TotalSeconds;
        }

        if (Keyboard.GetState().IsKeyDown(Keys.Space) && _isOnGround)
        {
            _velocity.Y = -0.42f;
        }

        if (Keyboard.GetState().IsKeyDown(Keys.Left))
        {
            _velocity.X = -0.2f;
        }
        else if (Keyboard.GetState().IsKeyDown(Keys.Right))
        {
            _velocity.X = 0.2f;
        }
        else
        {
            _velocity.X = 0;
        }

        _position += _velocity;

        var length = _velocity.Length();
        if (0 < length)
        {
            var direction = _velocity;
            direction.Normalize();

            var originalPosition = _position;
            var newPosition = originalPosition + direction * length;

            if (CheckCollision(new Vector2(newPosition.X, originalPosition.Y)))
            {
                newPosition.X = originalPosition.X;
                _velocity.X = 0;
            }

            _isOnGround = false;
            if (CheckCollision(new Vector2(originalPosition.X, newPosition.Y)))
            {
                if (0 < direction.Y)
                {
                    newPosition.Y = _referenceMap.TileToWorld(MathF.Floor(_referenceMap.WorldToTile(newPosition.Y)));
                    _isOnGround = true;
                    _velocity.Y = 0;
                }
                else if (direction.Y < 0)
                {
                    newPosition.Y = originalPosition.Y;
                    _velocity.Y = 0;
                }

            }

            _position = newPosition;
        }


    }

    private bool CheckCollision(Vector2 position)
    {
        // Vector2 topLeft = _position - _size * _origin;
        // Vector2 topRight = _position + new Vector2(_size.X * (1 - _origin.X), -_size.Y * _origin.Y);
        // Vector2 bottomLeft = _position + new Vector2(-_size.X * _origin.X, _size.Y * (1 - _origin.Y));
        // Vector2 bottomRight = _position + _size * (Vector2.One - _origin);

        // Vector2 topLeftTile = _referenceMap.WorldToTile(topLeft);
        // Vector2 topRightTile = _referenceMap.WorldToTile(topRight);
        // Vector2 bottomLeftTile = _referenceMap.WorldToTile(bottomLeft);
        // Vector2 bottomRightTile = _referenceMap.WorldToTile(bottomRight);

        // XY topLeftTileCorner = new((int)MathF.Floor(topLeftTile.X), (int)MathF.Floor(topLeftTile.Y));
        // XY topRightTileCorner = new((int)MathF.Ceiling(topRightTile.X), (int)MathF.Floor(topRightTile.Y));
        // XY bottomLeftTileCorner = new((int)MathF.Floor(bottomLeftTile.X), (int)MathF.Ceiling(bottomLeftTile.Y));
        // XY bottomRightTileCorner = new((int)MathF.Ceiling(bottomRightTile.X), (int)MathF.Ceiling(bottomRightTile.Y));        

        float top = position.Y - _size.Y * _origin.Y;
        float bottom = position.Y + _size.Y * (1 - _origin.Y);
        float left = position.X - _size.X * _origin.X;
        float right = position.X + _size.X * (1 - _origin.X);

        float topTileFrac = _referenceMap.WorldToTile(top);
        float bottomTileFrac = _referenceMap.WorldToTile(bottom);
        float leftTileFrac = _referenceMap.WorldToTile(left);
        float rightTileFrac = _referenceMap.WorldToTile(right);

        int topTile = (int)MathF.Floor(topTileFrac);
        int bottomTile = (int)MathF.Ceiling(bottomTileFrac);
        int leftTile = (int)MathF.Floor(leftTileFrac);
        int rightTile = (int)MathF.Ceiling(rightTileFrac);

        for (int y = topTile; y < bottomTile; y++)
        {
            for (int x = leftTile; x < rightTile; x++)
            {
                if (_referenceMap.IsSolid(x, y))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        Debug.Assert(_texture != null, "_texture should be loaded");



        spriteBatch.Draw(
            _texture,
            new Vector2(_position.X * GameObject.PIXELS_PER_UNIT, _position.Y * GameObject.PIXELS_PER_UNIT),
            null,
            Color.White,
            0,
            new Vector2(_texture.Width * _origin.X, _texture.Height * _origin.Y),
            // Vector2.Zero,
            new Vector2(1.0f / _texture.Width, 1.0f / _texture.Height) * _size * GameObject.PIXELS_PER_UNIT,
            SpriteEffects.None,
            0
        );
    }