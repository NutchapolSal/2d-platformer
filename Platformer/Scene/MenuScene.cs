using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;

namespace Platformer.Scene;

public class MenuScene : AbstractScene
{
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
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Widgets =
            {
                startBtn,
                optionsBtn,
                creditsBtn,
                quitBtn,
            },
            Margin = new Thickness(0, 0, 200, 50),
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

    public override Desktop? DrawMyra()
    {
        return _desktop;
    }
}
