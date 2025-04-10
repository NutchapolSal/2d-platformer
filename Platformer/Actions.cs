using System;
using System.Linq;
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

public class ActionScheme
{
    public enum Schemes
    {
        WASD,
        ArrowKeys,
        WASDNumPad
    }
    public Keys[] Jump = [];
    public Keys[] MoveLeft = [];
    public Keys[] MoveRight = [];
    public Keys[] Up = [];
    public Keys[] Down = [];
    public Keys[] Grab = [];
    public Keys[] Back = [Keys.Escape];
    public Keys[] DebugRefresh = [Keys.F5];
    public Keys[] DebugMenu = [Keys.F3];
    public Keys[] DebugRecordGhost = [Keys.R];

    public static ActionScheme CreateWASD()
    {
        return new ActionScheme
        {
            MoveLeft = [Keys.A],
            MoveRight = [Keys.D],
            Up = [Keys.W],
            Down = [Keys.S],
            Jump = [Keys.Space],
            Grab = [Keys.LeftShift],
        };
    }

    public static ActionScheme CreateArrowKeys()
    {
        return new ActionScheme
        {
            MoveLeft = [Keys.Left],
            MoveRight = [Keys.Right],
            Up = [Keys.Up],
            Down = [Keys.Down],
            Jump = [Keys.C],
            Grab = [Keys.Z, Keys.V],
        };
    }

    public static ActionScheme CreateWASDNumPad()
    {
        return new ActionScheme
        {
            MoveLeft = [Keys.A],
            MoveRight = [Keys.D],
            Up = [Keys.W],
            Down = [Keys.S],
            Jump = [Keys.NumPad0, Keys.RightShift],
            Grab = [Keys.NumPad6, Keys.OemPipe],
            Back = [Keys.Escape],
        };
    }

    public ActionsState Process()
    {
        var state = new ActionsState
        {
            Jump = Jump.Any(key => Keyboard.GetState().IsKeyDown(key)),
            MoveLeft = MoveLeft.Any(key => Keyboard.GetState().IsKeyDown(key)),
            MoveRight = MoveRight.Any(key => Keyboard.GetState().IsKeyDown(key)),
            Up = Up.Any(key => Keyboard.GetState().IsKeyDown(key)),
            Down = Down.Any(key => Keyboard.GetState().IsKeyDown(key)),
            Grab = Grab.Any(key => Keyboard.GetState().IsKeyDown(key)),
            Back = Back.Any(key => Keyboard.GetState().IsKeyDown(key)),
            DebugRefresh = DebugRefresh.Any(key => Keyboard.GetState().IsKeyDown(key)),
            DebugMenu = DebugMenu.Any(key => Keyboard.GetState().IsKeyDown(key)),
            DebugRecordGhost = DebugRecordGhost.Any(key => Keyboard.GetState().IsKeyDown(key))
        };
        return state;
    }
}

public static class Actions
{
    private static ActionsState _state;
    private static ActionsState _pressingState;
    private static ActionsState _releasingState;

    private static ActionScheme _scheme = ActionScheme.CreateWASD();

    public static void SetScheme(ActionScheme scheme)
    {
        _scheme = scheme;
    }

    public static void SetScheme(ActionScheme.Schemes v)
    {
        _scheme = v switch
        {
            ActionScheme.Schemes.WASD => ActionScheme.CreateWASD(),
            ActionScheme.Schemes.ArrowKeys => ActionScheme.CreateArrowKeys(),
            ActionScheme.Schemes.WASDNumPad => ActionScheme.CreateWASDNumPad(),
            _ => throw new ArgumentOutOfRangeException(nameof(v), v, null)
        };
    }

    public static void Update()
    {
        KeyboardState state = Keyboard.GetState();

        var newState = _scheme.Process();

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
