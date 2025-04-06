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
    private SpriteFont? _debugFont;
    private Texture2D? _texture;
    private AnimatedSprite? _sprite;
    private Vector2 _forcedVelocity;  // Wall jumps, moving obstacles, etc.
    private readonly TileMap _referenceMap;

    private static Vector2 _size = new(2, 7);
    private static Vector2 _origin = new(0.5f, 1f);
    private static readonly float topOffset = -(_size.Y * _origin.Y);
    private static readonly float bottomOffset = _size.Y * (1 - _origin.Y);
    private static readonly float leftOffset = -(_size.X * _origin.X);
    private static readonly float rightOffset = _size.X * (1 - _origin.X);

    private const float GRAVITY = 320f;
    private const float MAX_JUMP_HEIGHT = 9f;
    private const float MAX_JUMP_SECONDS = 0.30f;
    private const float MAX_FALL_GRAVITY = 120f;
    private const float MAX_WALL_SLIDE_GRAVITY = MAX_FALL_GRAVITY * 0.125f;

    private const float SKIDDING_THRESHOLD = 1.25f;  // How slow player must be for skidding animation to stop

    // parabolic jump curve
    // https://www.desmos.com/calculator/a4psuiamfm
    // the *2 probably has something to do with l'hopital's rule
    private const float JUMP_START_VELOCITY = (1 / MAX_JUMP_SECONDS) * 2 * MAX_JUMP_HEIGHT;
    private const float JUMP_RELEASE_PULL_FACTOR = 0.1f; // smaller = more pull
    private const float JUMP_GRACE_TIME = 0.1f;  // AKA coyote time
    private const float INPUT_JUMP_BUFFER_TIME = 0.1f;

    private const float INPUT_SPEED = 30f;
    private const float INPUT_PULL_FACTOR = 0.2f; // smaller = more pull
    private const float INPUT_RELEASE_PULL_FACTOR = 0.4f; // smaller = more pull


    private const float WALL_SLIDE_GRAVITY = 0.15f * GRAVITY;
    // NOTE: I suck at naming things
    // How much velocity from falling to keep in percent
    // 0.0f - Resets Y velocity to zero
    // 1.0f - Transfer Y velocity from falling state (this only slows the acceleration, not velocity... not good)
    private const float WALL_SLIDE_GRAVITY_TRANSITION_SUSTAIN = 0.1f;
    private const float ON_WALL_CHECK_DIST = 0.5f;
    private const float WALL_JUMP_FORCE_TIME = 0.16f;
    private const float WALL_JUMP_NEUTRAL_REPEL_X = 20f;
    private const float WALL_JUMP_PUSH_REPEL_BONUS_X = 20f;
    private const float WALL_JUMP_FORCE_TIME_PENALTY = 0.01f;  // How much time to increase forced velocity

    private const float BOX_THROW_VELOCITY = 45f;
    private const float BOX_THROW_UP_VELOCITY = 40f;

    private bool _throwRightOnNeutral = true;

    private bool _isOnGround;
    private bool _isJumping = false;
    private bool _isRunning = false;
    private bool _isOnWall;
    private bool _isOnLeftWall;
    private bool _isOnRightWall;
    private bool _isPushingWall;  // Use for both _isOnGround and Velocity.Y < 0
    private bool _lastPushingWall = false;  // For falling -> wallslide transition

    private float _jumpStartHeight = 0;
    private double _jumpStartTime = 0;

    private bool _autoJump = false;  // Whether or not to perform jump without input
    private bool _drawFlipped = false;  // Whether player is facing left or right

    private float _jumpVY = 0;
    private float _jumpGraceTimer = 0;
    private float _autoJumpTimer = 0;
    private float _gravityVY = 0;
    private float _inputVX = 0;
    private float _forcedMoveXTimer = 0;
    private float _forcedMoveX = 0;

    private String _animationName = "";

    private Box? _grabbedBox = null;

    public delegate Box? BoxRequestHandler();
    private readonly BoxRequestHandler _findBox;

    private String _animation = "";

    public Player(TileMap referenceMap, BoxRequestHandler findBox)
    {
        _referenceMap = referenceMap;
        Position = new Vector2(5, 0);
        _isOnGround = false;

        _findBox = findBox;
    }

    public override void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("Graphics/rect-cornered");

        _sprite = new AnimatedSprite(content.Load<Texture2D>("Graphics/player_spritesheet"), 6, 6);
        _sprite.DefineAnimation("standing", (0, 0));
        _sprite.DefineAnimation("picking-up", new[] { (1, 0), (2, 0), (3, 0), (4, 0) }, 0.076f);
        _sprite.DefineAnimation("standing-hold", (5, 0));
        _sprite.DefineAnimation("throwing", new[] { (0, 1), (1, 1), (2, 1), (3, 1) }, 0.076f);
        _sprite.DefineAnimation("jumping-hold", (4, 1));
        _sprite.DefineAnimation("jumping", (5, 1));
        _sprite.DefineAnimation("falling-hold", (0, 2));
        _sprite.DefineAnimation("falling", (1, 2));
        _sprite.DefineAnimation("skidding-hold", (2, 2));
        _sprite.DefineAnimation("skidding", (3, 2));
        _sprite.DefineAnimation("sliding-wall-hold", (4, 2));
        _sprite.DefineAnimation("sliding-wall", (5, 2));
        _sprite.DefineAnimation("pushing-wall-hold", (0, 3));
        _sprite.DefineAnimation("pushing-wall", (1, 3));
        _sprite.DefineAnimation("running-hold", new[] { (2, 3), (3, 3), (4, 3), (5, 3), (0, 4), (1, 4), (2, 4), (3, 4) }, 0.076f);
        _sprite.DefineAnimation("running", new[] { (4, 4), (5, 4), (0, 5), (1, 5), (2, 5), (3, 5), (4, 5), (5, 5) }, 0.076f);

        _debugFont = content.Load<SpriteFont>("Fonts/JetBrains24");
    }

    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        Debug.Assert(_sprite != null, "player sprite sheet should be loaded");

        base.Update(gameTime, parentTranslate);

        var actions = Actions.GetState();
        var pActions = Actions.GetPressingState();
        var rActions = Actions.GetReleasingState();
        var aimVector = new Vector2(
            (actions.MoveLeft ? -1 : 0) + (actions.MoveRight ? 1 : 0),
            (actions.Up ? -1 : 0) + (actions.Down ? 1 : 0)
        );
        if (aimVector.X != 0 || aimVector.Y != 0)
        {
            aimVector.Normalize();
        }
        else
        {
            aimVector.X = _throwRightOnNeutral ? 1 : -1;
            aimVector.Y = 0;
        }

        if (
            (
                pActions.Jump ||
                (!_isJumping && _autoJump && _autoJumpTimer > 0)
            ) &&
            (
                (_isOnGround || _isOnWall) ||  // Normal jump or Wall jump
                (!_isOnGround && _jumpGraceTimer > 0)  // Jump after leaving the ground
            ))
        {
            _isJumping = true;
            _jumpStartHeight = Position.Y;
            _jumpStartTime = gameTime.TotalGameTime.TotalSeconds;
            _jumpGraceTimer = 0;
            _autoJump = false;
            _autoJumpTimer = 0;
            if (!_isOnGround && _isOnWall)
            {
                _forcedMoveX = WALL_JUMP_NEUTRAL_REPEL_X;
                _forcedMoveX += (_isPushingWall) ? WALL_JUMP_PUSH_REPEL_BONUS_X : 0.0f;
                _forcedMoveX *= (_isOnLeftWall) ? 1.0f : -1.0f;
                _forcedMoveXTimer = WALL_JUMP_FORCE_TIME;
                _forcedMoveXTimer += (_isPushingWall) ? WALL_JUMP_FORCE_TIME_PENALTY : 0.0f;
                _throwRightOnNeutral = _isOnLeftWall;
            }
        }

        if (_autoJumpTimer > 0)
        {
            if (_autoJump)
            {
                _autoJumpTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
                if (_autoJumpTimer <= 0)
                    _autoJump = false;
            }
            else
                _autoJumpTimer = 0;
        }

        if (pActions.Jump && !_autoJump && !_isOnGround)
        {
            _autoJump = true;
            _autoJumpTimer = INPUT_JUMP_BUFFER_TIME;
        }

        if (_isOnGround && !_isJumping)
        {
            _jumpGraceTimer = JUMP_GRACE_TIME;
        }
        else if (_jumpGraceTimer > 0)
        {
            _jumpGraceTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        }

        if (_isJumping)
        {
            var timeSinceJump = gameTime.TotalGameTime.TotalSeconds - _jumpStartTime;
            if (MAX_JUMP_SECONDS < timeSinceJump)
            {
                _isJumping = false;
                _jumpVY = 0;
            }
            else
            {
                var remainingJumpTime = MAX_JUMP_SECONDS - timeSinceJump;
                _jumpVY = -JUMP_START_VELOCITY * (float)(remainingJumpTime / MAX_JUMP_SECONDS);
            }
        }

        if (_isJumping && !actions.Jump)
        {
            _isJumping = false;
        }
        if (!_isJumping && _jumpVY != 0)
        {
            _jumpVY = float.Lerp(0, _jumpVY, MathF.Pow(JUMP_RELEASE_PULL_FACTOR, (float)gameTime.ElapsedGameTime.TotalSeconds * 10));
            if (float.Abs(_jumpVY) < 0.1f)
            {
                _jumpVY = 0;
            }
        }

        if (!_isOnGround && !_isJumping)
        {
            var gravity = _isPushingWall ? WALL_SLIDE_GRAVITY : GRAVITY;
            if (_isPushingWall && !_lastPushingWall)  // First frame of pushing
            {
                _gravityVY *= WALL_SLIDE_GRAVITY_TRANSITION_SUSTAIN;
            }
            _gravityVY += gravity * (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (_isPushingWall)
                _gravityVY = MathF.Min(_gravityVY, MAX_WALL_SLIDE_GRAVITY);
            else
                _gravityVY = MathF.Min(_gravityVY, MAX_FALL_GRAVITY);
        }
        else { _gravityVY = 0; }

        // This line must be called before _isPushingWall = true.
        // and after (_isPushingWall && !_lastPushingWall)
        _lastPushingWall = _isPushingWall;

        if (actions.MoveLeft)
        {
            _isRunning = true;
            _inputVX = float.Lerp(-INPUT_SPEED, Velocity.X, MathF.Pow(INPUT_PULL_FACTOR, (float)gameTime.ElapsedGameTime.TotalSeconds * 10));
            _throwRightOnNeutral = false;
        }
        else if (actions.MoveRight)
        {
            _isRunning = true;
            _inputVX = float.Lerp(INPUT_SPEED, Velocity.X, MathF.Pow(INPUT_PULL_FACTOR, (float)gameTime.ElapsedGameTime.TotalSeconds * 10));
            _throwRightOnNeutral = true;
        }
        else
        {
            _isRunning = false;
            _inputVX = float.Lerp(0, Velocity.X, MathF.Pow(INPUT_RELEASE_PULL_FACTOR, (float)gameTime.ElapsedGameTime.TotalSeconds * 10));
        }

        if (_forcedMoveXTimer > 0)
        {
            _forcedMoveXTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
            Velocity.X = _forcedMoveX;
        }
        else
        {
            Velocity.X = _inputVX;
        }
        Velocity.Y = _jumpVY + _gravityVY;

        var length = Velocity.Length() * (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (0 == length)
        {
            _isPushingWall = false;
        }
        else // 0 < length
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
                out _isOnWall,
                out _isOnLeftWall,
                out _isOnRightWall
            );
            _isPushingWall = false;
            if (CheckCollision(new Vector2(newPosition.X, originalPosition.Y)))
            {
                if (0 != direction.X)
                {
                    Velocity.X = 0;
                    _isPushingWall = true;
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

        // Animation
        if (_isOnGround && !_isRunning && !_isPushingWall && MathF.Abs(Velocity.X) <= SKIDDING_THRESHOLD)
            _animationName = "standing";
        else if (_isOnGround && !_isRunning && !_isPushingWall && MathF.Abs(Velocity.X) > SKIDDING_THRESHOLD)
            _animationName = "skidding";
        else if (_isOnGround && _isRunning && !_isPushingWall)
            _animationName = "running";
        else if (!_isOnGround && _isJumping && !_isPushingWall)
            _animationName = "jumping";
        else if (!_isOnGround && !_isJumping && !_isPushingWall)
            _animationName = "falling";
        else if (_isOnGround && _isPushingWall)
            _animationName = "pushing-wall";
        else if (!_isOnGround && _isPushingWall)
            _animationName = "sliding-wall";

        _drawFlipped = Velocity.X < 0 || (_isPushingWall && _isOnLeftWall);

        _sprite.SetAnimation(_animationName);
        _sprite.Update(gameTime);

        if (pActions.Grab)
        {
            var boxFound = _findBox.Invoke();
            if (boxFound != null)
            {
                _grabbedBox = boxFound;
                _grabbedBox.ActivateHold();
            }
        }

        if (actions.Grab && _grabbedBox is Box box)
        {
            box.Position = Position;
            box.Position.Y -= _size.Y;
        }

        if (rActions.Grab)
        {
            if (_grabbedBox != null)
            {
                var throwV = aimVector * BOX_THROW_VELOCITY;
                throwV.Y -= BOX_THROW_UP_VELOCITY;
                _grabbedBox.DeactivateHold(throwV);
                _grabbedBox = null;
            }
        }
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
        Debug.Assert(_texture != null, "_texture should be loaded");
        Debug.Assert(_sprite != null, "player sprite sheet should be loaded");

        spriteBatch.Draw(
            _texture,
            ScreenPosition,
            null,
            Color.White,
            0,
            new Vector2(_texture.Width * _origin.X, _texture.Height * _origin.Y),
            // Vector2.Zero,
            new Vector2(1.0f / _texture.Width, 1.0f / _texture.Height) * _size * GameObject.PIXELS_PER_UNIT,
            SpriteEffects.None,
            0
        );
        _sprite.Draw(
            spriteBatch,
            gameTime,
            ScreenPosition,
            Color.White,
            0,
            new Vector2(_sprite.CellWidth * _origin.X, _sprite.CellHeight * _origin.Y),
            new Vector2(1, 1) * 0.25f,
            _drawFlipped ? SpriteEffects.FlipHorizontally : SpriteEffects.None
        );
        var stateString = "";
        stateString += _isOnGround ? "G" : "_";
        stateString += _isOnLeftWall ? "<" : " ";
        stateString += _isOnWall ? "W" : "_";
        stateString += _isOnRightWall ? ">" : " ";
        stateString += _isPushingWall ? "S" : "_";
        stateString += _isJumping ? "J" : "_";
        spriteBatch.DrawString(_debugFont, stateString, ScreenPosition, Color.Orange);
        spriteBatch.DrawString(_debugFont, Velocity.ToString(), new Vector2(ScreenPosition.X, ScreenPosition.Y + 32), Color.LightPink);
        spriteBatch.DrawString(_debugFont, _animationName, new Vector2(ScreenPosition.X, ScreenPosition.Y + 64), Color.LightSeaGreen);
    }
}
