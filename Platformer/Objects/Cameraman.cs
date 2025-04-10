using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Platformer.Objects;

public class Cameraman : Player
{
    ReplayRecorder? record;
    bool isRecording = false;

    public Cameraman(TileMap referenceMap, BoxRequestHandler findBox, Func<ActionsState> actionStrategy) : base(referenceMap, findBox, actionStrategy)
    {
    }

    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {
        base.Update(gameTime, parentTranslate);

        var stopNow = !DebugOptions.ENABLE_RECORDING && isRecording;

        var recKey = Actions.GetPressingState().DebugRecordGhost;
        if ((recKey && DebugOptions.ENABLE_RECORDING) || stopNow)
        {
            isRecording = !isRecording;
            if (isRecording)
            {
                record = new ReplayRecorder(Position);
            }
            else
            {
                record?.WriteToFile($"{Guid.NewGuid()}.replay");
            }
        }
        if (isRecording)
        {
            record?.Step(actions);
        }
    }

    public override void Finish()
    {
        base.Finish();
        if (isRecording)
        {
            record?.WriteToFile($"{Guid.NewGuid()}.replay");
            isRecording = false;
        }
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
