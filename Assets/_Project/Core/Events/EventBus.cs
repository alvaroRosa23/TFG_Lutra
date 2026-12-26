using System;
using UnityEngine;
using Lutra.Core.Data.Models;
using Lutra.Core.Architecture;

namespace Lutra.Core.Events
{
    /// <summary>
    /// Canal de eventos estático que desacopla emisores y receptores.
    ///
    /// USO:
    ///   Suscribir  → EventBus.OnEmotionRegistered += _onEmotionRegistered;
    ///   Emitir     → EventBus.EmitEmotionRegistered(record);
    ///   Limpiar    → EventBus.OnEmotionRegistered -= _onEmotionRegistered; (en OnDisable/OnDestroy)
    ///
    /// Cada Emit* itera los suscriptores individualmente: una excepción en uno no cancela los demás.
    /// </summary>
    public static class EventBus
    {
        // ── Emociones ──────────────────────────────────────────────────

        public static event Action<EmotionRecord> OnEmotionRegistered;
        public static event Action<EmotionType>   OnCurrentEmotionChanged;

        // ── Racha ──────────────────────────────────────────────────────

        public static event Action<int> OnStreakUpdated;

        // ── Navegación ─────────────────────────────────────────────────

        public static event Action<AppState> OnScreenChanged;

        // ── Diario ─────────────────────────────────────────────────────

        public static event Action<DiaryEntry> OnDiaryEntrySaved;

        // ── Ajustes ────────────────────────────────────────────────────

        public static event Action<AppSettings> OnSettingsChanged;

        /// <summary>Idioma mostrado (código): lo emite Loc.SetLanguage. LocalizedText se refresca solo;
        /// quien pinte textos con Loc.T y pueda estar visible al cambiarlo debe repintarlos.</summary>
        public static event Action<string> OnLanguageChanged;

        // ── Recompensas ────────────────────────────────────────────────

        /// <summary>
        /// Recompensa entregada (monedas y/o ítem). Toda entrega nueva debe emitirlo para que
        /// aparezca en el centro de notificaciones. La sincronización con Firestore no lo emite.
        /// </summary>
        public static event Action<RewardGrant> OnRewardGranted;

        // ── Centro de notificaciones ───────────────────────────────────

        /// <summary>Cambió la bandeja; true = hay algo pendiente (la "!" del menú principal).</summary>
        public static event Action<bool> OnNotificationsChanged;

        // ── Modal de emoción ───────────────────────────────────────────

        public static event Action OnEmotionModalRequested;

        // ── Barra de navegación ────────────────────────────────────────

        /// <summary>
        /// Oculta (false) o vuelve a mostrar (true) la barra inferior dentro de la pantalla actual,
        /// p. ej. en el editor del diario. Al cambiar de pantalla manda de nuevo el estado.
        /// </summary>
        public static event Action<bool> OnNavBarVisibilityRequested;

        // ── Tema visual ────────────────────────────────────────────────

        /// <summary>
        /// Colores efectivos del tema (emoción + paleta cultural): primario y de fondo. ThemeManager lo
        /// emite en cada frame de la transición y al aplicar un tema; lo escuchan los ThemedGraphic.
        /// </summary>
        public static event Action<Color, Color> OnThemeColorsChanged;

        // ── Métodos de emisión ─────────────────────────────────────────

        public static void EmitEmotionRegistered(EmotionRecord record)     => _safeInvoke(OnEmotionRegistered, record, nameof(OnEmotionRegistered));
        public static void EmitCurrentEmotionChanged(EmotionType emotion)  => _safeInvoke(OnCurrentEmotionChanged, emotion, nameof(OnCurrentEmotionChanged));
        public static void EmitStreakUpdated(int days)                      => _safeInvoke(OnStreakUpdated, days, nameof(OnStreakUpdated));
        public static void EmitScreenChanged(AppState state)                => _safeInvoke(OnScreenChanged, state, nameof(OnScreenChanged));
        public static void EmitDiaryEntrySaved(DiaryEntry entry)            => _safeInvoke(OnDiaryEntrySaved, entry, nameof(OnDiaryEntrySaved));
        public static void EmitSettingsChanged(AppSettings settings)        => _safeInvoke(OnSettingsChanged, settings, nameof(OnSettingsChanged));
        public static void EmitLanguageChanged(string language)             => _safeInvoke(OnLanguageChanged, language, nameof(OnLanguageChanged));
        public static void EmitRewardGranted(RewardGrant grant)             => _safeInvoke(OnRewardGranted, grant, nameof(OnRewardGranted));
        public static void EmitNotificationsChanged(bool needsAttention)    => _safeInvoke(OnNotificationsChanged, needsAttention, nameof(OnNotificationsChanged));
        public static void EmitEmotionModalRequested()                       => _safeInvoke(OnEmotionModalRequested, nameof(OnEmotionModalRequested));
        public static void EmitNavBarVisibilityRequested(bool visible)       => _safeInvoke(OnNavBarVisibilityRequested, visible, nameof(OnNavBarVisibilityRequested));
        public static void EmitThemeColorsChanged(Color primary, Color background) => _safeInvoke(OnThemeColorsChanged, primary, background, nameof(OnThemeColorsChanged));

        // ── Limpieza ───────────────────────────────────────────────────

        public static void ClearAllListeners()
        {
            OnEmotionRegistered     = null;
            OnCurrentEmotionChanged = null;
            OnStreakUpdated         = null;
            OnScreenChanged         = null;
            OnDiaryEntrySaved       = null;
            OnSettingsChanged       = null;
            OnLanguageChanged       = null;
            OnRewardGranted         = null;
            OnNotificationsChanged  = null;
            OnEmotionModalRequested = null;
            OnNavBarVisibilityRequested = null;
            OnThemeColorsChanged    = null;
        }

        // ── Helpers de invocación segura ───────────────────────────────

        private static void _safeInvoke(Action evt, string name)
        {
            if (evt == null) return;
            foreach (Delegate d in evt.GetInvocationList())
                try   { ((Action)d)(); }
                catch (Exception ex) { Debug.LogError($"[EventBus] {name}: {ex.Message}"); }
        }

        private static void _safeInvoke<T>(Action<T> evt, T arg, string name)
        {
            if (evt == null) return;
            foreach (Delegate d in evt.GetInvocationList())
                try   { ((Action<T>)d)(arg); }
                catch (Exception ex) { Debug.LogError($"[EventBus] {name}: {ex.Message}"); }
        }

        private static void _safeInvoke<T1, T2>(Action<T1, T2> evt, T1 a1, T2 a2, string name)
        {
            if (evt == null) return;
            foreach (Delegate d in evt.GetInvocationList())
                try   { ((Action<T1, T2>)d)(a1, a2); }
                catch (Exception ex) { Debug.LogError($"[EventBus] {name}: {ex.Message}"); }
        }
    }
}
