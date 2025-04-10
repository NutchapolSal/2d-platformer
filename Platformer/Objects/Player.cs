using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Objects;

public class Player : PlatformerObject
{
    protected SpriteFont? _debugFont;
    protected AnimatedSprite? _sprite;
    protected Func<ActionsState> _actionStrategy;
    protected ActionsState actions;
    private ActionsState _prevActions;

    protected SoundEffectInstance? _runningSfx;
    protected SoundEffectInstance? _slidingSfx;
    private SoundEffect? _throwSfx;

    protected const float GRAVITY = 320f;
    private const float MAX_JUMP_HEIGHT = 9f;
    private const float MAX_JUMP_SECONDS = 0.30f;
    private const float MAX_FALL_GRAVITY = JUMP_START_VELOCITY * 1.25f;
    private const float MAX_WALL_SLIDE_GRAVITY = MAX_FALL_GRAVITY * 0.25f;

    private const float SKIDDING_THRESHOLD = 1.25f;  // How slow player must be for skidding animation to stop

    // parabolic jump curve
    // https://www.desmos.com/calculator/a4psuiamfm
    // the *2 probably has something to do with l'hopital's rule
    private const float JUMP_START_VELOCITY = 1 / MAX_JUMP_SECONDS * 2 * MAX_JUMP_HEIGHT;
    private const float JUMP_RELEASE_PULL_FACTOR = 0.1f; // smaller = more pull
    private const float JUMP_GRACE_TIME = 0.1f;  // AKA coyote time
    private const float INPUT_JUMP_BUFFER_TIME = 0.1f;
    private const float INPUT_BOX_GRAB_BUFFER_TIME = 0.15f;

    private const float INPUT_SPEED = 30f;
    private const float INPUT_PULL_FACTOR = 0.2f; // smaller = more pull
    private const float INPUT_RELEASE_PULL_FACTOR = 0.4f; // smaller = more pull

    private const float WALL_CLIMBING_SPEED = 20f;
    private const float WALL_GRABSLIDE_SPEED = 40f;
    private const float WALL_CLIMB_PULL_FACTOR = 0.1f; // smaller = more pull
    private const float WALL_CLIMB_RELEASE_PULL_FACTOR = 0.1f; // smaller = more pull


    private const float WALL_SLIDE_GRAVITY = 0.15f * GRAVITY;
    // NOTE: I suck at naming things
    // How much velocity from falling to keep in percent
    // 0.0f - Resets Y velocity to zero
    // 1.0f - Transfer Y velocity from falling state (this only slows the acceleration, not velocity... not good)
    private const float WALL_SLIDE_GRAVITY_TRANSITION_SUSTAIN = 0.1f;
    private const float WALL_JUMP_FORCE_TIME = 0.16f;
    private const float WALL_JUMP_NEUTRAL_REPEL_X = 20f;
    private const float WALL_JUMP_PUSH_REPEL_BONUS_X = 20f;
    private const float WALL_JUMP_FORCE_TIME_PENALTY = 0.01f;  // How much time to increase forced velocity

    private const float BOX_THROW_VELOCITY = 45f;
    private const float BOX_THROW_UP_VELOCITY = 40f;

    private const float WALL_GRAB_STAMINA_DRAIN = 1f / 10f;
    private const float WALL_CLIMB_STAMINA_DRAIN = 1f / 1.5f;
    private const float WALL_GRABSLIDE_STAMINA_DRAIN = 1f / 30f;
    private const float WALL_GRAB_JUMP_STAMINA_SAP = 1f / 5f;

    private bool _throwRightOnNeutral = true;

    private bool _isJumping = false;
    private bool _isRunning = false;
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
    private float _wallClimbInputVY = 0;
    private float _forcedMoveXTimer = 0;
    private float _forcedMoveX = 0;

    private bool _autoBoxGrab = false;
    private float _autoBoxGrabTimer = 0;

    private String _animationName = "";

    private Box? _grabbedBox = null;
    private bool _isGrabbingWall = false;
    private float _wallGrabStamina = 1f;

