using System;
using System.Collections.Generic;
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
using Platformer.Objects;

namespace Platformer.Scene;

public class GameScene : AbstractScene
{
    private const float CAMERA_PULL_FACTOR = 0.1f;
    private const float CAMERA_PLAYER_FOCUS_PULL_FACTOR = 0.3f;
    private VerticalStackPanel? _pauseMenu;

    private Desktop? _desktop;

    public override Color BackgroundColor => new(49, 54, 56);

    private readonly TileMap _tileMap;
    private readonly Player _player;
    private bool _paused;
    private Label? _actionsDebugLabel;
    private Label? _roomDebugLabel;
    private readonly WorldData _worldData;
    private Box? _lastCollidedBox;

    private SoundEffect? _tokenSfx;

    private Widget? _debugMenu;
    private RoomData? _lastInRoom;
    private bool _playerTouchingVoid;

    private Vector2 _targetLookAtPos;

    private TimeSpan? _deathTime;
    private SaveData? _saveData;

    private readonly List<ReplayPlayer> _ghosts = [];

    private const float BOX_PWNING_V_SQUARED = 5f * 5f;



    public GameScene() : base()
    {
        var path = AppDomain.CurrentDomain.BaseDirectory;
        if (DebugOptions.LDTK_MAPPING_HELPERS)
        {
            var cd = new DirectoryInfo(Directory.GetCurrentDirectory());

            while (cd != null && cd.Name != "2d-platformer")
            {
                cd = cd.Parent;
            }
            Debug.Assert(cd != null, "2d-platformer directory should be found.");

            path = cd.FullName;
        }

        LDtkFile data = LDtkFile.FromFile(Path.Combine(path, "Content", "levels.ldtk"));

        var world = data.LoadSingleWorld();
        Debug.Assert(world != null, "World should be available.");
        _worldData = WorldData.FromLDtk(data.Defs, world);
        _tileMap = new TileMap(_worldData.EntireMap)
        {
            TopLeftOffset = _worldData.MapTopLeftOffset
        };
        _player = new Cameraman(_tileMap, FindBox, Actions.GetState);
        children = [
            _tileMap,
            _player,
        ];

        var ghostFiles = Directory.GetFiles(Path.Combine(path, "Content", "Ghosts"), "*.replay");
        foreach (var ghostFile in ghostFiles)
        {
            var replayPlayer = new ReplayPlayer(ghostFile, _tileMap, () => null);
            children.Add(replayPlayer);
            _ghosts.Add(replayPlayer);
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
        _player.Position = GetSpawnPos();
        Position = -_player.Position;
    }

    private Vector2 GetSpawnPos()
    {
        if (DebugOptions.LDTK_MAPPING_HELPERS && _worldData.HelperPlayerSpawnPosition is Vector2 pos)
        {
            return pos;
        }

        return _worldData.StartPlayerSpawnPosition;
    }

    public override void Initialize(Game game, SaveData sd)
    {
        _saveData = sd;
        sd.BeginTransaction();
        foreach (var child in children)
        {
            if (child is Token token)
            {
                token.PreviouslyCollected = sd.IsTokenCollected(token.Guid);
            }
        }
        sd.SetKnockedOutCount(0);
        sd.SetGhostsAtFinishCount(0);
        sd.CommitTransaction();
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

        var debugLabelsPanel = new VerticalStackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };

        _actionsDebugLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Text = "",
        };
        debugLabelsPanel.Widgets.Add(_actionsDebugLabel);

