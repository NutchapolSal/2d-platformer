namespace Platformer;

public static class DebugOptions
{
#if DEBUG
    private const bool ON_DEBUG_BUILDS = true;
#else
    private const bool ON_DEBUG_BUILDS = false;
#endif
    public static bool LDTK_MAPPING_HELPERS = ON_DEBUG_BUILDS;
    public static bool SHOW_ACTIONS = ON_DEBUG_BUILDS;
    public static bool SHOW_PLAYER_STATE = ON_DEBUG_BUILDS;
    public static bool SHOW_ROOM_DETAILS = ON_DEBUG_BUILDS;
    public static bool SHOW_OBJ_BOXES = false;
    public static bool ENABLE_RECORDING = ON_DEBUG_BUILDS;
    public static bool START_IN_GAME = ON_DEBUG_BUILDS;
    public static bool PLAYER_HISTORIC_DEBUG = false;
}

// for Myra PropertyGrid
public class DebugOptionsProxy
{
    public bool LDTK_MAPPING_HELPERS
    {
        get => DebugOptions.LDTK_MAPPING_HELPERS;
        set => DebugOptions.LDTK_MAPPING_HELPERS = value;
    }

    public bool SHOW_ACTIONS
    {
        get => DebugOptions.SHOW_ACTIONS;
        set => DebugOptions.SHOW_ACTIONS = value;
    }

    public bool SHOW_PLAYER_STATE
    {
        get => DebugOptions.SHOW_PLAYER_STATE;
        set => DebugOptions.SHOW_PLAYER_STATE = value;
    }

    public bool SHOW_ROOM_DETAILS
    {
        get => DebugOptions.SHOW_ROOM_DETAILS;
        set => DebugOptions.SHOW_ROOM_DETAILS = value;
    }

    public bool SHOW_OBJ_BOXES
    {
        get => DebugOptions.SHOW_OBJ_BOXES;
        set => DebugOptions.SHOW_OBJ_BOXES = value;
    }

    public bool ENABLE_RECORDING
    {
        get => DebugOptions.ENABLE_RECORDING;
        set => DebugOptions.ENABLE_RECORDING = value;
    }

    public bool PLAYER_HISTORIC_DEBUG
    {
        get => DebugOptions.PLAYER_HISTORIC_DEBUG;
        set => DebugOptions.PLAYER_HISTORIC_DEBUG = value;
    }
}