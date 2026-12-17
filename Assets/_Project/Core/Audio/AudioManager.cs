using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Lutra.Core.Architecture;
using Lutra.Core.Data.Models;
using Lutra.Core.Events;
using Lutra.Core.Systems;

namespace Lutra.Core.Audio
{
    /// <summary>
    /// Efectos de sonido y música de los minijuegos. Único punto de entrada para sonar algo:
    ///   AudioManager.Play(SoundId.X)                       → efecto suelto
    ///   var h = AudioManager.PlayStoppable(SoundId.X); ... AudioManager.Stop(h)   → efecto que se corta
    ///   AudioManager.PlayMusic(MusicId.X) / StopMusic()    → música de gameplay
    ///
    /// Los clips se cargan por nombre de Resources/Audio/SFX y Resources/Audio/Music (SoundCatalog).
    /// Un archivo que falta no da error: no suena y en el editor se avisa una vez por consola.
    ///
    /// Respeta los ajustes "Música" y "Efectos" (AppSettings). Mientras suena la música de un
    /// minijuego, el audio ambiental del tema (ThemeManager) se baja a 0 con AmbientScale.
    ///
    /// Toques en la interfaz: suena UiTap al pulsar cualquier botón, toggle o elemento con
    /// IPointerClickHandler (no al arrastrar). Se decide al final del frame (LateUpdate): si ese
    /// mismo frame ha sonado otro efecto (p. ej. un error) o se ha llamado a SuppressClickSound
    /// (acciones que van a sonar al terminar, como comprar), el toque no suena para no solaparse.
    /// Para quitarlo siempre en un elemento concreto, añadirle NoClickSound.
    ///
    /// Pausa de minijuegos: PauseSfx congela los efectos que estén sonando y ResumeSfx los
    /// continúa desde donde iban (MinigameBase lo hace en PauseGame / ResumeGame).
    ///
    /// Se crea solo la primera vez que se usa (también al probar una escena de minijuego suelta);
    /// GameManager lo crea al arrancar para que escuche los eventos desde el principio.
    /// </summary>
    public class AudioManager : BaseService
    {
        // ── Configuración ──────────────────────────────────────────────

        private const int   VoiceCount        = 12;
        private const float MusicFadeSeconds  = 0.8f;
        private const float MusicPausedScale  = 0.35f;  // música con la partida en pausa (diálogo de salir, libro)
        private const float AmbientFadeSpeed  = 1.5f;   // unidades/s del volumen ambiental al entrar/salir de un minijuego

        // ── Instancia ──────────────────────────────────────────────────

        private static AudioManager _instance;
        private static bool         _quitting;

        /// <summary>
        /// Multiplicador del audio ambiental del tema (ThemeManager): ajuste "Música" × 0 mientras
        /// suena la música de un minijuego (con fundido).
        /// </summary>
        public static float AmbientScale { get; private set; } = 1f;

        /// <summary>
        /// Volumen del ajuste "Efectos" (0-1). Para motores de audio propios que no pasan por
        /// Play (Beatmaker): multiplicar el volumen de sus fuentes por este valor.
        /// </summary>
        public static float SfxVolume => EnsureInstance() != null ? _instance._sfxVolume : 1f;

        // ── Estado ─────────────────────────────────────────────────────

        private AudioSource[] _voices;
        private int[]         _voiceTokens;
        private SoundId[]     _voiceIds;
        private bool[]        _voicePaused;   // pausados con PauseSfx: no se reutilizan hasta reanudar o descartar
        private int           _nextVoice;
        private int           _tokenCounter;

        private AudioSource _musicSource;
        private Coroutine   _musicFade;
        private MusicId     _currentMusic = MusicId.None;
        private bool        _musicPaused;

        private float _sfxVolume   = 1f;
        private float _musicVolume = 1f;
        private float _ambientDuck = 1f;  // 1 = sin música de minijuego, 0 = con ella

        private readonly Dictionary<string, AudioClip> _clipCache    = new Dictionary<string, AudioClip>();
        private readonly HashSet<string>               _missingFiles = new HashSet<string>();
        private readonly Dictionary<SoundId, float>    _lastPlayed   = new Dictionary<SoundId, float>();

        // Toques en la interfaz
        private PointerEventData          _pointerData;
        private EventSystem               _pointerDataSystem;
        private readonly List<RaycastResult> _raycastResults = new List<RaycastResult>();
        private GameObject _pressTarget;
        private Vector2    _pressPosition;
        private bool       _tapPending;
        private int        _suppressTapFrame = -1;
        private int        _otherSoundFrame  = -1;

        // ── API estática ───────────────────────────────────────────────

        /// <summary>Crea el AudioManager si aún no existe (GameManager lo llama al arrancar).</summary>
        public static AudioManager EnsureInstance()
        {
            if (_instance != null || _quitting) return _instance;

            var go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<AudioManager>();
            return _instance;
        }

