using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
namespace Platformer;

// TODO: make this generally better
public class Player : GameObject
{
    private Texture2D? _texture;
    private Vector2 _position;
    private Vector2 _velocity;
    private bool _isOnGround;
    private readonly TileMap _referenceMap;

    private static Vector2 _size = new(2, 7);
    private static Vector2 _origin = new(0.5f, 1f);
    private static readonly float topOffset = -(_size.Y * _origin.Y);
    private static readonly float bottomOffset = _size.Y * (1 - _origin.Y);
    private static readonly float leftOffset = -(_size.X * _origin.X);
    private static readonly float rightOffset = _size.X * (1 - _origin.X);

    private const float GRAVITY = 80f;
    private const float MAX_JUMP_HEIGHT = 9f;
    private const float MAX_JUMP_SECONDS = 0.25f;
    private const float JUMP_SPEED = MAX_JUMP_HEIGHT / MAX_JUMP_SECONDS;
    private const float INPUT_SPEED = 20f;

    private float _jumpStartHeight = 0;
    private TimeSpan _jumpStartTime = TimeSpan.Zero;
    private bool _isJumping = false;

    private bool _lastJumpInput = false;

    private float _jumpVY = 0;
    private float _gravityVY = 0;
    private float _inputVX = 0;

    public Player(TileMap referenceMap)
    {
        _referenceMap = referenceMap;
        _position = new Vector2(5, 0);
        _velocity = new Vector2(0, 0);
        _isOnGround = false;
    }

    public override void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("Graphics/rect-cornered");
    }

    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        if (Keyboard.GetState().IsKeyDown(Keys.Space) && _lastJumpInput && _isOnGround)
        {

            _isJumping = true;
            _jumpStartHeight = _position.Y;
            _jumpStartTime = gameTime.TotalGameTime;
        }

        if (_isJumping)
        {
            var timeSinceJump = gameTime.TotalGameTime - _jumpStartTime;
            if (MAX_JUMP_SECONDS < timeSinceJump.TotalSeconds)
            {
                _isJumping = false;
                _jumpVY = 0;
            }
            else
            {
                _jumpVY = -JUMP_SPEED;
            }
        }

        if (_isJumping && Keyboard.GetState().IsKeyUp(Keys.Space))
        {
            _isJumping = false;
            _jumpVY = 0;
        }

        if (!_isOnGround && !_isJumping)
        {
            _gravityVY += GRAVITY * (float)gameTime.ElapsedGameTime.TotalSeconds;
        }
        else { _gravityVY = 0; }

        _lastJumpInput = Keyboard.GetState().IsKeyDown(Keys.Space);

        if (Keyboard.GetState().IsKeyDown(Keys.Left))
        {
            _inputVX = -INPUT_SPEED;
        }
        else if (Keyboard.GetState().IsKeyDown(Keys.Right))
        {
            _inputVX = INPUT_SPEED;
        }
        else
        {
            _inputVX = 0;
        }

        _velocity = new Vector2(_inputVX, _jumpVY + _gravityVY);

        var length = _velocity.Length() * (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (0 < length)
        {
            var direction = _velocity;
            direction.Normalize();

            var originalPosition = _position;
            var newPosition = originalPosition + direction * length;


            float newTop = _position.Y + topOffset;
            float newBottom = _position.Y + bottomOffset;
            float newLeft = _position.X + leftOffset;
            float newRight = _position.X + rightOffset;

            if (CheckCollision(new Vector2(newPosition.X, originalPosition.Y)))
            {
                if (0 < direction.X)
                {
                    newPosition.X = _referenceMap.TileToWorld(MathF.Ceiling(_referenceMap.WorldToTile(newRight))) - rightOffset;
                    _velocity.X = 0;
                }
                else if (direction.X < 0)
                {
                    newPosition.X = _referenceMap.TileToWorld(MathF.Floor(_referenceMap.WorldToTile(newLeft))) - leftOffset;
                    _velocity.X = 0;
                }
            }

            _isOnGround = false;
            if (CheckCollision(new Vector2(originalPosition.X, newPosition.Y)))
            {
                if (0 < direction.Y)
                {
                    newPosition.Y = _referenceMap.TileToWorld(MathF.Ceiling(_referenceMap.WorldToTile(newBottom))) - bottomOffset;
                    _isOnGround = true;
                    _velocity.Y = 0;
                }
                else if (direction.Y < 0)
                {
                    newPosition.Y = _referenceMap.TileToWorld(MathF.Floor(_referenceMap.WorldToTile(newTop))) - topOffset;
                    _velocity.Y = 0;
                }

            }

            _position = newPosition;

            // for (float v = 0; ; v += MathF.Min(length - v, 3))
            // {
            //     var nextPosition = originalPosition + direction * v;

            //     // collision detection
            //     (int tileX, int tileY) = _referenceMap.WorldToTile(nextPosition);

            //     if (_referenceMap.IsSolid(tileX, tileY))
            //     {
            //         if (direction.Y < 0)
            //         {
            //             _isOnGround = true;
            //         }
            //         if (direction.X != 0)
            //         {
            //             _velocity.X = 0;
            //         }
            //         if (direction.Y != 0)
            //         {
            //             _velocity.Y = 0;
            //         }
            //         break;
            //     }

            //     _position = nextPosition;

            //     if (!(v < length)) { break; }
            // }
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

        float top = position.Y + topOffset;
        float bottom = position.Y + bottomOffset;
        float left = position.X + leftOffset;
        float right = position.X + rightOffset;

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

    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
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
}