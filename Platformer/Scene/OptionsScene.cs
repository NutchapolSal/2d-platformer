using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;

namespace Platformer.Scene;

public class OptionsScene : AbstractScene
{
    private SaveData? _saveData;
    private Desktop? _desktop;
    public OptionsScene() : base()
    {
    }

    public override void Initialize(Game game, SaveData sd)
    {
        _saveData = sd;
    }

    public override void LoadContent(ContentManager content)
    {
        base.LoadContent(content);

        Debug.Assert(_saveData is not null, "SaveData should be loaded");
        var currentScheme = _saveData.GetControlScheme();

        var wasdControlRadio = new RadioButton
        {
            Content = new Label()
            {
                Text = "WASD + Space + Shift"
            },
            IsPressed = currentScheme == ActionScheme.Schemes.WASD,
        };
        var arrowControlRadio = new RadioButton
        {
            Content = new Label()
            {
                Text = "Arrow Keys + ZXCV"
            },
            IsPressed = currentScheme == ActionScheme.Schemes.ArrowKeys,
        };
        var numpadControlRadio = new RadioButton
        {
            Content = new Label()
            {
                Text = "WASD + NumPad"
            },
            IsPressed = currentScheme == ActionScheme.Schemes.WASDNumPad,
        };
        wasdControlRadio.Click += (_, _) =>
        {
            Actions.SetScheme(ActionScheme.CreateWASD());
            _saveData.SetControlScheme(ActionScheme.Schemes.WASD);
        };
        arrowControlRadio.Click += (_, _) =>
        {
            Actions.SetScheme(ActionScheme.CreateArrowKeys());
            _saveData.SetControlScheme(ActionScheme.Schemes.ArrowKeys);
        };
        numpadControlRadio.Click += (_, _) =>
        {
            Actions.SetScheme(ActionScheme.CreateWASDNumPad());
            _saveData.SetControlScheme(ActionScheme.Schemes.WASDNumPad);
        };


        var controlsPanel = new VerticalStackPanel
        {
            Widgets = {
                new Label { Text = "Controls", HorizontalAlignment = HorizontalAlignment.Center },
                wasdControlRadio,
                arrowControlRadio,
                numpadControlRadio,
          }
        };

        var backBtn = new Button
        {
            Content = new Label { Text = "Back" },
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 20),
            Padding = new Thickness(20, 10),
        };

        backBtn.Click += (sender, args) => ChangeScene(new MenuScene());

        VerticalStackPanel menu = new()
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Widgets =
            {
                new Label { Text = "Options", HorizontalAlignment = HorizontalAlignment.Center },
                controlsPanel,
                backBtn
            }
        };

        _desktop = new Desktop
        {
            Root = menu
        };
    }

    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        base.Update(gameTime, parentTranslate);
        if (GoBackTriggered)
        {
            ChangeScene(new MenuScene());
        }
    }


    public override Desktop? DrawMyra()
    {
        return _desktop;
    }
}