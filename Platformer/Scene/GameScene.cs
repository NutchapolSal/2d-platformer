using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;

namespace Platformer.Scene;

public class GameScene : AbstractScene
{
    private VerticalStackPanel _pauseMenu;

    private Desktop? _desktop;

    public override Color BackgroundColor => new(49, 54, 56);

    private TileMap _tileMap;
    private Player _player;
    private bool _paused;


    public GameScene() : base()
    {
        _tileMap = new TileMap();
        _player = new Player(_tileMap);
        children = [
            _tileMap,
            _player,
            new Box(_tileMap)
        ];
    }

    public override void Initialize(Game game)
    {
    }

    public override void LoadContent(ContentManager content)
    {
        base.LoadContent(content);

        var resumeBtn = new Button
        {
            Content = new Label { Text = "Resume" },
            HorizontalAlignment = HorizontalAlignment.Center,
            Padding = new Thickness(20, 10),
        };
        resumeBtn.Click += (sender, args) => { Unpause(); };

        Button menuBtn = new()
        {
            Content = new Label { Text = "Back to Menu" },
            HorizontalAlignment = HorizontalAlignment.Center,
            Padding = new Thickness(20, 10),
        };
        menuBtn.Click += (sender, args) => ChangeUpperScene(new MenuBackgroundScene());

        _pauseMenu = new VerticalStackPanel
        {
            Widgets = {
                resumeBtn,
                menuBtn
            },
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 6,
            Visible = false,
        };

        _desktop = new Desktop
        {
            Root = _pauseMenu
        };
    }

    private void Pause()
    {
        _paused = true;
        _pauseMenu.Visible = true;
    }

    private void Unpause()
    {
        _paused = false;
        _pauseMenu.Visible = false;
    }


    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        base.Update(gameTime, parentTranslate);
        if (GoBackTriggered)
        {
            if (_paused) { Unpause(); } else { Pause(); }
        }

        Position = -_player.Position;

        UpdateChildren(gameTime);
        UpdatePendingAndDestroyedChildren();

    }

    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        Debug.Assert(_desktop is not null, "Desktop should be loaded.");
        DrawChildren(spriteBatch, gameTime);
    }

    public override Desktop? DrawMyra()
    {
        return _desktop;
    }

}
