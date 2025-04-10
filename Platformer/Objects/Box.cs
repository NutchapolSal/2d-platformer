using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
namespace Platformer.Objects;

public class Box : PlatformerObject
{
    private SoundEffectInstance? _hitGroundSfx;
    protected Texture2D? _texture;


    private const float GRAVITY = 320f;
    private const float MAX_FALL_GRAVITY = 60f;
    private const float FRICTION_FACTOR = 0.2f;
    private float _gravityVY = 0;
    public bool IsHeld { get; private set; } = false;
    public Vector2? TargetPosition;
    private bool _firstSound = true;

    public Box(TileMap referenceMap) : base(referenceMap)
    {
        Size = new Vector2(4, 4);
        Origin = new(0.5f, 1f);

        Position = new Vector2(24, -5);
    }

    public override void LoadContent(ContentManager content)
    {
        base.LoadContent(content);
        _texture = content.Load<Texture2D>("Graphics/box");
        _hitGroundSfx = content.Load<SoundEffect>("Audio/Sfx/hit_ground").CreateInstance();
        _hitGroundSfx.IsLooped = false;
    }

    public void ActivateHold()
    {
        IsHeld = true;
    }

    public void DeactivateHold(Vector2 parentVelocity)
    {
        IsHeld = false;
        Velocity = parentVelocity;
        _gravityVY = Velocity.Y;
        _isOnGround = false;
    }

    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        base.Update(gameTime, parentTranslate);

        if (IsHeld)
        {
            if (TargetPosition is Vector2 tPos)
            {
                Velocity = ((tPos - Position) / (float)gameTime.ElapsedGameTime.TotalSeconds) * 0.5f;
                UpdateVelocity(gameTime);
            }
            return;
        }

        if (_justHitGround)
        {
            if (_firstSound) { _firstSound = false; }
            else { _hitGroundSfx?.Play(); }
        }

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

        UpdateVelocity(gameTime);
    }

    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        base.Draw(spriteBatch, gameTime);

        Debug.Assert(_texture != null, "Box texture should be loaded");

        spriteBatch.Draw(
            _texture,
            ScreenPosition,
            null,
            Color.White,
            0,
            new Vector2(_texture.Width * Origin.X, _texture.Height * Origin.Y),
            new Vector2(1.0f / _texture.Width, 1.0f / _texture.Height) * Size * GameObject.PIXELS_PER_UNIT,
            SpriteEffects.None,
            0
        );
    }
}