        _roomDebugLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Text = "",
        };
        debugLabelsPanel.Widgets.Add(_roomDebugLabel);

        _debugMenu = DebugMenu.CreateDebugMenu();

        var mainPanel = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Widgets =
            {
                _pauseMenu,
                debugLabelsPanel,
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
        Debug.Assert(_pauseMenu is not null, "Pause menu should be loaded.");
        _paused = true;
        _pauseMenu.Visible = true;
    }

    private void Unpause()
    {
        Debug.Assert(_pauseMenu is not null, "Pause menu should be loaded.");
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

        ProcessPlayerStuff(gameTime);
        ProcessGhostStuff();

        UpdateChildren(gameTime);
        UpdatePendingAndDestroyedChildren();

    }

    private void ProcessGhostStuff()
    {
        foreach (var child in children)
        {
            if (child is Box box && !box.IsHeld && BOX_PWNING_V_SQUARED < box.Velocity.LengthSquared())
            {
                foreach (var replayPlayer in _ghosts)
                {
                    if (!replayPlayer.Done && box.CheckObjectCollision(replayPlayer))
                    {
                        replayPlayer.Die();
                        _saveData?.IncreaseKnockedOutCount();
                    }
                }
            }
            if (child is FinishLine fin)
            {
                foreach (var replayPlayer in _ghosts)
                {
                    if (!replayPlayer.Done && replayPlayer.CheckObjectCollision(fin))
                    {
                        _saveData?.IncreaseGhostsAtFinishCount();
                        replayPlayer.Finish();
                    }
                }
            }
        }
    }

    private void ProcessPlayerStuff(GameTime gameTime)
    {
        Debug.Assert(_saveData is not null, "SaveData should be available.");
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
                    token.MarkForDestroy();
                    _saveData.SetTokenCollected(token.Guid);
                }
            }

            if (child is FinishLine finishLine)
            {
                if (_player.CheckObjectCollision(finishLine))
                {
                    _player.Finish();
                    ChangeUpperScene(new MenuBackgroundScene(() => new FinishScene()));
                }
            }
        }

        ProcessPlayerCurrentRoomAndVoid(gameTime);

        if (Game1.FRAME_SIZE.X / 12f < MathF.Abs(_targetLookAtPos.X - _player.Position.X))
        {
            _targetLookAtPos.X = float.Lerp(_player.Position.X, _targetLookAtPos.X, MathF.Pow(CAMERA_PLAYER_FOCUS_PULL_FACTOR, (float)gameTime.ElapsedGameTime.TotalSeconds * 10));
        }
        if (Game1.FRAME_SIZE.Y / 12f < MathF.Abs(_targetLookAtPos.Y - _player.Position.Y))
        {
            _targetLookAtPos.Y = float.Lerp(_player.Position.Y, _targetLookAtPos.Y, MathF.Pow(CAMERA_PLAYER_FOCUS_PULL_FACTOR, (float)gameTime.ElapsedGameTime.TotalSeconds * 10));
        }
        if (_lastInRoom is RoomData r)
        {
            var targetCenter = (r.Position + r.BottomRight) / 2;
            if (r.BottomRight.X - r.Position.X < Game1.FRAME_SIZE.X)
            {
                _targetLookAtPos.X = targetCenter.X;
            }
            else
            {
                if (_targetLookAtPos.X < r.Position.X + (Game1.FRAME_SIZE.X / 2f))
                {
                    _targetLookAtPos.X = r.Position.X + (Game1.FRAME_SIZE.X / 2f);
                }
                else if (_targetLookAtPos.X > r.BottomRight.X - (Game1.FRAME_SIZE.X / 2f))
                {
                    _targetLookAtPos.X = r.BottomRight.X - (Game1.FRAME_SIZE.X / 2f);
                }
            }
            if (r.BottomRight.Y - r.Position.Y < Game1.FRAME_SIZE.Y)
            {
                _targetLookAtPos.Y = targetCenter.Y;
            }
            else
            {
                if (_targetLookAtPos.Y < r.Position.Y + (Game1.FRAME_SIZE.Y / 2f))
                {
                    _targetLookAtPos.Y = r.Position.Y + (Game1.FRAME_SIZE.Y / 2f);
                }
                else if (_targetLookAtPos.Y > r.BottomRight.Y - (Game1.FRAME_SIZE.Y / 2f))
                {
                    _targetLookAtPos.Y = r.BottomRight.Y - (Game1.FRAME_SIZE.Y / 2f);
                }
            }
        }

        if (_deathTime is TimeSpan dt)
        {
            if (gameTime.TotalGameTime - dt > TimeSpan.FromSeconds(1) || Actions.GetPressingState().Jump)
            {
                _player.ResetState();
                if (_lastInRoom is RoomData deathR)
                {
                    _player.Position = deathR.PlayerSpawnPosition;
                }
                else
                {
                    _player.Position = GetSpawnPos();
                }
                _deathTime = null;
                _lastInRoom = null;
            }
        }
    }

    private void ProcessPlayerCurrentRoomAndVoid(GameTime gameTime)
    {
        if (_lastInRoom is null)
        {
            var room = FindPlayerRoomByPos();
            if (room is not null) { _lastInRoom = room; }
            return;
        }
        else
        {
            if (!_playerTouchingVoid)
            {
                if (CheckPlayerPosStillInsideRoom())
                {
                    return;
                }

                var room = FindPlayerRoomByPos();
                if (room is not null)
                {
                    _lastInRoom = room;
                    return;
                }
            }
            else
            {
                if (CheckPlayerPosStillInsideRoom())
                {
                    _playerTouchingVoid = false;
                    return;
                }
            }
        }

        if (CheckPlayerStillCollidesRoom())
        {
            _playerTouchingVoid = true;
            return;
        }

        if (_deathTime is not null) { return; }

        _deathTime = gameTime.TotalGameTime;
    }

    private bool CheckPlayerPosStillInsideRoom()
    {
        Debug.Assert(_lastInRoom is not null, "Last room should be available.");
        return _player.CheckPositionInsideAABB(
            _lastInRoom.Position.Y,
            _lastInRoom.BottomRight.Y,
            _lastInRoom.Position.X,
            _lastInRoom.BottomRight.X
        );
    }

    private bool CheckPlayerStillCollidesRoom()
    {
        Debug.Assert(_lastInRoom is not null, "Last room should be available.");
        return _player.CheckAABBCollision(
            _lastInRoom.Position.Y,
            _lastInRoom.BottomRight.Y,
            _lastInRoom.Position.X,
            _lastInRoom.BottomRight.X
        );
    }

    private RoomData? FindPlayerRoomByPos()
    {
        foreach (var room in _worldData.Rooms)
        {
            if (_player.CheckPositionInsideAABB(
                room.Position.Y,
                room.BottomRight.Y,
                room.Position.X,
                room.BottomRight.X
            ))
            {
                return room;
            }
        }
        return null;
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
        Debug.Assert(_desktop is not null, "Desktop should be loaded.");
        Debug.Assert(_actionsDebugLabel is not null, "Actions debug label should be loaded.");
        Debug.Assert(_roomDebugLabel is not null, "Room debug label should be loaded.");

        _actionsDebugLabel.Visible = DebugOptions.SHOW_ACTIONS;
        _actionsDebugLabel.Text = $"{Actions.GetState()}\n{Actions.GetPressingState()}\n{Actions.GetReleasingState()}";

        _roomDebugLabel.Visible = DebugOptions.SHOW_ROOM_DETAILS;
        _roomDebugLabel.Text = "Room: ";

        if (_lastInRoom is RoomData r)
        {
            _roomDebugLabel.Text += $"{r.Name}";
            if (_playerTouchingVoid)
            {
                _roomDebugLabel.Text += " +Void";
            }
        }
        else
        {
            _roomDebugLabel.Text += "-";
        }
        if (_deathTime is not null)
        {
            _roomDebugLabel.Text += " +Death";
        }
        return _desktop;
    }

}
