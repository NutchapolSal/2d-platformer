using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace Platformer;

public class ReplayPlayer : Player
{
    private readonly Vector2 startingPosition;
    private readonly List<ActionsState> frames;
    private int index;

    public ReplayPlayer(string filepath, TileMap referenceMap, BoxRequestHandler findBox)
        : base(referenceMap, findBox, () => ActionsState.DEFAULT)
    {
        frames = [];
        startingPosition = new Vector2();
        index = 0;

        using var fs = File.OpenRead(filepath);
        using var br = new BinaryReader(fs);

        // Read the starting position (Vector2)
        startingPosition.X = br.ReadSingle(); // reads a float (x)
        startingPosition.Y = br.ReadSingle(); // reads a float (y)

        // Read the ActionsState bytes
        while (fs.Position < fs.Length)
        {
            frames.Add(ActionsState.FromByte(br.ReadByte()));
        }

        Position = startingPosition;
        _actionStrategy = GetNextActionsState;
    }

    public ActionsState GetNextActionsState()
    {
        if (index >= frames.Count)
            return ActionsState.DEFAULT;
        return frames[index++];
    }
}
