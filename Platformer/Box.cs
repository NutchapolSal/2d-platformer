using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
namespace Platformer;

public class Box : GameObject
{
    private Texture2D? _texture;

    private static Vector2 _size = new(4, 4);
    private static Vector2 _origin = new(0.5f, 1f);
    private static readonly float topOffset = -(_size.Y * _origin.Y);
    private static readonly float bottomOffset = _size.Y * (1 - _origin.Y);
    private static readonly float leftOffset = -(_size.X * _origin.X);
    private static readonly float rightOffset = _size.X * (1 - _origin.X);
    private readonly TileMap _referenceMap;

    private const float GRAVITY = 320f;
    private const float MAX_FALL_GRAVITY = 60f;
    private const float ON_WALL_CHECK_DIST = 0.5f;
    private const float FRICTION_FACTOR = 0.2f;
    private float _gravityVY = 0;
    private bool _isOnGround = false;
    private bool _isHeld = false;

    public Box(TileMap referenceMap)
    {
        _referenceMap = referenceMap;
        Position = new Vector2(24, -5);
    }

    public override void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("Graphics/rect-cornered");
    }

    public void ActivateHold()
    {
        _isHeld = true;
    }

    public void DeactivateHold(Vector2 parentVelocity)
    {
        _isHeld = false;
        Velocity = parentVelocity;
        _gravityVY = Velocity.Y;
        _isOnGround = false;
    }

    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        base.Update(gameTime, parentTranslate);

        if (_isHeld) { return; }

        if (!_isOnGround)
        {
            _gravityVY += GRAVITY * (float)gameTime.ElapsedGameTime.TotalSeconds;
            _gravityVY = MathF.Min(_gravityVY, MAX_FALL_GRAVITY);
        }
        else { _gravityVY = 0; }

        if (_isOnGround)
        {
            Velocity.X = float.Lerp(0, Velocity.X, MathF.Pow(FRICTION_FACTOR, (float)gameTime.ElapsedGameTime.TotalSeconds * 10));
        }

        Velocity.Y = _gravityVY;

        var length = Velocity.Length() * (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (0 != length)
        {
            var direction = Velocity;
            direction.Normalize();

            var originalPosition = Position;
            var newPosition = originalPosition + direction * length;

            float newTop = Position.Y + topOffset;
            float newBottom = Position.Y + bottomOffset;
            float newLeft = Position.X + leftOffset;
            float newRight = Position.X + rightOffset;

            CheckOnWallCollision(
                new Vector2(newPosition.X, originalPosition.Y),
                out _,
                out _,
                out _
            );
            if (CheckCollision(new Vector2(newPosition.X, originalPosition.Y)))
            {
                if (0 != direction.X)
                {
                    Velocity.X = 0;
                }

                if (0 < direction.X)
                {
                    newPosition.X = _referenceMap.TileToWorld(MathF.Ceiling(_referenceMap.WorldToTile(newRight))) - rightOffset;
                }
                else if (direction.X < 0)
                {
                    newPosition.X = _referenceMap.TileToWorld(MathF.Floor(_referenceMap.WorldToTile(newLeft))) - leftOffset;
                }
            } // horizontal collision resolve

            CheckOnGroundCollision(
                new Vector2(originalPosition.X, newPosition.Y),
                out _isOnGround
            );
            if (CheckCollision(new Vector2(originalPosition.X, newPosition.Y)))
            {
                if (0 < direction.Y)
                {
                    newPosition.Y = _referenceMap.TileToWorld(MathF.Ceiling(_referenceMap.WorldToTile(newBottom))) - bottomOffset;
                    Velocity.Y = 0;
                }
                else if (direction.Y < 0)
                {
                    newPosition.Y = _referenceMap.TileToWorld(MathF.Floor(_referenceMap.WorldToTile(newTop))) - topOffset;
                    Velocity.Y = 0;
                }

            } // vertical collision resolve

            Position = newPosition;

        } // Velocity.Length > 0

    }


    private bool CheckCollision(float top, float bottom, float left, float right)
    {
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


    private bool CheckCollision(Vector2 position)
    {
        float top = position.Y + topOffset;
        float bottom = position.Y + bottomOffset;
        float left = position.X + leftOffset;
        float right = position.X + rightOffset;
        return CheckCollision(top, bottom, left, right);
    }


    private void CheckOnWallCollision(Vector2 position, out bool isOnWall, out bool isOnLeftWall, out bool isOnRightWall)
    {
        float top = position.Y + topOffset;
        float bottom = position.Y + bottomOffset;
        float left = position.X + leftOffset;
        float right = position.X + rightOffset;
        isOnWall = CheckCollision(top, bottom, left - ON_WALL_CHECK_DIST, right + ON_WALL_CHECK_DIST);
        isOnLeftWall = CheckCollision(top, bottom, left - ON_WALL_CHECK_DIST, position.X);
        isOnRightWall = CheckCollision(top, bottom, position.X, right + ON_WALL_CHECK_DIST);
    }

    private void CheckOnGroundCollision(Vector2 position, out bool isOnGround)
    {
        float top = position.Y + bottomOffset;
        // HACK: fix jittery _isOnGround flag that mess with jump inputs
        float bottom = position.Y + bottomOffset + 0.01f;
        float left = position.X + leftOffset;
        float right = position.X + rightOffset;
        isOnGround = CheckCollision(top, bottom, left, right);
    }

    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        Debug.Assert(_texture is not null, "Texture should be loaded.");
        spriteBatch.Draw(
            _texture,
            ScreenPosition,
            null,
            Color.White,
            0,
            new Vector2(_texture.Width * _origin.X, _texture.Height * _origin.Y),
            new Vector2(1.0f / _texture.Width, 1.0f / _texture.Height) * _size * GameObject.PIXELS_PER_UNIT,
            SpriteEffects.None,
            0
        );
    }

}
