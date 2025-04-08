using System;
using System.Diagnostics;
using System.IO;
using LDtk;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;

namespace Platformer.Scene;

public class GameScene : AbstractScene
{
    private const float CAMERA_PULL_FACTOR = 0.1f;
    private VerticalStackPanel _pauseMenu;

    private Desktop? _desktop;

    public override Color BackgroundColor => new(49, 54, 56);

    private TileMap _tileMap;
    private Player _player;
    private bool _paused;
    private Label _actionsDebugLabel;
    private WorldData _worldData;
    private Box? _lastCollidedBox;

    private SoundEffect? _tokenSfx;

    private Widget? _debugMenu;
    private RoomData? _currentRoom;
    private Vector2 _targetLookAtPos;


    public GameScene() : base()
    {
        LDtkFile data;
        if (!DebugOptions.LDTK_MAPPING_HELPERS)
        {
            data = LDtkFile.FromFile("Content/levels.ldtk");
        }
        else
        {
            var cd = new System.IO.DirectoryInfo(System.IO.Directory.GetCurrentDirectory());

            while (cd != null && cd.Name != "2d-platformer")
            {
                cd = cd.Parent;
            }
            Debug.Assert(cd != null, "2d-platformer directory should be found.");
            var ldtkPath = System.IO.Path.Combine(cd.FullName, "Content", "levels.ldtk");
            Debug.Assert(System.IO.File.Exists(ldtkPath), "LDtk file should exist.");
            data = LDtkFile.FromFile(ldtkPath);
        }
        var world = data.LoadSingleWorld();
        Debug.Assert(world != null, "World should be available.");
        _worldData = WorldData.FromLDtk(data.Defs, world);
        _tileMap = new TileMap(_worldData.EntireMap);
        _tileMap.TopLeftOffset = _worldData.MapTopLeftOffset;
        _player = new Cameraman(_tileMap, FindBox, Actions.GetState);
        children = [
            _tileMap,
            _player,
        ];
        if (File.Exists("test.replay"))
        {
            var replayPlayer = new ReplayPlayer("test.replay", _tileMap, FindBox);
            children.Add(replayPlayer);
        }
        foreach (var room in _worldData.Rooms)
        {
            if (room.Name == "Level_0")
            {
                _player.Position = room.PlayerSpawnPosition;
            }

            foreach (var v in room.Entities)
            {
                children.Add(v.Invoke(_tileMap));
            }
        }
        if (DebugOptions.LDTK_MAPPING_HELPERS && _worldData.HelperPlayerSpawnPosition is Vector2 pos)
        {
            _player.Position = pos;
        }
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

        _actionsDebugLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Text = "",
        };

        _debugMenu = DebugMenu.CreateDebugMenu();

        var mainPanel = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Widgets =
            {
                _pauseMenu,
                _actionsDebugLabel,
                _debugMenu
            }
        };

        _desktop = new Desktop
        {
            Root = mainPanel
        };

        _tokenSfx = content.Load<SoundEffect>("Audio/Sfx/token");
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
        if (DebugOptions.LDTK_MAPPING_HELPERS && Actions.GetPressingState().DebugRefresh)
        {
            ChangeScene(new GameScene());
            return;
        }
        if (Actions.GetPressingState().DebugMenu)
        {
            Debug.Assert(_debugMenu is not null, "Debug menu should be loaded.");
            _debugMenu.Visible = !_debugMenu.Visible;
        }

        Position = Vector2.Lerp(-_targetLookAtPos, Position, MathF.Pow(CAMERA_PULL_FACTOR, (float)gameTime.ElapsedGameTime.TotalSeconds * 10));

        ProcessPlayerCollision();

        UpdateChildren(gameTime);
        UpdatePendingAndDestroyedChildren();

    }

    private void ProcessPlayerCollision()
    {
        _lastCollidedBox = null;
        foreach (var child in children)
        {
            if (child is Box box && !box.IsHeld)
            {
                if (_player.CheckObjectCollision(box))
                {
                    _lastCollidedBox = box;
                }
            }

            if (child is Token token)
            {
                if (_player.CheckObjectCollision(token))
                {
                    _tokenSfx?.Play();
                    token.Destroy();
                }
            }
        }

        _currentRoom = null;
        foreach (var room in _worldData.Rooms)
        {
            if (_player.CheckPositionInsideAABB(
                room.Position.Y,
                room.BottomRight.Y,
                room.Position.X,
                room.BottomRight.X
            ))
            {
                _currentRoom = room;
                break;
            }
        }
        if (_currentRoom is RoomData r)
        {
            var targetCenter = (r.Position + r.BottomRight) / 2;
            _targetLookAtPos = targetCenter;
        }
        else
        {
            _targetLookAtPos = _player.Position;
        }
    }

    private Box? FindBox()
    {
        var box = _lastCollidedBox;
        _lastCollidedBox = null;
        return box;
    }

    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        Debug.Assert(_desktop is not null, "Desktop should be loaded.");
        DrawChildren(spriteBatch, gameTime);
    }

    public override Desktop? DrawMyra()
    {
        _actionsDebugLabel.Visible = DebugOptions.SHOW_ACTIONS;
        _actionsDebugLabel.Text = $"{Actions.GetState()}\n{Actions.GetPressingState()}\n{Actions.GetReleasingState()}";
        return _desktop;
    }

}