    public delegate Box? BoxRequestHandler();
    private readonly BoxRequestHandler _findBox;
    public bool Dead { private set; get; }
    public bool Done { private set; get; }
    private readonly List<Player> _previousStatesDebug = [];

    protected float _alpha = 1f;

    public Player(TileMap referenceMap, BoxRequestHandler findBox, Func<ActionsState> actionStrategy) : base(referenceMap)
    {
        Size = new(2, 7);
        Origin = new(0.5f, 1f);
        Position = new Vector2(5, 0);

        _findBox = findBox;
        _actionStrategy = actionStrategy;
        _prevActions = ActionsState.DEFAULT;

        ResetState();
    }

    private Player CreateStateCopy()
    {
        var copy = new Player(_referenceMap, _findBox, _actionStrategy)
        {
            Velocity = Velocity,
            Position = Position,

            _isOnGround = _isOnGround,
            _justHitGround = _justHitGround,
            _isOnWall = _isOnWall,
            _isOnLeftWall = _isOnLeftWall,
            _isOnRightWall = _isOnRightWall,
            _isPushingWall = _isPushingWall,

            _throwRightOnNeutral = _throwRightOnNeutral,
            _isJumping = _isJumping,
            _isRunning = _isRunning,
            _lastPushingWall = _lastPushingWall,
            _jumpStartHeight = _jumpStartHeight,
            _jumpStartTime = _jumpStartTime,
            _autoJump = _autoJump,
            _drawFlipped = _drawFlipped,
            _jumpVY = _jumpVY,
            _jumpGraceTimer = _jumpGraceTimer,
            _autoJumpTimer = _autoJumpTimer,
            _gravityVY = _gravityVY,
            _inputVX = _inputVX,
            _wallClimbInputVY = _wallClimbInputVY,
            _forcedMoveXTimer = _forcedMoveXTimer,
            _forcedMoveX = _forcedMoveX,
            _animationName = _animationName,
            _grabbedBox = _grabbedBox,
            _isGrabbingWall = _isGrabbingWall,
            _wallGrabStamina = _wallGrabStamina,

            _autoBoxGrab = _autoBoxGrab,
            _autoBoxGrabTimer = _autoBoxGrabTimer,
        };
        return copy;
    }

    // ToString
    public override string ToString()
    {
        return $"{Position}\t{Velocity}\t{_isOnGround}\t{_justHitGround}\t{_isOnWall}\t{_isOnLeftWall}\t{_isOnRightWall}\t{_isPushingWall}\t{_throwRightOnNeutral}\t{_isJumping}\t{_isRunning}\t{_lastPushingWall}\t{_jumpStartHeight}\t{_jumpStartTime}\t{_autoJump}\t{_drawFlipped}\t{_jumpVY}\t{_jumpGraceTimer}\t{_autoJumpTimer}\t{_gravityVY}\t{_inputVX}\t{_wallClimbInputVY}\t{_forcedMoveXTimer}\t{_forcedMoveX}\t{_animationName}\t{_grabbedBox}\t{_isGrabbingWall}\t{_wallGrabStamina}\t{_autoBoxGrab}\t{_autoBoxGrabTimer}";
    }

    public override void ResetState()
    {
        base.ResetState();
        _throwRightOnNeutral = true;
        _isJumping = false;
        _isRunning = false;
        _lastPushingWall = false;  // For falling -> wallslide transition
        _jumpStartHeight = 0;
        _jumpStartTime = 0;
        _autoJump = false;  // Whether or not to perform jump without input
        _drawFlipped = false;  // Whether player is facing left or right
        _jumpVY = 0;
        _jumpGraceTimer = 0;
        _autoJumpTimer = 0;
        _gravityVY = 0;
        _inputVX = 0;
        _wallClimbInputVY = 0;
        _forcedMoveXTimer = 0;
        _forcedMoveX = 0;
        _grabbedBox = null;
        _isGrabbingWall = false;
        _wallGrabStamina = 1f;

        _autoBoxGrab = false;
        _autoBoxGrabTimer = 0;
    }

    public override void Destroy()
    {
        base.Destroy();
        if (_slidingSfx is SoundEffectInstance sfx)
        {
            sfx.Stop();
        }
        if (_runningSfx is SoundEffectInstance sfx2)
        {
            sfx2.Stop();
        }
    }


