using System;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Media;

namespace Platformer;

public sealed class Settings
{
    private Settings() { }

    public static void SaveToDisk()
    {
        // TODO: Write settings to SQLite
    }

    public static void LoadFromDisk()
    {
        // TODO: Read settings from SQLite

        // Audio.MasterVolume = ...;
        // Audio.MusicVolume = ...;
        // Audio.SfxVolume = ...;
    }

    public static void LoadDefaults()
    {
        Audio.MasterVolume = 1.0f;
        Audio.MusicVolume = 0.5f;
        Audio.SfxVolume = 0.8f;
    }

    // TODO: Graphics settings class

    // public class Graphics
    // {
    // }

    public sealed class Audio
    {
        private static float _masterVolume = 1.0f;
        public static float MasterVolume
        {
            get => _masterVolume;
            set
            {
                _masterVolume = Math.Clamp(value, 0.0f, 1.0f);
                // Call the property setters to update the volume
                MusicVolume = MusicVolume;
                SfxVolume = SfxVolume;
            }
        }

        private static float _musicVolume = 1.0f;
        public static float MusicVolume
        {
            get => _musicVolume;
            set
            {
                _musicVolume = Math.Clamp(value, 0.0f, 1.0f);
                MediaPlayer.Volume = _musicVolume * MasterVolume;
            }
        }

        private static float _sfxVolume = 1.0f;
        public static float SfxVolume
        {
            get => _sfxVolume;
            set
            {
                _sfxVolume = Math.Clamp(value, 0.0f, 1.0f);
                SoundEffect.MasterVolume = _sfxVolume * MasterVolume;
            }
        }
    }
}
