using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;
using Platformer.Objects;

namespace Platformer.Scene;

public class MenuScene : AbstractScene
{
    private Texture2D? _logoTexture;
    private Game? _game;
    private Desktop? _desktop;

    public MenuScene() : base()
    {
    }

    public override void Initialize(Game game, SaveData sd)
    {
        _game = game;
    }

    public override void LoadContent(ContentManager content)
    {
        base.LoadContent(content);
        _logoTexture = content.Load<Texture2D>("Graphics/logo");

        Button startBtn = new()
        {
            Content = new Label { Text = "Start" },
            HorizontalAlignment = HorizontalAlignment.Center,
            Padding = new Thickness(40, 20),
        };
        startBtn.Click += (sender, args) => ChangeUpperScene(new GameScene());

        Button optionsBtn = new()
        {
            Content = new Label { Text = "Options" },
            HorizontalAlignment = HorizontalAlignment.Center,
            Padding = new Thickness(20, 10),
        };
        optionsBtn.Click += (sender, args) => ChangeScene(new OptionsScene());

        var creditsBtn = new Button
        {
            Content = new Label { Text = "Credits" },
            HorizontalAlignment = HorizontalAlignment.Center,
            Padding = new Thickness(20, 10),
        };
        creditsBtn.Click += (sender, args) => ChangeScene(new CreditsScene());

        var quitBtn = new Button
        {
            Content = new Label { Text = "Quit" },
            HorizontalAlignment = HorizontalAlignment.Center,
            Padding = new Thickness(20, 10),
        };
        quitBtn.Click += (sender, args) => _game?.Exit();

        VerticalStackPanel menu = new()

        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Widgets =
            {
                startBtn,
                optionsBtn,
                creditsBtn,
                quitBtn,
            },
            Margin = new Thickness(0, 200, 0, 0),
            Spacing = 6
        };

        _desktop = new Desktop
        {
            Root = menu
        };
    }

    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        base.Update(gameTime, parentTranslate);
        Debug.Assert(_game is not null, "Game is not loaded.");
        if (GoBackTriggered)
        {
            _game.Exit();
        }
    }

    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        Debug.Assert(_logoTexture is not null, "Logo texture should be loaded");
        var wave = (float)(Math.Sin(gameTime.TotalGameTime.TotalSeconds * Math.PI * 1.2) * 2);

        spriteBatch.Draw(
            _logoTexture,
            ScreenPositionO(new Vector2(0, wave - Game1.FRAME_SIZE.Y / 3.5f)),
            null,
            Color.White,
            0,
            new Vector2(_logoTexture.Width / 2f, _logoTexture.Height / 2f),
            (1f / 16f) * GameObject.PIXELS_PER_UNIT,
            SpriteEffects.None,
            0
        );
    }

    public override Desktop? DrawMyra()
    {
        return _desktop;
    }
}
