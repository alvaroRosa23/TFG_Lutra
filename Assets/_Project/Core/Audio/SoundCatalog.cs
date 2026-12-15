using System.Collections.Generic;

namespace Lutra.Core.Audio
{
    /// <summary>Configuración de un efecto: archivo, volumen, variación de tono y separación mínima.</summary>
    public readonly struct SoundSpec
    {
        /// <summary>Nombre del archivo en Resources/Audio/SFX, sin extensión (.wav, .ogg o .mp3).</summary>
        public readonly string File;

        /// <summary>Volumen base 0-1 (luego se multiplica por el ajuste "Efectos").</summary>
        public readonly float Volume;

        /// <summary>Variación aleatoria de tono (±): 0.05 = entre 0.95 y 1.05. Evita que suene repetitivo.</summary>
        public readonly float PitchJitter;

        /// <summary>Segundos mínimos entre dos reproducciones (los que lleguen antes se ignoran).</summary>
        public readonly float MinInterval;

        public SoundSpec(string file, float volume = 1f, float pitchJitter = 0f, float minInterval = 0.03f)
        {
            File        = file;
            Volume      = volume;
            PitchJitter = pitchJitter;
            MinInterval = minInterval;
        }
    }

    /// <summary>
    /// Archivo y ajustes de cada sonido. Para meter un sonido basta con dejar el archivo con este
    /// nombre en Assets/Resources/Audio/SFX (o Music); no hay que tocar código ni escenas.
    /// Los volúmenes se pueden retocar aquí una vez escuchados en el móvil.
    /// </summary>
    public static class SoundCatalog
    {
        public const string SfxFolder   = "Audio/SFX/";
        public const string MusicFolder = "Audio/Music/";

        private static readonly Dictionary<SoundId, SoundSpec> _sounds = new Dictionary<SoundId, SoundSpec>
        {
            // Interfaz
            { SoundId.UiTap,             new SoundSpec("ui_tap",              0.5f, 0.04f, 0.05f) },
            { SoundId.UiError,           new SoundSpec("ui_error",            0.7f) },
            { SoundId.UiSuccess,         new SoundSpec("ui_success",          0.7f) },

            // App
            { SoundId.CheckInSaved,      new SoundSpec("app_checkin_saved",   0.8f) },
            { SoundId.DiarySaved,        new SoundSpec("app_diary_saved",     0.8f) },
            { SoundId.StreakMilestone,   new SoundSpec("app_streak_milestone") },
            { SoundId.Who5Completed,     new SoundSpec("app_who5_completed",  0.8f) },
            { SoundId.MinigameCompleted, new SoundSpec("app_minigame_completed", 0.8f) },
            { SoundId.NewRecord,         new SoundSpec("app_new_record") },
            { SoundId.CoinsEarned,       new SoundSpec("app_coins",           0.7f) },

            // Zona Segura
            { SoundId.ShopBuy,           new SoundSpec("safezone_buy",        0.8f) },
            { SoundId.ItemPlace,         new SoundSpec("safezone_place",      0.8f, 0.05f) },
            { SoundId.ItemStore,         new SoundSpec("safezone_store",      0.7f) },
            { SoundId.ItemSell,          new SoundSpec("safezone_sell",       0.7f) },

            // BreathJump
            { SoundId.BreathInhale,      new SoundSpec("bj_inhale",           0.6f) },   // 4 s (tuning.inhaleSeconds)
            { SoundId.BreathExhale,      new SoundSpec("bj_exhale",           0.6f) },   // 6 s (tuning.exhaleSeconds)
            { SoundId.BreathJump,        new SoundSpec("bj_jump",             0.7f, 0.05f) },
            { SoundId.BreathLand,        new SoundSpec("bj_land",             0.7f, 0.08f) },
            { SoundId.BreathFall,        new SoundSpec("bj_fall",             0.8f) },
            { SoundId.BreathPerfect,     new SoundSpec("bj_perfect",          0.8f) },
            { SoundId.BreathGood,        new SoundSpec("bj_good",             0.7f) },
            { SoundId.BreathOffRhythm,   new SoundSpec("bj_off_rhythm",       0.6f) },
            { SoundId.BreathGoal,        new SoundSpec("bj_goal") },

            // FruitNinja
            { SoundId.FruitLaunch,       new SoundSpec("fn_launch",           0.3f, 0.10f, 0.08f) },
            { SoundId.FruitSlice,        new SoundSpec("fn_slice",            0.7f, 0.10f, 0.04f) },
            { SoundId.FruitCombo,        new SoundSpec("fn_combo",            0.7f) },
            { SoundId.FruitBigCombo,     new SoundSpec("fn_big_combo") },
            { SoundId.FruitSpecial,      new SoundSpec("fn_special",          0.9f) },
            { SoundId.FruitMiss,         new SoundSpec("fn_miss",             0.5f, 0.05f, 0.15f) },
            { SoundId.FruitTimeUp,       new SoundSpec("fn_time_up") },

            // StarFisher
            { SoundId.StarCharge,        new SoundSpec("sf_charge",           0.5f) },
            { SoundId.StarCast,          new SoundSpec("sf_cast",             0.8f, 0.05f) },
            { SoundId.StarPerfectCast,   new SoundSpec("sf_perfect_cast",     0.8f) },
            { SoundId.StarHookLand,      new SoundSpec("sf_hook_land",        0.6f, 0.05f) },
            { SoundId.StarBite,          new SoundSpec("sf_bite") },
            { SoundId.StarReelTap,       new SoundSpec("sf_reel_tap",         0.6f, 0.08f, 0.05f) },
            { SoundId.StarTierUp,        new SoundSpec("sf_tier_up",          0.8f) },
            { SoundId.StarCaught,        new SoundSpec("sf_caught") },
            { SoundId.StarNewDiscovery,  new SoundSpec("sf_new_star") },
            { SoundId.StarRelease,       new SoundSpec("sf_release",          0.8f) },
            { SoundId.StarEscape,        new SoundSpec("sf_escape",           0.7f) },
            { SoundId.StarFinish,        new SoundSpec("sf_finish",           0.8f) },
        };

        private static readonly Dictionary<MusicId, string> _music = new Dictionary<MusicId, string>
        {
            { MusicId.BreathJump, "music_breathjump" },
            { MusicId.FruitNinja, "music_fruitninja" },
            { MusicId.StarFisher, "music_starfisher" },
        };

        /// <summary>Volumen base de la música de los minijuegos (luego por el ajuste "Música").</summary>
        public const float MusicVolume = 0.6f;

        public static bool TryGet(SoundId id, out SoundSpec spec) => _sounds.TryGetValue(id, out spec);

        public static string GetMusicFile(MusicId id) => _music.TryGetValue(id, out var file) ? file : null;

        public static IEnumerable<KeyValuePair<SoundId, SoundSpec>> AllSounds => _sounds;
        public static IEnumerable<KeyValuePair<MusicId, string>>    AllMusic  => _music;
    }
}
