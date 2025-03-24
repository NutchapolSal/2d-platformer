using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Platformer.Scene;

namespace Platformer;

public class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch? _spriteBatch;
    private readonly SceneManager _sceneManager;
    private Vector2 _screenCenter;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = (int)(75 * GameObject.PIXELS_PER_UNIT),
            PreferredBackBufferHeight = (int)(50 * GameObject.PIXELS_PER_UNIT),

            // change framerate to vsync
            SynchronizeWithVerticalRetrace = false
        };
        IsFixedTimeStep = false;

        _sceneManager = new SceneManager(this, new MenuBackgroundScene());

        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += Window_ClientSizeChanged;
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
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
            Exit();

        // TODO: Add your update logic here
        _sceneManager.Update(gameTime, _screenCenter);

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        Debug.Assert(_spriteBatch != null, "_spriteBatch should be loaded");

        GraphicsDevice.Clear(_sceneManager.GetBackgroundColor());

        // TODO: remove PointClamp when high res textures are in
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _sceneManager.Draw(_spriteBatch, gameTime);
        _spriteBatch.End();
        _sceneManager.DrawMyra()?.Render();


        base.Draw(gameTime);
    }
    private void Window_ClientSizeChanged(object? sender, System.EventArgs e)
    {
        Window.ClientSizeChanged -= Window_ClientSizeChanged;

        _screenCenter = new Vector2(Window.ClientBounds.Width / 2, Window.ClientBounds.Height / 2);

        Window.ClientSizeChanged += Window_ClientSizeChanged;
    }
}
