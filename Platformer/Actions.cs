using System.Diagnostics;
using System.Net.Http.Headers;
using Microsoft.Xna.Framework.Input;
namespace Platformer;

public struct ActionsState
{
    public bool Jump;
    public bool MoveLeft;
    public bool MoveRight;
    public bool Grab;
    public bool Back;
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
            Grab = state.IsKeyDown(Keys.Z) || state.IsKeyDown(Keys.V) || state.IsKeyDown(Keys.NumPad6),
            Back = state.IsKeyDown(Keys.Escape)
        };

        _pressingState = new ActionsState
        {
            Jump = newState.Jump && !_state.Jump,
            MoveLeft = newState.MoveLeft && !_state.MoveLeft,
            MoveRight = newState.MoveRight && !_state.MoveRight,
            Grab = newState.Grab && !_state.Grab,
            Back = newState.Back && !_state.Back
        };
        _releasingState = new ActionsState
        {
            Jump = !_state.Jump && newState.Jump,
            MoveLeft = !_state.MoveLeft && newState.MoveLeft,
            MoveRight = !_state.MoveRight && newState.MoveRight,
            Grab = !_state.Grab && newState.Grab,
            Back = !_state.Back && newState.Back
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


}