using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
namespace Platformer;

public class PlatformerObject : GameObject
{
    protected Texture2D? _rectTexture;

    protected readonly TileMap _referenceMap;
    public Vector2 Size = new(1, 1);
    public Vector2 Origin = new(0.5f, 1);

    public float TopOffset => -Size.Y * Origin.Y;
    public float BottomOffset => Size.Y * (1 - Origin.Y);

    public float LeftOffset => -Size.X * Origin.X;
    public float RightOffset => Size.X * (1 - Origin.X);

    protected const float ON_WALL_CHECK_DIST = 0.5f;
    protected bool _isOnGround = false;
    protected bool _justHitGround = false;
    protected bool _isOnWall = false;
    protected bool _isOnLeftWall = false;
    protected bool _isOnRightWall = false;
    protected bool _isPushingWall = false;   // Use for both _isOnGround and Velocity.Y < 0

    public PlatformerObject(TileMap referenceMap)
    {
        _referenceMap = referenceMap;
    }

    public virtual void ResetState()
    {
        Velocity = Vector2.Zero;
        _isOnGround = false;
        _justHitGround = false;
        _isOnWall = false;
        _isOnLeftWall = false;
        _isOnRightWall = false;
        _isPushingWall = false;
    }

    public override void LoadContent(ContentManager content)
    {
        _rectTexture = content.Load<Texture2D>("Graphics/rect-cornered");
    }

    protected void UpdateVelocity(GameTime gameTime)
    {
        var length = Velocity.Length() * (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (0 == length)
        {
            _isPushingWall = false;
            _justHitGround = false;
        }
        else // 0 < length
        {
            var direction = Velocity;
            direction.Normalize();

            var originalPosition = Position;
            var newPosition = originalPosition + direction * length;

            float newTop = Position.Y + TopOffset;
            float newBottom = Position.Y + BottomOffset;
            float newLeft = Position.X + LeftOffset;
            float newRight = Position.X + RightOffset;

            CheckOnTileMapWallCollision(
                new Vector2(newPosition.X, originalPosition.Y),
                out _isOnWall,
                out _isOnLeftWall,
                out _isOnRightWall
            );
            _isPushingWall = false;
            if (CheckTileMapCollision(new Vector2(newPosition.X, originalPosition.Y)))
            {
                if (0 != direction.X)
                {
                    Velocity.X = 0;
                    _isPushingWall = true;
                }

                if (0 < direction.X)
                {
                    newPosition.X = _referenceMap.TileToWorld(MathF.Ceiling(_referenceMap.WorldToTile(newRight))) - RightOffset;
                }
                else if (direction.X < 0)
                {
                    newPosition.X = _referenceMap.TileToWorld(MathF.Floor(_referenceMap.WorldToTile(newLeft))) - LeftOffset;
                }
            } // horizontal collision resolve

            bool lastOnGround = _isOnGround;
            CheckOnTileMapGroundCollision(
                new Vector2(originalPosition.X, newPosition.Y),
                out _isOnGround
            );
            _justHitGround = _isOnGround && !lastOnGround;
            if (CheckTileMapCollision(new Vector2(originalPosition.X, newPosition.Y)))
            {
                if (0 < direction.Y)
                {
                    newPosition.Y = _referenceMap.TileToWorld(MathF.Ceiling(_referenceMap.WorldToTile(newBottom))) - BottomOffset;
                    Velocity.Y = 0;
                }
                else if (direction.Y < 0)
                {
                    newPosition.Y = _referenceMap.TileToWorld(MathF.Floor(_referenceMap.WorldToTile(newTop))) - TopOffset;
                    Velocity.Y = 0;
                }

            } // vertical collision resolve

            Position = newPosition;

        } // Velocity.Length > 0
    }

    protected bool CheckTileMapCollision(float top, float bottom, float left, float right)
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
    protected bool CheckTileMapCollision(Vector2 position)
    {
        float top = position.Y + TopOffset;
        float bottom = position.Y + BottomOffset;
        float left = position.X + LeftOffset;
        float right = position.X + RightOffset;
        return CheckTileMapCollision(top, bottom, left, right);
    }

    protected void CheckOnTileMapWallCollision(Vector2 position, out bool isOnWall, out bool isOnLeftWall, out bool isOnRightWall)
    {
        float top = position.Y + TopOffset;
        float bottom = position.Y + BottomOffset;
        float left = position.X + LeftOffset;
        float right = position.X + RightOffset;
        isOnWall = CheckTileMapCollision(top, bottom, left - ON_WALL_CHECK_DIST, right + ON_WALL_CHECK_DIST);
        isOnLeftWall = CheckTileMapCollision(top, bottom, left - ON_WALL_CHECK_DIST, position.X);
        isOnRightWall = CheckTileMapCollision(top, bottom, position.X, right + ON_WALL_CHECK_DIST);
    }

    protected void CheckOnTileMapGroundCollision(Vector2 position, out bool isOnGround)
    {
        float top = position.Y + BottomOffset;
        // HACK: fix jittery _isOnGround flag that mess with jump inputs
        float bottom = position.Y + BottomOffset + 0.01f;
        float left = position.X + LeftOffset;
        float right = position.X + RightOffset;
        isOnGround = CheckTileMapCollision(top, bottom, left, right);
    }

    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        if (!DebugOptions.SHOW_OBJ_BOXES) { return; }

        Debug.Assert(_rectTexture is not null, "Texture should be loaded.");
        spriteBatch.Draw(
            _rectTexture,
            ScreenPosition,
            null,
            Color.White,
            0,
            new Vector2(_rectTexture.Width * Origin.X, _rectTexture.Height * Origin.Y),
            new Vector2(1.0f / _rectTexture.Width, 1.0f / _rectTexture.Height) * Size * GameObject.PIXELS_PER_UNIT,
            SpriteEffects.None,
            0
        );
    }

