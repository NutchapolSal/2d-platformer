using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
namespace Platformer;

public class Box : PlatformerObject
{
    private SoundEffectInstance? _hitGroundSfx;

    private const float GRAVITY = 320f;
    private const float MAX_FALL_GRAVITY = 60f;
    private const float FRICTION_FACTOR = 0.2f;
    private float _gravityVY = 0;
    public bool IsHeld { get; private set; } = false;

    public Box(TileMap referenceMap) : base(referenceMap)
    {
        Size = new Vector2(4, 4);
        Origin = new(0.5f, 1f);

        Position = new Vector2(24, -5);
    }

    public override void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("Graphics/rect-cornered");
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

        if (IsHeld) { return; }

        if (_justHitGround) _hitGroundSfx?.Play();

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
}
