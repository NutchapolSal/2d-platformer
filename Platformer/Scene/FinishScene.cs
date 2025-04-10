using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;

namespace Platformer.Scene;

public class FinishScene : AbstractScene
{
    private Desktop? _desktop;
    SaveData? _saveData;
    public override void Initialize(Game game, SaveData sd)
    {
        _saveData = sd;
    }

    public override void LoadContent(ContentManager content)
    {
        Debug.Assert(_saveData is not null, "SaveData should be loaded");
        base.LoadContent(content);

        var finishLabel = new Label
        {
            Text = "Finish",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var statsLabel = new Label
        {
            Text = $"You finished at {_saveData.GetGhostsAtFinishCount() + 1} place and knocked out {_saveData.GetKnockedOutCount()} other people.\nYou have {_saveData.GetTokensCollectedCount()} tokens.",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var backBtn = new Button
        {
            Content = new Label { Text = "Back" },
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 20),
            Padding = new Thickness(20, 10),
        };
        backBtn.Click += (sender, args) => ChangeScene(new MenuScene());

        var panel = new VerticalStackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Widgets =
            {
                finishLabel,
                statsLabel,
                backBtn
            }
        };
        _desktop = new Desktop
        {
            Root = panel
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