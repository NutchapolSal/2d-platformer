using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Scene;
using Platformer.Objects;

namespace Platformer;

public class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch? _spriteBatch;
    private readonly SceneManager _sceneManager;
    private Vector2 _screenCenter;

    public static readonly Point FRAME_SIZE = new(75, 50);

    private readonly SaveData _saveData;
    public static Vector2 ScreenSize { private set; get; }

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = (int)(FRAME_SIZE.X * GameObject.PIXELS_PER_UNIT),
            PreferredBackBufferHeight = (int)(FRAME_SIZE.Y * GameObject.PIXELS_PER_UNIT),

            // change framerate to vsync
            SynchronizeWithVerticalRetrace = false
        };
        // IsFixedTimeStep = false;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 120.0);

        ScreenSize = new Vector2(_graphics.PreferredBackBufferWidth, _graphics.PreferredBackBufferHeight);

        // there will be only one save data
        _saveData = new(1);

        _sceneManager = new SceneManager(this, _saveData, DebugOptions.START_IN_GAME ? new GameScene() : new MenuBackgroundScene());

        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += Window_ClientSizeChanged;

        Actions.SetScheme(_saveData.GetControlScheme());
    }

    protected override void Initialize()
    {
        // TODO: Add your initialization logic here
        Myra.MyraEnvironment.Game = this;
        _sceneManager.Initialize();


        base.Initialize();
        _screenCenter = new Vector2(Window.ClientBounds.Width / 2, Window.ClientBounds.Height / 2);
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _sceneManager.LoadContent(this.Content);

        // TODO: use this.Content to load your game content here
    }

    protected override void Update(GameTime gameTime)
    {
        Actions.Update();
        // TODO: Add your update logic here
        _sceneManager.Update(gameTime, _screenCenter);

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        Debug.Assert(_spriteBatch != null, "_spriteBatch should be loaded");

        GraphicsDevice.Clear(_sceneManager.GetBackgroundColor());

        // TODO: remove PointClamp when high res textures are in
        _spriteBatch.Begin(blendState: BlendState.AlphaBlend);
        _sceneManager.Draw(_spriteBatch, gameTime);
        _spriteBatch.End();
        _sceneManager.DrawMyra()?.Render();


        base.Draw(gameTime);
    }
    private void Window_ClientSizeChanged(object? sender, System.EventArgs e)
    {
        Window.ClientSizeChanged -= Window_ClientSizeChanged;

        _screenCenter = new Vector2(Window.ClientBounds.Width / 2, Window.ClientBounds.Height / 2);
        ScreenSize = new Vector2(Window.ClientBounds.Width, Window.ClientBounds.Height);

        GameObject.PIXELS_PER_UNIT = Math.Min((float)Window.ClientBounds.Width / FRAME_SIZE.X, (float)Window.ClientBounds.Height / FRAME_SIZE.Y);

        Window.ClientSizeChanged += Window_ClientSizeChanged;
    }

    protected override void EndRun()
    {
        _saveData.Close();
        base.EndRun();
    }
}
