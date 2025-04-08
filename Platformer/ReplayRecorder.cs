using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace Platformer;

public class ReplayRecorder
{
    private Vector2 startingPosition;
    private List<ActionsState> frames;

    public ReplayRecorder(Vector2 startingPosition)
    {
        this.startingPosition = startingPosition;
        frames = new();
    }

    public void Step(ActionsState state)
    {
        frames.Add(state);
    }

    public void WriteToFile(string filepath)
    {
        using var fs = File.OpenWrite(filepath);
        using var bw = new BinaryWriter(fs);

        bw.Write(startingPosition.X);
        bw.Write(startingPosition.Y);

        foreach (var state in frames)
            bw.Write(state.ToByte());
    }
}