    public override void LoadContent(ContentManager content)
    {
        base.LoadContent(content);

        _sprite = new AnimatedSprite(content.Load<Texture2D>("Graphics/player_spritesheet_main"), 6, 7);
        DefineAnimationsOnSprite();

        _debugFont = content.Load<SpriteFont>("Fonts/JetBrains24");

        _runningSfx = content.Load<SoundEffect>("Audio/Sfx/running").CreateInstance();
        _runningSfx.IsLooped = true;
        _slidingSfx = content.Load<SoundEffect>("Audio/Sfx/sliding").CreateInstance();
        _slidingSfx.IsLooped = true;
        _throwSfx = content.Load<SoundEffect>("Audio/Sfx/throw");
    }

    protected void DefineAnimationsOnSprite()
    {
        Debug.Assert(_sprite != null, "player sprite sheet should be loaded");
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
        _sprite.DefineAnimation("grabbing-wall", (0, 3));
        _sprite.DefineAnimation("climbing-wall", new[] { (0, 3), (1, 3), (2, 3), (3, 3) }, 0.153f);
        _sprite.DefineAnimation("pushing-wall-hold", (4, 3));
        _sprite.DefineAnimation("pushing-wall", (5, 3));
        _sprite.DefineAnimation("running-hold", new[] { (0, 4), (1, 4), (2, 4), (3, 4), (4, 4), (5, 4), (0, 5), (1, 5) }, 0.076f);
        _sprite.DefineAnimation("running", new[] { (2, 5), (3, 5), (4, 5), (5, 5), (0, 6), (1, 6), (2, 6), (3, 6) }, 0.076f);
    }


    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        Debug.Assert(_sprite != null, "player sprite sheet should be loaded");

        base.Update(gameTime, parentTranslate);

        actions = !Dead ? _actionStrategy.Invoke() : ActionsState.DEFAULT;
        var pActions = Actions.ComputePressingState(_prevActions, actions);
        var rActions = Actions.ComputeReleasingState(_prevActions, actions);
        _prevActions = actions;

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

        ProcessJump(gameTime, actions, pActions);
        ProcessGravity(gameTime);

        // This line must be called before _isPushingWall = true.
        // and after (_isPushingWall && !_lastPushingWall)
        _lastPushingWall = _isPushingWall;

        if (actions.MoveLeft && !actions.MoveRight)
        {
            _isRunning = true;
            _inputVX = float.Lerp(-INPUT_SPEED, Velocity.X, MathF.Pow(INPUT_PULL_FACTOR, (float)gameTime.ElapsedGameTime.TotalSeconds * 10));
            _throwRightOnNeutral = false;
        }
        else if (actions.MoveRight && !actions.MoveLeft)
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

        if (_isGrabbingWall && actions.Up && !actions.Down)
        {
            _wallClimbInputVY = float.Lerp(-WALL_CLIMBING_SPEED, _wallClimbInputVY, MathF.Pow(WALL_CLIMB_PULL_FACTOR, (float)gameTime.ElapsedGameTime.TotalSeconds * 10));
        }
        else if (_isGrabbingWall && actions.Down && !actions.Up)
        {
            _wallClimbInputVY = float.Lerp(WALL_GRABSLIDE_SPEED, _wallClimbInputVY, MathF.Pow(WALL_CLIMB_PULL_FACTOR, (float)gameTime.ElapsedGameTime.TotalSeconds * 10));
        }
        else
        {
            _wallClimbInputVY = float.Lerp(0, _wallClimbInputVY, MathF.Pow(WALL_CLIMB_RELEASE_PULL_FACTOR, (float)gameTime.ElapsedGameTime.TotalSeconds * 10));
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
        Velocity.Y = _jumpVY + _gravityVY + _wallClimbInputVY;

        UpdateVelocity(gameTime);

        ProcessWallGrab(gameTime, actions, pActions);

        if ((pActions.Grab || (_autoBoxGrab && 0 < _autoBoxGrabTimer)) && _grabbedBox == null && !_isGrabbingWall)
        {
            var boxFound = _findBox.Invoke();
            if (boxFound != null)
            {
                _grabbedBox = boxFound;
                _grabbedBox.ActivateHold();
            }
            else
            {
                if (pActions.Grab)
                {
                    _autoBoxGrab = true;
                    _autoBoxGrabTimer = INPUT_BOX_GRAB_BUFFER_TIME;
                }
            }
        }

        if (_autoBoxGrab)
        {
            _autoBoxGrabTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_autoBoxGrabTimer < 0)
            {
                _autoBoxGrab = false;
            }
        }

