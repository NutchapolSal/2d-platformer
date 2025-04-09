using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;

namespace Platformer;

public class ReplayRecorder
{
    private Vector2 startingPosition;
    private readonly List<byte> frames;

    public ReplayRecorder(Vector2 startingPosition)
    {
        this.startingPosition = startingPosition;
        frames = [];
    }

    public void Step(ActionsState state)
    {
        frames.Add(state.ToByte());
    }

    public void WriteToFile(string filepath)
    {
        using (FileStream originalFileStream = new(filepath, FileMode.Create))
        using (GZipStream compressedFileStream = new(originalFileStream, CompressionLevel.SmallestSize))
        using (BinaryWriter writer = new(compressedFileStream))
        {
            writer.Write(startingPosition.X);
            writer.Write(startingPosition.Y);

            foreach (var _byte in frames)
                writer.Write(_byte);
        }

    }
}
