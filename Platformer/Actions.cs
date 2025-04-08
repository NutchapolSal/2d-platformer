using System.Diagnostics;
using System.Net.Http.Headers;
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
            DebugMenu = state.IsKeyDown(Keys.F3)
        };

        _pressingState = new ActionsState
        {
            Jump = newState.Jump && !_state.Jump,
            MoveLeft = newState.MoveLeft && !_state.MoveLeft,
            MoveRight = newState.MoveRight && !_state.MoveRight,
            Up = newState.Up && !_state.Up,
            Down = newState.Down && !_state.Down,
            Grab = newState.Grab && !_state.Grab,
            Back = newState.Back && !_state.Back,
            DebugRefresh = newState.DebugRefresh && !_state.DebugRefresh,
            DebugMenu = newState.DebugMenu && !_state.DebugMenu
        };
        _releasingState = new ActionsState
        {
            Jump = !newState.Jump && _state.Jump,
            MoveLeft = !newState.MoveLeft && _state.MoveLeft,
            MoveRight = !newState.MoveRight && _state.MoveRight,
            Up = !newState.Up && _state.Up,
            Down = !newState.Down && _state.Down,
            Grab = !newState.Grab && _state.Grab,
            Back = !newState.Back && _state.Back,
            DebugRefresh = !newState.DebugRefresh && _state.DebugRefresh,
            DebugMenu = !newState.DebugMenu && _state.DebugMenu
        };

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


}