        if ((actions.Grab || _autoBoxGrab) && _grabbedBox is Box box)
        {
            var boxTargetPos = Position;
            boxTargetPos.Y -= Size.Y;
            box.TargetPosition = boxTargetPos;
        }

        if (!(actions.Grab || _autoBoxGrab) && _grabbedBox != null)
        {
            var throwV = aimVector * BOX_THROW_VELOCITY;
            throwV.Y -= BOX_THROW_UP_VELOCITY;
            _grabbedBox.DeactivateHold(throwV);
            _grabbedBox = null;
            _throwSfx?.Play();
        }

        bool standing = (_isOnGround && !_isRunning && !_isPushingWall && MathF.Abs(Velocity.X) <= SKIDDING_THRESHOLD);
        bool skidding = (_isOnGround && !_isRunning && !_isPushingWall && MathF.Abs(Velocity.X) > SKIDDING_THRESHOLD);
        bool running = (_isOnGround && _isRunning && !_isPushingWall);
        bool jumping = (!_isOnGround && _isJumping && !_isPushingWall);
        bool falling = (!_isOnGround && !_isJumping && !_isPushingWall && !_isGrabbingWall);
        bool pushingWall = (_isOnGround && _isPushingWall);
        bool slidingWall = (!_isOnGround && _isPushingWall && !_isGrabbingWall);
        bool climbingWall = _isGrabbingWall && Velocity.Y < -0.3f;
        bool grabbingWall = _isGrabbingWall;

        // Animation
        if (standing) _animationName = "standing";
        else if (skidding) _animationName = "skidding";
        else if (running) _animationName = "running";
        else if (jumping) _animationName = "jumping";
        else if (falling) _animationName = "falling";
        else if (climbingWall) _animationName = "climbing-wall";
        else if (grabbingWall) _animationName = "grabbing-wall";
        else if (pushingWall) _animationName = "pushing-wall";
        else if (slidingWall) _animationName = "sliding-wall";

        _drawFlipped = Velocity.X < 0 || ((_isPushingWall || _isGrabbingWall) && _isOnLeftWall);

        _sprite.SetAnimation(_animationName);
        _sprite.Update(gameTime);

        // Sound
        if (running) _runningSfx?.Play(); else _runningSfx?.Stop();
        if (slidingWall || skidding) _slidingSfx?.Play(); else _slidingSfx?.Stop();