    public bool CheckObjectCollision(PlatformerObject other)
    {
        float top = Position.Y + TopOffset;
        float bottom = Position.Y + BottomOffset;
        float left = Position.X + LeftOffset;
        float right = Position.X + RightOffset;

        float otherTop = other.Position.Y + other.TopOffset;
        float otherBottom = other.Position.Y + other.BottomOffset;
        float otherLeft = other.Position.X + other.LeftOffset;
        float otherRight = other.Position.X + other.RightOffset;

        var yOverlap = top < otherBottom && otherTop < bottom;
        var xOverlap = left < otherRight && otherLeft < right;
        return xOverlap && yOverlap;
    }

    public bool CheckAABBCollision(float top, float bottom, float left, float right)
    {
        float thisTop = Position.Y + TopOffset;
        float thisBottom = Position.Y + BottomOffset;
        float thisLeft = Position.X + LeftOffset;
        float thisRight = Position.X + RightOffset;

        var yOverlap = thisTop < bottom && top < thisBottom;
        var xOverlap = thisLeft < right && left < thisRight;
        return xOverlap && yOverlap;
    }

    public bool CheckAABBCoversEntirely(float top, float bottom, float left, float right)
    {
        float thisTop = Position.Y + TopOffset;
        float thisBottom = Position.Y + BottomOffset;
        float thisLeft = Position.X + LeftOffset;
        float thisRight = Position.X + RightOffset;

        var yCovers = thisTop <= bottom && thisBottom <= bottom &&
                          top <= thisTop && top <= thisBottom;
        var xCovers = thisLeft <= right && thisRight <= right &&
                            left <= thisLeft && left <= thisRight;
        return xCovers && yCovers;
    }

    public bool CheckPositionInsideAABB(float top, float bottom, float left, float right)
    {
        return top < Position.Y && Position.Y <= bottom &&
               left < Position.X && Position.X <= right;
    }
}
