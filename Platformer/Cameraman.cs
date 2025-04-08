using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Platformer;

public class Cameraman : Player
{
    ReplayRecorder? record;
    bool isRecording = false;
    bool recordKeyDown = false;

    public Cameraman(TileMap referenceMap, BoxRequestHandler findBox, Func<ActionsState> actionStrategy) : base(referenceMap, findBox, actionStrategy)
    {
    }

    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        base.Update(gameTime, parentTranslate);

        var newKeyDown = Keyboard.GetState().IsKeyDown(Keys.R);
        if (newKeyDown && !recordKeyDown)
        {
            isRecording = !isRecording;
            if (isRecording)
            {
                record = new ReplayRecorder(Position);
            }
            else
            {
                record?.WriteToFile("test.replay");
            }
        }
        if (isRecording)
        {
            record?.Step(currentActions);
        }
        recordKeyDown = newKeyDown;

    }

    public override void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        base.Draw(spriteBatch, gameTime);
        if (isRecording)
        {
            spriteBatch.DrawString(_debugFont, "Recording", new Vector2(ScreenPosition.X, ScreenPosition.Y - 32), Color.IndianRed);
        }
    }
}