        /// <summary>Reproduce un efecto suelto.</summary>
        public static void Play(SoundId id) => EnsureInstance()?._play(id, loop: false);

        /// <summary>Reproduce un efecto que se puede cortar con Stop (p. ej. una carga mientras se mantiene pulsado).</summary>
        public static SoundHandle PlayStoppable(SoundId id, bool loop = false)
            => EnsureInstance()?._play(id, loop) ?? SoundHandle.None;

        /// <summary>Corta un efecto lanzado con PlayStoppable (si sigue sonando y es el mismo).</summary>
        public static void Stop(SoundHandle handle, float fadeSeconds = 0.08f)
        {
            if (_instance != null) _instance._stop(handle, fadeSeconds);
        }

        /// <summary>Empieza la música de un minijuego en bucle (con fundido). None = parar.</summary>
        public static void PlayMusic(MusicId id) => EnsureInstance()?._playMusic(id);

        /// <summary>Para la música del minijuego con fundido y devuelve el ambiental del tema.</summary>
        public static void StopMusic()
        {
            if (_instance != null) _instance._playMusic(MusicId.None);
        }

        /// <summary>
        /// Quita el toque de interfaz del clic de este frame. Llamarlo en el clic (antes del primer
        /// await) de las acciones que van a sonar al terminar: comprar, colocar, guardar...
        /// </summary>
        public static void SuppressClickSound()
        {
            if (_instance != null) _instance._suppressTapFrame = Time.frameCount;
        }

        /// <summary>Congela los efectos que están sonando (no los de interfaz) para continuarlos con ResumeSfx.</summary>
        public static void PauseSfx()
        {
            if (_instance == null) return;
            var m = _instance;
            for (int i = 0; i < VoiceCount; i++)
            {
                if (!m._voices[i].isPlaying || _isUiSound(m._voiceIds[i])) continue;
                m._voices[i].Pause();
                m._voicePaused[i] = true;
            }
        }

        /// <summary>Continúa los efectos congelados con PauseSfx desde donde iban.</summary>
        public static void ResumeSfx()
        {
            if (_instance == null) return;
            var m = _instance;
            for (int i = 0; i < VoiceCount; i++)
            {
                if (!m._voicePaused[i]) continue;
                m._voicePaused[i] = false;
                m._voices[i].UnPause();
            }
        }

        /// <summary>Descarta los efectos congelados (la partida termina estando en pausa).</summary>
        public static void DiscardPausedSfx()
        {
            if (_instance == null) return;
            var m = _instance;
            for (int i = 0; i < VoiceCount; i++)
            {
                if (!m._voicePaused[i]) continue;
                m._voicePaused[i] = false;
                m._voiceTokens[i] = 0;
                m._voices[i].Stop();
            }
        }

        /// <summary>Baja la música mientras la partida está en pausa (true) o la recupera (false).</summary>
        public static void SetMusicPaused(bool paused)
        {
            if (_instance == null) return;
            _instance._musicPaused = paused;
            _instance._applyMusicVolume();
        }

        // ── Unity lifecycle ────────────────────────────────────────────

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void _resetStatics()
        {
            // Necesario si "Enter Play Mode Options" desactiva el domain reload
            _instance    = null;
            _quitting    = false;
            AmbientScale = 1f;
            Application.quitting -= _onQuitting;
            Application.quitting += _onQuitting;
        }

        private static void _onQuitting() => _quitting = true;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            _createSources();
            _readSettings();
            RegisterSelf();
        }

        private void OnEnable()
        {
            EventBus.OnSettingsChanged   += _onSettingsChanged;
            EventBus.OnEmotionRegistered += _onEmotionRegistered;
            EventBus.OnDiaryEntrySaved   += _onDiaryEntrySaved;
            EventBus.OnRewardGranted     += _onRewardGranted;
        }

        private void OnDisable()
        {
            EventBus.OnSettingsChanged   -= _onSettingsChanged;
            EventBus.OnEmotionRegistered -= _onEmotionRegistered;
            EventBus.OnDiaryEntrySaved   -= _onDiaryEntrySaved;
            EventBus.OnRewardGranted     -= _onRewardGranted;
        }

        protected override void OnDestroy()
        {
            if (_instance == this)
            {
                _instance    = null;
                AmbientScale = 1f;
            }
            base.OnDestroy();
        }

        private void Update()
        {
            _tickAmbient();
            _tickUiTaps();
        }

        /// <summary>Después de todos los Update (incluido el clic del botón): suena el toque si nadie lo ha tapado.</summary>
        private void LateUpdate()
        {
            if (!_tapPending) return;
            _tapPending = false;

            int frame = Time.frameCount;
            if (_suppressTapFrame == frame || _otherSoundFrame == frame) return;
            _play(SoundId.UiTap, loop: false);
        }

