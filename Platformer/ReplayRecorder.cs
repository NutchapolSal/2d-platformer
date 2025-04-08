using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;

namespace Platformer;

public class ReplayRecorder
{
    private Vector2 startingPosition;
    private List<byte> frames;

    public ReplayRecorder(Vector2 startingPosition)
    {
        this.startingPosition = startingPosition;
        frames = new();
    }

    public void Step(ActionsState state)
    {
        frames.Add(state.ToByte());
    }

    public void WriteToFile(string filepath)
    {
        using (FileStream originalFileStream = new FileStream(filepath, FileMode.Create))
        using (GZipStream compressedFileStream = new GZipStream(originalFileStream, CompressionLevel.SmallestSize))
        using (BinaryWriter writer = new BinaryWriter(compressedFileStream))
        {
            writer.Write(startingPosition.X);
            writer.Write(startingPosition.Y);

            foreach (var _byte in frames)
                writer.Write(_byte);
        }

    }
}
