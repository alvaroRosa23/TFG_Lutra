using System;
using System.Collections.Generic;
using UnityEngine;
using Lutra.Core.Audio;
using Lutra.Core.Data.Models;

namespace Lutra.Minigames
{
    /// <summary>
    /// Clase base para todos los minijuegos de Lutra.
    /// Implementa el ciclo de vida de IMinigame y proporciona helpers para
    /// calcular duración y construir el MinigameResult final.
    ///
    /// Cada minijuego concreto:
    ///   - Override OnInitialize(), OnGameStarted(), OnGamePaused(), OnGameResumed()
    ///   - Implementa OnGameEnded(bool) donde calcula su RelaxationScore y métricas
    ///   - Llama a BuildResult() y lo asigna a _result antes de que EndGame termine
    ///   - Override GameplayMusic si lleva música: suena en bucle durante la partida, baja en las
    ///     pausas y se para al terminar (AudioManager). Los clips van en Resources/Audio/Music.
    ///   - Los efectos que suenan al pausar se congelan y siguen donde iban al reanudar.
    /// </summary>
    public abstract class MinigameBase : MonoBehaviour, IMinigame
    {
        // ── IMinigame ──────────────────────────────────────────────────

        public abstract MinigameType Type { get; }
        public bool IsPlaying => _isPlaying;
        public event Action<MinigameResult> OnGameCompleted;

        /// <summary>Música de la partida (None = sin música, como Beatmaker).</summary>
        protected virtual MusicId GameplayMusic => MusicId.None;

        // ── Estado protegido ───────────────────────────────────────────

        protected EmotionType   _emotionBefore;
        protected DateTime      _startTime;
        protected bool          _isPlaying;
        protected MinigameResult _result;

        // ── IMinigame — implementación pública ─────────────────────────

        public void Initialize(EmotionType emotionBefore)
        {
            _emotionBefore = emotionBefore;
            _result        = null;
            OnInitialize();
        }

        public void StartGame()
        {
            if (_isPlaying) return;
            _startTime = DateTime.Now;
            _isPlaying = true;
            if (GameplayMusic != MusicId.None) AudioManager.PlayMusic(GameplayMusic);
            OnGameStarted();
        }

        public void PauseGame()
        {
            if (!_isPlaying) return;
            _isPlaying = false;
            AudioManager.PauseSfx();
            if (GameplayMusic != MusicId.None) AudioManager.SetMusicPaused(true);
            OnGamePaused();
        }

        public void ResumeGame()
        {
            if (_isPlaying || _result != null) return; // en curso o ya terminada
            _isPlaying = true;
            AudioManager.ResumeSfx();
            if (GameplayMusic != MusicId.None) AudioManager.SetMusicPaused(false);
            OnGameResumed();
        }

        public void EndGame(bool completedNaturally)
        {
            if (!_isPlaying && _result != null) return; // ya terminado

            _isPlaying = false;
            AudioManager.DiscardPausedSfx();
            if (GameplayMusic != MusicId.None) AudioManager.StopMusic();
            OnGameEnded(completedNaturally);

            // Si la subclase no construyó el resultado, generamos uno básico
            if (_result == null)
                _result = BuildResult(0f, completedNaturally);

            OnGameCompleted?.Invoke(_result);
        }

        // ── Hooks virtuales ────────────────────────────────────────────

        /// <summary>Llamado en Initialize(). Override para preparar el estado inicial.</summary>
        protected virtual void OnInitialize() { }

        /// <summary>Llamado en StartGame(). Override para iniciar la lógica del juego.</summary>
        protected virtual void OnGameStarted() { }

        /// <summary>Llamado en PauseGame(). Override para pausar timers, animaciones, etc.</summary>
        protected virtual void OnGamePaused() { }

        /// <summary>Llamado en ResumeGame(). Override para reanudar timers, animaciones, etc.</summary>
        protected virtual void OnGameResumed() { }

        /// <summary>
        /// Llamado en EndGame(). Debe calcular RelaxationScore, métricas y asignar _result
        /// con BuildResult() antes de retornar.
        /// </summary>
        protected abstract void OnGameEnded(bool completedNaturally);

        // ── Helpers protegidos ─────────────────────────────────────────

        /// <summary>Devuelve los segundos transcurridos desde que empezó la partida.</summary>
        protected float CalculateDuration()
        {
            return (float)(DateTime.Now - _startTime).TotalSeconds;
        }

        /// <summary>
        /// Construye y devuelve un MinigameResult con los datos de la sesión actual.
        /// Llamar desde OnGameEnded() y asignar el retorno a _result.
        /// </summary>
        protected MinigameResult BuildResult(float relaxationScore, bool completedNaturally,
                                              Dictionary<string, float> metrics = null)
        {
            return new MinigameResult(Type, _emotionBefore)
            {
                StartTime          = _startTime,
                DurationSeconds    = Mathf.RoundToInt(CalculateDuration()),
                RelaxationScore    = Mathf.Clamp01(relaxationScore),
                CompletedNaturally = completedNaturally,
                Metrics            = metrics ?? new Dictionary<string, float>()
            };
        }

        // ── Cierre de la aplicación ────────────────────────────────────

        // Al cerrar la app (o salir de Play Mode) los servicios se destruyen en orden arbitrario:
        // intentar guardar la partida desde OnDestroy fallaría porque DataRepository ya no está.
        private static bool _applicationQuitting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void _resetQuittingFlag()
        {
            // Necesario si "Enter Play Mode Options" desactiva el domain reload
            _applicationQuitting = false;
            Application.quitting -= _onApplicationQuitting;
            Application.quitting += _onApplicationQuitting;
        }

        private static void _onApplicationQuitting() => _applicationQuitting = true;

        // ── Unity lifecycle ────────────────────────────────────────────

        // Solo se reanuda al volver a primer plano si la pausa la provocó la app
        // (no si el minijuego ya estaba pausado, p.ej. con un diálogo de salida abierto).
        private bool _pausedByApplication;

        protected virtual void OnApplicationPause(bool paused)
        {
            if (paused && _isPlaying)
            {
                _pausedByApplication = true;
                PauseGame();
            }
            else if (!paused && _pausedByApplication)
            {
                _pausedByApplication = false;
                ResumeGame();
            }
        }

        protected virtual void OnDestroy()
        {
            if (!_isPlaying) return;

            // La app se está cerrando: la partida se descarta sin persistir
            if (_applicationQuitting)
            {
                _isPlaying = false;
                return;
            }

            // Forzar cierre si la escena se descarga con la partida en curso
            EndGame(completedNaturally: false);
        }
    }
}
