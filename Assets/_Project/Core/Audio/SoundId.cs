namespace Lutra.Core.Audio
{
    /// <summary>
    /// Efectos de sonido de la app. Cada uno se carga de Resources/Audio/SFX/&lt;archivo&gt;
    /// (el nombre de archivo está en SoundCatalog). Si el archivo no existe no suena nada.
    /// Catálogo completo con cuándo suena cada uno en docs/AUDIO.md.
    /// Los valores nuevos van al final.
    /// </summary>
    public enum SoundId
    {
        // ── Interfaz ───────────────────────────────────────────────────
        UiTap,              // cualquier botón, toggle o elemento pulsable (automático)
        UiError,            // toast de error
        UiSuccess,          // toast de éxito

        // ── App ────────────────────────────────────────────────────────
        CheckInSaved,       // check-in emocional guardado
        DiarySaved,         // entrada de diario guardada
        StreakMilestone,    // hito de racha (7, 14, 30 días)
        Who5Completed,      // cuestionario WHO-5 enviado
        MinigameCompleted,  // pantalla de resultado de un minijuego
        NewRecord,          // nuevo récord en un minijuego
        CoinsEarned,        // monedas ganadas al terminar un minijuego

        // ── Zona Segura ────────────────────────────────────────────────
        ShopBuy,            // compra confirmada
        ItemPlace,          // objeto colocado en la habitación
        ItemStore,          // objeto guardado en el inventario
        ItemSell,           // objeto vendido

        // ── BreathJump ─────────────────────────────────────────────────
        BreathInhale,       // mantener pulsado (inspirar); se corta al soltar
        BreathJump,         // soltar: salto
        BreathLand,         // aterriza en una plataforma
        BreathFall,         // cae al agua
        BreathPerfect,      // valoración "perfecta"
        BreathGood,         // valoración "buena"
        BreathOffRhythm,    // valoración "fuera de ritmo"
        BreathGoal,         // llega a la meta

        // ── FruitNinja ─────────────────────────────────────────────────
        FruitLaunch,        // sale una pompa
        FruitSlice,         // corta una pompa
        FruitCombo,         // combo de 3 o más
        FruitBigCombo,      // combo grande (zoom y congelado)
        FruitSpecial,       // pompa especial
        FruitMiss,          // una pompa cae sin cortar
        FruitTimeUp,        // "¡Tiempo!"

        // ── StarFisher ─────────────────────────────────────────────────
        StarCharge,         // barra de fuerza cargando; se corta al soltar
        StarCast,           // lanzamiento
        StarPerfectCast,    // lanzamiento perfecto
        StarHookLand,       // el anzuelo llega a su sitio
        StarBite,           // ha picado
        StarReelTap,        // cada toque al recoger
        StarTierUp,         // la estrella sube de rareza al recoger
        StarCaught,         // pescada (destello blanco)
        StarNewDiscovery,   // ficha de una estrella nueva
        StarRelease,        // la estrella sube al soltarla
        StarEscape,         // se escapa
        StarFinish,         // fin de la partida

        // ── BreathJump (añadidos después: los valores nuevos van al final) ──
        BreathExhale        // al soltar (espirar); se corta si se vuelve a inspirar antes
    }

    /// <summary>
    /// Música de gameplay de los minijuegos. Se carga de Resources/Audio/Music/&lt;archivo&gt;.
    /// Beatmaker no lleva: la música la hace el usuario.
    /// </summary>
    public enum MusicId
    {
        None,
        BreathJump,
        FruitNinja,
        StarFisher
    }
}
