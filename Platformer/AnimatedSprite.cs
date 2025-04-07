using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer;

public class AnimatedSprite
{
    struct AnimationProps
    {
        public List<Rectangle> Rects;
        public float Duration;
        public bool IsLooping;
    }

    private Texture2D _spriteSheet;
    private int hFrames, vFrames;
    public readonly int CellWidth, CellHeight;
    private Dictionary<string, AnimationProps> _animation;
    private AnimationProps? _currentAnimation;
    private string _currentAnimationName = "";
    private float _elapsedTime;
    public bool CurrentCanEnd = true;
    private bool _hasEnded;  // For non-looping animation
    private int frameIndex;

    public event AnimationFinishedHandler? AnimationFinished;
    public delegate void AnimationFinishedHandler();

    public AnimatedSprite(Texture2D spriteSheet, int hFrames, int vFrames)
    {
        _spriteSheet = spriteSheet;
        this.hFrames = hFrames;
        this.vFrames = vFrames;
        CellWidth = _spriteSheet.Width / hFrames;
        CellHeight = _spriteSheet.Height / vFrames;
        _animation = new();
    }

    private Rectangle _getRectFromAtlas((int X, int Y) atlas)
    {
        return new Rectangle(CellWidth * atlas.X, CellHeight * atlas.Y, CellWidth, CellHeight);
    }

    public void DefineAnimation(string name, (int X, int Y) frameAtlas)
    {
        var props = new AnimationProps()
        {
            Rects = new List<Rectangle> { _getRectFromAtlas(frameAtlas) },
            Duration = 1f,
            IsLooping = true
        };
        _animation.Add(name, props);
    }

    public void DefineAnimation(string name, (int X, int Y)[] frameAtlases, float durationPerFrame, bool isLooping = true)
    {
        var spriteFrames = new List<Rectangle>();
        foreach (var atlas in frameAtlases)
        {
            spriteFrames.Add(_getRectFromAtlas(atlas));
        }
        var props = new AnimationProps()
        {
            Rects = spriteFrames,
            Duration = durationPerFrame,
            IsLooping = isLooping
        };
        _animation.Add(name, props);
    }

    /// Plays instantly
    public void SetAnimation(string name)
    {
        if (!_animation.ContainsKey(name)) return;
        if (_currentAnimationName == name) return;

        _currentAnimationName = name;
        _currentAnimation = _animation[name];
        _elapsedTime = 0;
        _hasEnded = false;
        CurrentCanEnd = !_currentAnimation.Value.IsLooping;
    }

    public void Update(GameTime gameTime)
    {
        Debug.Assert(_currentAnimation != null, "Must set animation first (did you enter animation name correctly?)");

        if (_hasEnded) return;

        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        var rects = _currentAnimation.Value.Rects;
        var duration = _currentAnimation.Value.Duration;
        var isLooping = _currentAnimation.Value.IsLooping;

        _elapsedTime += deltaTime;

        frameIndex = (int)(_elapsedTime / duration);
        if (frameIndex >= rects.Count)
        {
            if (isLooping)
                frameIndex = frameIndex % rects.Count;
            else
            {
                frameIndex = rects.Count - 1;
                if (!_hasEnded)
                {
                    _hasEnded = true;
                    AnimationFinished?.Invoke();
                }
            }
        }
    }

    public void Draw(SpriteBatch spriteBatch, GameTime gameTime, Vector2 position, Color color, float rotation, Vector2 origin, Vector2 scale, SpriteEffects effects)
    {
        Debug.Assert(_currentAnimation != null, "Must set animation before drawing (did you enter animation name correctly?)");

        var sourceRectangle = _currentAnimation.Value.Rects[frameIndex];
        spriteBatch.Draw(
            _spriteSheet,
            position,
            sourceRectangle,
            color,
            rotation,
            origin,
            scale,
            effects,
            0
        );
    }
}
