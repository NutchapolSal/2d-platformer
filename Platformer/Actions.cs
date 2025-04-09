using Microsoft.Xna.Framework.Input;
namespace Platformer;

public struct ActionsState
{
    public bool Jump;
    public bool MoveLeft;
    public bool MoveRight;
    public bool Up;
    public bool Down;
    public bool Grab;
    public bool Back;
    public bool DebugRefresh;
    public bool DebugMenu;
    public bool DebugRecordGhost;

    public static readonly ActionsState DEFAULT = new()
    {
        Jump = false,
        MoveLeft = false,
        MoveRight = false,
        Up = false,
        Down = false,
        Grab = false,
        Back = false,
        DebugRefresh = false,
        DebugMenu = false,
        DebugRecordGhost = false
    };

    public readonly byte ToByte()
    {
        byte b = 0;
        if (Jump) b |= 1 << 0;
        if (MoveLeft) b |= 1 << 1;
        if (MoveRight) b |= 1 << 2;
        if (Up) b |= 1 << 3;
        if (Down) b |= 1 << 4;
        if (Grab) b |= 1 << 5;
        return b;
    }

    public static ActionsState FromByte(byte b)
    {
        return new ActionsState
        {
            Jump = (b & (1 << 0)) != 0,
            MoveLeft = (b & (1 << 1)) != 0,
            MoveRight = (b & (1 << 2)) != 0,
            Up = (b & (1 << 3)) != 0,
            Down = (b & (1 << 4)) != 0,
            Grab = (b & (1 << 5)) != 0,
        };
    }

    public override readonly string ToString()
    {
        var stateString = "";
        stateString += MoveLeft ? "<" : "_";
        stateString += MoveRight ? ">" : "_";
        stateString += Up ? "^" : "_";
        stateString += Down ? "v" : "_";
        stateString += Jump ? "J" : "_";
        stateString += Grab ? "G" : "_";
        stateString += Back ? "B" : "_";
        stateString += " ";
        if (DebugRefresh) { stateString += "DebugRefresh"; }
        if (DebugMenu) { stateString += "DebugMenu"; }
        if (DebugRecordGhost) { stateString += "DebugRecordGhost"; }
        return stateString;
    }
}

public static class Actions
{
    private static ActionsState _state;
    private static ActionsState _pressingState;
    private static ActionsState _releasingState;

    public static void Update()
    {
        KeyboardState state = Keyboard.GetState();

        var newState = new ActionsState
        {
            Jump = state.IsKeyDown(Keys.Space) || state.IsKeyDown(Keys.C) || state.IsKeyDown(Keys.NumPad0),
            MoveLeft = state.IsKeyDown(Keys.A) || state.IsKeyDown(Keys.Left),
            MoveRight = state.IsKeyDown(Keys.D) || state.IsKeyDown(Keys.Right),
            Up = state.IsKeyDown(Keys.W) || state.IsKeyDown(Keys.Up),
            Down = state.IsKeyDown(Keys.S) || state.IsKeyDown(Keys.Down),
            Grab = state.IsKeyDown(Keys.Z) || state.IsKeyDown(Keys.V) || state.IsKeyDown(Keys.NumPad6),
            Back = state.IsKeyDown(Keys.Escape),
            DebugRefresh = state.IsKeyDown(Keys.F5),
            DebugMenu = state.IsKeyDown(Keys.F3),
            DebugRecordGhost = state.IsKeyDown(Keys.R)
        };

        _pressingState = ComputePressingState(_state, newState);
        _releasingState = ComputeReleasingState(_state, newState);

        _state = newState;
    }

    public static ActionsState GetState()
    {
        return _state;
    }
    public static ActionsState GetPressingState()
    {
        return _pressingState;
    }

    public static ActionsState GetReleasingState()
    {
        return _releasingState;
    }

    public static ActionsState ComputePressingState(ActionsState prev, ActionsState cur)
    {
        return new ActionsState
        {
            Jump = cur.Jump && !prev.Jump,
            MoveLeft = cur.MoveLeft && !prev.MoveLeft,
            MoveRight = cur.MoveRight && !prev.MoveRight,
            Up = cur.Up && !prev.Up,
            Down = cur.Down && !prev.Down,
            Grab = cur.Grab && !prev.Grab,
            Back = cur.Back && !prev.Back,
            DebugRefresh = cur.DebugRefresh && !prev.DebugRefresh,
            DebugMenu = cur.DebugMenu && !prev.DebugMenu,
            DebugRecordGhost = cur.DebugRecordGhost && !prev.DebugRecordGhost
        };
    }

    public static ActionsState ComputeReleasingState(ActionsState prev, ActionsState cur)
    {
        return new ActionsState
        {
            Jump = !cur.Jump && prev.Jump,
            MoveLeft = !cur.MoveLeft && prev.MoveLeft,
            MoveRight = !cur.MoveRight && prev.MoveRight,
            Up = !cur.Up && prev.Up,
            Down = !cur.Down && prev.Down,
            Grab = !cur.Grab && prev.Grab,
            Back = !cur.Back && prev.Back,
            DebugRefresh = !cur.DebugRefresh && prev.DebugRefresh,
            DebugMenu = !cur.DebugMenu && prev.DebugMenu,
            DebugRecordGhost = !cur.DebugRecordGhost && prev.DebugRecordGhost
        };
    }


}
