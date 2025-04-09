using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Objects;

public class ReplayPlayer : Player
{
    private readonly Vector2 startingPosition;
    private readonly List<ActionsState> frames;
    private int index;

    public ReplayPlayer(string filepath, TileMap referenceMap, BoxRequestHandler findBox)
        : base(referenceMap, findBox, () => ActionsState.DEFAULT)
    {
        _alpha = 0.5f;
        frames = [];
        startingPosition = new Vector2();
        index = 0;

        using (FileStream originalFileStream = new(filepath, FileMode.Open))
        using (GZipStream decompressedFileStream = new(originalFileStream, CompressionMode.Decompress))
        using (BinaryReader reader = new(decompressedFileStream))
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

    public override void LoadContent(ContentManager content)
    {
        base.LoadContent(content);

        _sprite = new AnimatedSprite(content.Load<Texture2D>("Graphics/player_spritesheet"), 6, 7);
        DefineAnimationsOnSprite();
        _sprite.DefineAnimation("dead", (4, 6));

        Debug.Assert(_runningSfx != null, "Running sound effect should be loaded");
        Debug.Assert(_slidingSfx != null, "Sliding sound effect should be loaded");
        _runningSfx.Volume = 0.25f;
        _slidingSfx.Volume = 0.25f;
    }

    public override void Update(GameTime gameTime, Vector2 parentTranslate)
    {

        Debug.Assert(_sprite != null, "Sprite should be loaded");

        if (Dead)
        {
            _sprite.SetAnimation("dead");
            _sprite.Update(gameTime);

            Velocity.Y += GRAVITY * (float)gameTime.ElapsedGameTime.TotalSeconds;
            Position += Velocity * (float)gameTime.ElapsedGameTime.TotalSeconds;
        }
        else
        {
            base.Update(gameTime, parentTranslate);
        }
    }


    public ActionsState GetNextActionsState()
    {
        if (index >= frames.Count)
            return ActionsState.DEFAULT;
        return frames[index++];
    }
}
