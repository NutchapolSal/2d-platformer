using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Myra.Graphics2D.UI;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System;

namespace Platformer.Scene;

public class MenuBackgroundScene : AbstractScene
{
    public override Color BackgroundColor => new(69, 41, 63);

    private readonly Random _rand = new();

    private SceneManager? _sceneManager;
    private readonly Func<AbstractScene> _sceneMaker;

    public MenuBackgroundScene() : this(() => new MenuScene())
    {
    }

    public MenuBackgroundScene(Func<AbstractScene> sceneMaker) : base()
    {
        _sceneMaker = sceneMaker;
    }

    public override void Initialize(Game game, SaveData sd)
    {
        _sceneManager = new SceneManager(game, sd, _sceneMaker.Invoke());
        _sceneManager.UpperSceneChanged += ChangeUpperScene;

        _sceneManager.Initialize();

        children = [
            // scene objects...
        ];
    }

    public override void LoadContent(ContentManager content)
    {
        Debug.Assert(_sceneManager is not null);
        _sceneManager.LoadContent(content);

        base.LoadContent(content);
    }

    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        Debug.Assert(_sceneManager is not null);

        base.Update(gameTime, parentTranslate);
        UpdateChildren(gameTime);
        _sceneManager.Update(gameTime, parentTranslate);
    }

    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        Debug.Assert(_sceneManager is not null);

        DrawChildren(spriteBatch, gameTime);
        _sceneManager.Draw(spriteBatch, gameTime);
    }

    public override Desktop? DrawMyra()
    {
        Debug.Assert(_sceneManager is not null);
        return _sceneManager.DrawMyra();
    }

}
