using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Myra.Graphics2D.UI;
using Platformer.Scene;

namespace Platformer;

public class SceneManager
{
    private readonly Game _game;
    private readonly SaveData _saveData;
    private bool _justChangedScene;
    public AbstractScene CurrentScene { get; private set; }
    public event SceneChangedHandler? UpperSceneChanged;
    private readonly List<AbstractScene> _scenesToDestroy = [];

    public SceneManager(Game game, SaveData saveData, AbstractScene scene)
    {
        _game = game;
        _saveData = saveData;
        CurrentScene = scene;
        CurrentScene.SceneChanged += ChangeScene;
        CurrentScene.UpperSceneChanged += ChangeUpperScene;
    }

    private void ChangeScene(AbstractScene newScene)
    {
        // The scene invoking the event must be the current scene

        CurrentScene.SceneChanged -= ChangeScene;
        CurrentScene.UpperSceneChanged -= ChangeUpperScene;
        CurrentScene.MarkForDestroy();
        _scenesToDestroy.Add(CurrentScene);
        CurrentScene = newScene;
        CurrentScene.SceneChanged += ChangeScene;
        CurrentScene.UpperSceneChanged += ChangeUpperScene;

        CurrentScene.Initialize(_game, _saveData);
        CurrentScene.LoadContent(_game.Content);
        _justChangedScene = true;
    }

    private void ChangeUpperScene(AbstractScene newScene)
    {
        // The scene invoking the event must be the current scene
        if (UpperSceneChanged is not null) { UpperSceneChanged(newScene); }
        else { ChangeScene(newScene); }
    }

    public void Initialize()
    {
        CurrentScene.Initialize(_game, _saveData);
    }

    public void LoadContent(ContentManager content)
    {
        CurrentScene.LoadContent(content);
    }

    public void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        _justChangedScene = false;
        CurrentScene.Update(gameTime, parentTranslate);

        _scenesToDestroy.RemoveAll(scene =>
        {
            scene.Destroy();
            return scene.Destroyed;
        });
    }

    public void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        if (_justChangedScene) return;
        CurrentScene.Draw(spriteBatch, gameTime);
    }

    public Desktop? DrawMyra()
    {
        return CurrentScene.DrawMyra();
    }

    public Color GetBackgroundColor()
    {
        return CurrentScene.BackgroundColor;
    }
}
