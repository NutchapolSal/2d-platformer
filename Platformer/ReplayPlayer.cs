using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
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

        using (FileStream originalFileStream = new FileStream(filepath, FileMode.Open))
        using (GZipStream decompressedFileStream = new GZipStream(originalFileStream, CompressionMode.Decompress))
        using (BinaryReader reader = new BinaryReader(decompressedFileStream))
        {
            startingPosition.X = reader.ReadSingle();
            startingPosition.Y = reader.ReadSingle();

            try
            {
                while (true)
                {
                    byte stateByte = reader.ReadByte();
                    frames.Add(ActionsState.FromByte(stateByte));
                }
            }
            catch (EndOfStreamException)
            {
                // Do nothing, we've read the whole file :)
            }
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