        if (DebugOptions.PLAYER_HISTORIC_DEBUG)
        {
            if (CheckTileMapCollision(Position))
            {
                Debug.Print("Player is colliding with tilemap");
            }
            _previousStatesDebug.Add(CreateStateCopy());
            if (_previousStatesDebug.Count > 20)
            {
                _previousStatesDebug.RemoveAt(0);
            }
        }

    }

    private void ProcessJump(GameTime gameTime, ActionsState actions, ActionsState pActions)
    {
        if (
            (
                pActions.Jump ||
                (!_isJumping && _autoJump && _autoJumpTimer > 0)
            ) &&
            (
                _isOnGround || _isOnWall ||  // Normal jump or Wall jump
                (!_isOnGround && _jumpGraceTimer > 0)  // Jump after leaving the ground
            )
        )
        {
            _isJumping = true;
            _jumpStartHeight = Position.Y;
            _jumpStartTime = gameTime.TotalGameTime.TotalSeconds;
            _jumpGraceTimer = 0;
            _autoJump = false;
            _autoJumpTimer = 0;
            if (!_isOnGround && _isOnWall)
            {
                if (!_isGrabbingWall)
                {
                    _forcedMoveX = WALL_JUMP_NEUTRAL_REPEL_X;
                    _forcedMoveX += (_isPushingWall) ? WALL_JUMP_PUSH_REPEL_BONUS_X : 0.0f;
                    _forcedMoveX *= (_isOnLeftWall) ? 1.0f : -1.0f;
                    _forcedMoveXTimer = WALL_JUMP_FORCE_TIME;
                    _forcedMoveXTimer += (_isPushingWall) ? WALL_JUMP_FORCE_TIME_PENALTY : 0.0f;
                }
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

        if (_isJumping && !this.actions.Jump)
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
    }

    private void ProcessGravity(GameTime gameTime)
    {
        if (!_isOnGround && !_isJumping && !(_isGrabbingWall && 0 < _wallGrabStamina))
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
    }

    private void ProcessWallGrab(GameTime gameTime, ActionsState actions, ActionsState pActions)
    {
        if (_isOnWall && actions.Grab && _grabbedBox is null)
        {
            _isGrabbingWall = true;
        }
        if (!_isOnWall || (_isGrabbingWall && !actions.Grab)) { _isGrabbingWall = false; }

        if (_isGrabbingWall)
        {
            float drain = WALL_GRAB_STAMINA_DRAIN;

            if (actions.Up && !actions.Down) { drain = WALL_CLIMB_STAMINA_DRAIN; }
            if (actions.Down && !actions.Up) { drain = WALL_GRABSLIDE_STAMINA_DRAIN; }

            _wallGrabStamina -= drain * (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (pActions.Jump) { _wallGrabStamina -= WALL_GRAB_JUMP_STAMINA_SAP; }
            if (_wallGrabStamina <= 0)
            {
                _isGrabbingWall = false;
                _wallGrabStamina = 0;
            }
        }
        if (_isOnGround) { _wallGrabStamina = 1f; }
    }

    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        base.Draw(spriteBatch, gameTime);

        Debug.Assert(_sprite != null, "player sprite sheet should be loaded");

        _sprite.Draw(
            spriteBatch,
            gameTime,
            ScreenPosition,
            Color.White * _alpha,
            0,
            new Vector2(_sprite.CellWidth * Origin.X, _sprite.CellHeight * Origin.Y),
            Vector2.One * (1 / 64f) * GameObject.PIXELS_PER_UNIT,
            _drawFlipped ? SpriteEffects.FlipHorizontally : SpriteEffects.None
        );
        var staminaString = "";
        if (_wallGrabStamina < 0.33f)
        {
            staminaString += "!";
        }
        if (_wallGrabStamina < 0.01f)
        {
            staminaString += "!";
        }
        spriteBatch.DrawString(_debugFont, staminaString, ScreenPositionO(new Vector2(2, -7)), Color.Red * _alpha);
        if (DebugOptions.SHOW_PLAYER_STATE)
        {
            var stateString = "";
            stateString += _isOnGround ? "G" : "_";
            stateString += _isOnLeftWall ? "<" : " ";
            stateString += _isOnWall ? "W" : "_";
            stateString += _isOnRightWall ? ">" : " ";
            stateString += _isPushingWall ? "S" : "_";
            stateString += _isJumping ? "J" : "_";
            stateString += _isGrabbingWall ? "G" : "_";
            spriteBatch.DrawString(_debugFont, stateString, ScreenPosition, Color.Orange);
            spriteBatch.DrawString(_debugFont, Velocity.ToString(), new Vector2(ScreenPosition.X, ScreenPosition.Y + 32), Color.LightPink);
            spriteBatch.DrawString(_debugFont, _animationName, new Vector2(ScreenPosition.X, ScreenPosition.Y + 64), Color.LightSeaGreen);
            spriteBatch.DrawString(_debugFont, _wallGrabStamina.ToString(), new Vector2(ScreenPosition.X, ScreenPosition.Y + 96), Color.LightBlue);
        }
    }

    public virtual void Die()
    {
        Dead = true;
        Done = true;
        // _animationName = "i used to be a parkourer like you. then i took a box in the face";
    }

    public virtual void Finish()
    {
        Done = true;
    }
}