        // ── Efectos ────────────────────────────────────────────────────

        private SoundHandle _play(SoundId id, bool loop)
        {
            if (_sfxVolume <= 0f) return SoundHandle.None;
            if (!SoundCatalog.TryGet(id, out var spec)) return SoundHandle.None;

            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(id, out float last) && now - last < spec.MinInterval)
                return SoundHandle.None;

            var clip = _loadClip(SoundCatalog.SfxFolder, spec.File);
            if (clip == null) return SoundHandle.None;

            _lastPlayed[id] = now;
            if (id != SoundId.UiTap) _otherSoundFrame = Time.frameCount;

            int index = _takeVoice();
            var voice = _voices[index];
            voice.Stop();
            voice.clip   = clip;
            voice.loop   = loop;
            voice.volume = spec.Volume * _sfxVolume;
            voice.pitch  = spec.PitchJitter > 0f ? 1f + Random.Range(-spec.PitchJitter, spec.PitchJitter) : 1f;
            voice.Play();

            _voiceIds[index]    = id;
            _voiceTokens[index] = ++_tokenCounter;
            return new SoundHandle(index, _tokenCounter);
        }

        private void _stop(SoundHandle handle, float fadeSeconds)
        {
            if (!handle.IsValid || handle.Voice >= VoiceCount) return;
            if (_voiceTokens[handle.Voice] != handle.Token) return; // la voz ya se usó para otro sonido

            _voiceTokens[handle.Voice] = 0;
            _voicePaused[handle.Voice] = false;
            var voice = _voices[handle.Voice];
            if (fadeSeconds <= 0f || !voice.isPlaying) voice.Stop();
            else StartCoroutine(_fadeOutVoice(voice, handle.Voice, fadeSeconds));
        }

        private IEnumerator _fadeOutVoice(AudioSource voice, int index, float seconds)
        {
            float from = voice.volume;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                if (_voiceTokens[index] != 0) yield break; // otra reproducción ha tomado la voz
                voice.volume = Mathf.Lerp(from, 0f, t / seconds);
                yield return null;
            }
            if (_voiceTokens[index] == 0) voice.Stop();
        }

        // ── Música ─────────────────────────────────────────────────────

        private void _playMusic(MusicId id)
        {
            if (id == _currentMusic) return;
            _currentMusic = id;
            _musicPaused  = false;

            if (_musicFade != null) StopCoroutine(_musicFade);

            AudioClip clip = null;
            string file = SoundCatalog.GetMusicFile(id);
            if (!string.IsNullOrEmpty(file)) clip = _loadClip(SoundCatalog.MusicFolder, file);

            _musicFade = StartCoroutine(_switchMusic(clip));
        }

        private IEnumerator _switchMusic(AudioClip clip)
        {
            // Fundido de salida de lo que sonara
            if (_musicSource.isPlaying)
            {
                float from = _musicSource.volume;
                for (float t = 0f; t < MusicFadeSeconds; t += Time.unscaledDeltaTime)
                {
                    _musicSource.volume = Mathf.Lerp(from, 0f, t / MusicFadeSeconds);
                    yield return null;
                }
                _musicSource.Stop();
            }

            _musicSource.clip = clip;
            if (clip == null)
            {
                _musicFade = null;
                yield break;
            }

            _musicSource.volume = 0f;
            _musicSource.Play();

            for (float t = 0f; t < MusicFadeSeconds; t += Time.unscaledDeltaTime)
            {
                _musicSource.volume = Mathf.Lerp(0f, _targetMusicVolume(), t / MusicFadeSeconds);
                yield return null;
            }

            _musicFade = null;
            _applyMusicVolume();
        }

        private float _targetMusicVolume()
            => SoundCatalog.MusicVolume * _musicVolume * (_musicPaused ? MusicPausedScale : 1f);

        private void _applyMusicVolume()
        {
            if (_musicFade != null) return; // el fundido termina en el volumen correcto
            _musicSource.volume = _targetMusicVolume();
        }

        /// <summary>El ambiental del tema se apaga poco a poco mientras hay música de minijuego.</summary>
        private void _tickAmbient()
        {
            float target = _currentMusic != MusicId.None && _musicSource.clip != null ? 0f : 1f;
            _ambientDuck = Mathf.MoveTowards(_ambientDuck, target, AmbientFadeSpeed * Time.unscaledDeltaTime);
            AmbientScale = _musicVolume * _ambientDuck;
        }

        // ── Toques en la interfaz ──────────────────────────────────────

        /// <summary>
        /// Al pulsar se busca el elemento que recibiría el clic; suena al soltar si el dedo apenas
        /// se ha movido (así no suena al desplazar una lista empezando sobre un botón).
        /// </summary>
        private void _tickUiTaps()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;

            if (pointer.press.wasPressedThisFrame)
            {
                _pressPosition = pointer.position.ReadValue();
                _pressTarget   = _findClickTarget(_pressPosition);
            }
            else if (pointer.press.wasReleasedThisFrame && _pressTarget != null)
            {
                float threshold = EventSystem.current != null ? EventSystem.current.pixelDragThreshold * 2f : 20f;
                if ((pointer.position.ReadValue() - _pressPosition).sqrMagnitude <= threshold * threshold)
                    _tapPending = true; // se decide en LateUpdate
                _pressTarget = null;
            }
        }

        private GameObject _findClickTarget(Vector2 position)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) return null;

            if (_pointerData == null || _pointerDataSystem != eventSystem)
            {
                _pointerData       = new PointerEventData(eventSystem);
                _pointerDataSystem = eventSystem;
            }
            _pointerData.position = position;

            _raycastResults.Clear();
            eventSystem.RaycastAll(_pointerData, _raycastResults);
            if (_raycastResults.Count == 0) return null;

            var handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(_raycastResults[0].gameObject);
            if (handler == null) return null;
            if (handler.GetComponentInParent<NoClickSound>() != null) return null;

            var selectable = handler.GetComponent<Selectable>();
            if (selectable != null && !selectable.IsInteractable()) return null;

            return handler;
        }

        // ── Eventos de la app ──────────────────────────────────────────

        private void _onEmotionRegistered(EmotionRecord record) => _play(SoundId.CheckInSaved, loop: false);
        private void _onDiaryEntrySaved(DiaryEntry entry)       => _play(SoundId.DiarySaved, loop: false);

        private void _onRewardGranted(RewardGrant grant)
        {
            if (grant != null && grant.Source == RewardSource.StreakMilestone)
                _play(SoundId.StreakMilestone, loop: false);
        }

        // ── Ajustes ────────────────────────────────────────────────────

        private void _readSettings()
        {
            if (ServiceLocator.TryGet<SettingsManager>(out var settings) && settings.Current != null)
                _onSettingsChanged(settings.Current);
        }

        private void _onSettingsChanged(AppSettings settings)
        {
            if (settings == null) return;

            _sfxVolume   = Mathf.Clamp01(settings.SfxVolume);
            _musicVolume = Mathf.Clamp01(settings.MusicVolume);

            // Con los efectos a 0 se corta lo que esté sonando (cargas en bucle, etc.)
            if (_sfxVolume <= 0f)
                foreach (var voice in _voices) voice.Stop();

            _applyMusicVolume();
        }

        // ── Helpers ────────────────────────────────────────────────────

        private void _createSources()
        {
            _voices      = new AudioSource[VoiceCount];
            _voiceTokens = new int[VoiceCount];
            _voiceIds    = new SoundId[VoiceCount];
            _voicePaused = new bool[VoiceCount];
            for (int i = 0; i < VoiceCount; i++)
                _voices[i] = _newSource();

            _musicSource      = _newSource();
            _musicSource.loop = true;
            _musicSource.priority = 64;
        }

        /// <summary>Siguiente voz en rueda, saltando las pausadas (si todas lo están, se usa igual).</summary>
        private int _takeVoice()
        {
            for (int tries = 0; tries < VoiceCount; tries++)
            {
                int index = _nextVoice;
                _nextVoice = (_nextVoice + 1) % VoiceCount;
                if (!_voicePaused[index]) return index;
            }

            int fallback = _nextVoice;
            _nextVoice = (_nextVoice + 1) % VoiceCount;
            _voicePaused[fallback] = false;
            return fallback;
        }

        private static bool _isUiSound(SoundId id)
            => id == SoundId.UiTap || id == SoundId.UiError || id == SoundId.UiSuccess;

        private AudioSource _newSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake  = false;
            source.spatialBlend = 0f;
            return source;
        }

        private AudioClip _loadClip(string folder, string file)
        {
            string path = folder + file;
            if (_clipCache.TryGetValue(path, out var cached)) return cached;

            var clip = Resources.Load<AudioClip>(path);
            _clipCache[path] = clip;

#if UNITY_EDITOR
            if (clip == null && _missingFiles.Add(path))
                Debug.Log($"[AudioManager] Sonido pendiente: falta Assets/Resources/{path} (.wav/.ogg/.mp3)");
#endif
            return clip;
        }
    }

    /// <summary>Referencia a un efecto lanzado con PlayStoppable, para cortarlo.</summary>
    public readonly struct SoundHandle
    {
        public static readonly SoundHandle None = default;

        public readonly int Voice;
        public readonly int Token;
        public bool IsValid => Token != 0;

        public SoundHandle(int voice, int token)
        {
            Voice = voice;
            Token = token;
        }
    }
}
