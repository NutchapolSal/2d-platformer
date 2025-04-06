using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer;

public class AnimatedSprite
{
    private Texture2D _spriteSheet;
    private int hFrames, vFrames;
    public readonly int CellWidth, CellHeight;
    private Dictionary<string, List<Rectangle>> _animation;
    private Dictionary<string, float> _durationMap;
    private Dictionary<string, bool> _loopMap;
    private List<Rectangle>? _currentAnimation;
    private string _currentAnimationName = "";
    private float _currentDuration;
    private bool _currentIsLooping;
    private float _elapsedTime;

    public AnimatedSprite(Texture2D spriteSheet, int hFrames, int vFrames)
    {
        _spriteSheet = spriteSheet;
        this.hFrames = hFrames;
        this.vFrames = vFrames;
        CellWidth = _spriteSheet.Width / hFrames;
        CellHeight = _spriteSheet.Height / vFrames;
        _animation = new();
        _durationMap = new();
        _loopMap = new();
    }

    private Rectangle _getRectFromAtlas((int X, int Y) atlas)
    {
        return new Rectangle(CellWidth * atlas.X, CellHeight * atlas.Y, CellWidth, CellHeight);
    }

    public void DefineAnimation(string name, (int X, int Y) frameAtlas)
    {
        _animation.Add(name, new List<Rectangle> { _getRectFromAtlas(frameAtlas) });
        _durationMap.Add(name, 1);
        _loopMap.Add(name, false);
    }

    public void DefineAnimation(string name, (int X, int Y)[] frameAtlases, float durationPerFrame, bool isLooping = true)
    {
        var spriteFrames = new List<Rectangle>();
        foreach (var atlas in frameAtlases)
        {
            spriteFrames.Add(_getRectFromAtlas(atlas));
        }
        _animation.Add(name, spriteFrames);
        _durationMap.Add(name, durationPerFrame);
        _loopMap.Add(name, isLooping);
    }

    /// Plays instantly
    public void SetAnimation(string name)
    {
        if (!_animation.ContainsKey(name)) return;
        if (_currentAnimationName == name) return;

        _currentAnimationName = name;
        _currentAnimation = _animation[name];
        _currentDuration = _durationMap[name];
        _currentIsLooping = _loopMap[name];
        _elapsedTime = 0;
    }

    public void Update(GameTime gameTime)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _elapsedTime += deltaTime;
    }

    public void Draw(SpriteBatch spriteBatch, GameTime gameTime, Vector2 position, Color color, float rotation, Vector2 origin, Vector2 scale, SpriteEffects effects)
    {
        Debug.Assert(_currentAnimation != null, "Must set animation before drawing (did you enter animation name correctly?)");

        int frameIndex = (int)(_elapsedTime / _currentDuration);
        if (frameIndex >= _currentAnimation.Count)
        {
            if (_currentIsLooping)
                frameIndex = frameIndex % _currentAnimation.Count;
            else
                frameIndex = _currentAnimation.Count - 1;
        }
        var sourceRectangle = _currentAnimation[frameIndex];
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
