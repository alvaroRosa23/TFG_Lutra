# Audio: efectos de sonido y música de minijuegos

Todo el código está listo: **para meter un sonido basta con dejar el archivo con el nombre exacto
en la carpeta indicada**. No hay que tocar código, escenas ni el Inspector. Si un archivo falta,
no suena nada y no da error (en el editor sale una vez en la consola: `Sonido pendiente: falta ...`).

| Tipo | Carpeta | Formato |
|---|---|---|
| Efectos | `Assets/Resources/Audio/SFX/` | `.wav` (recomendado), `.ogg` o `.mp3` |
| Música | `Assets/Resources/Audio/Music/` | `.ogg` o `.mp3` |

- El nombre va **sin extensión** en el código: `ui_tap.wav`, `ui_tap.ogg`… valen igual.
- No dejar dos archivos con el mismo nombre y distinta extensión.
- Volumen, variación de tono y separación mínima de cada sonido: `Core/Audio/SoundCatalog.cs`.
  Se pueden retocar ahí después de oírlos en el móvil.
- Todo respeta los deslizadores **Música** y **Efectos** de Ajustes (antes no hacían nada).

## Recomendaciones para crearlos

- **Efectos**: mono, 44.1 kHz, cortos (0,05–0,5 s para toques; hasta 1,5 s para celebraciones),
  sin silencio al principio (si no, se notan con retraso). Normalizar a unos −3 dB y que todos
  suenen a un volumen parecido; el ajuste fino se hace en `SoundCatalog`.
- **Sonido en bucle** (`sf_charge`): que el principio y el final empalmen sin clic.
- **Respiración de BreathJump** (`bj_inhale`, `bj_exhale`): no van en bucle. Hacen de guía del
  ritmo 4-6, así que la duración importa: **inspirar 4,0 s y espirar 6,0 s exactos**, empezando a
  sonar desde el primer instante (sin silencio delante) y con un final suave. Si el jugador
  suelta o vuelve a pulsar antes, se cortan con un fundido de 0,2 s. Valores en
  `BreathJumpTuning.inhaleSeconds` / `exhaleSeconds` (y en la escena `BreathJump.unity`): si
  cambian, hay que regrabar.
- **Música**: bucle que empalme bien (de 1 a 2 min), estéreo, a volumen moderado. Suena al 60 % de
  base (`SoundCatalog.MusicVolume`). En la importación de Unity conviene *Load Type = Streaming*.
- Estilo de la app: suave, cálido, nada estridente (es una app de bienestar). Los fallos
  (`fn_miss`, `bj_off_rhythm`, `sf_escape`) deben sonar amables, nunca a castigo.

## Lista de sonidos (42 efectos + 3 músicas)

Prioridad: **A** = imprescindible, **B** = recomendado, **C** = opcional (detalle extra).

### Interfaz (3)

| Archivo | Cuándo suena | Prioridad |
|---|---|---|
| `ui_tap` | Al pulsar cualquier botón, toggle, tarjeta o elemento pulsable de toda la app (automático, también en los minijuegos). No suena al arrastrar ni en botones desactivados | A |
| `ui_error` | Aviso de error (toast rojo), "no tienes monedas suficientes" en la tienda y los errores escritos de Login, Registro y Onboarding (contraseña incorrecta, campos vacíos, contraseñas que no coinciden…) | A |
| `ui_success` | Aviso de éxito (toast verde) y "Email de recuperación enviado" en Login | B |

> Para quitar el toque en un botón concreto: añadirle el componente `NoClickSound` (vale también
> en un contenedor para todos sus hijos).

### App (7)

| Archivo | Cuándo suena | Prioridad |
|---|---|---|
| `app_checkin_saved` | Se guarda el check-in emocional | A |
| `app_diary_saved` | Se guarda una entrada del diario | A |
| `app_streak_milestone` | Hito de racha (7, 14 y 30 días) | B |
| `app_who5_completed` | Se envía el cuestionario WHO-5 (pantalla de agradecimiento) | C |
| `app_minigame_completed` | Pantalla de resultado de un minijuego | A |
| `app_new_record` | Pantalla de resultado con nuevo récord (sustituye al anterior) | B |
| `app_coins` | Monedas ganadas en esa pantalla de resultado | B |

### Zona Segura (4)

| Archivo | Cuándo suena | Prioridad |
|---|---|---|
| `safezone_buy` | Compra confirmada | A |
| `safezone_place` | Objeto colocado en la habitación (tocando o arrastrando) | A |
| `safezone_store` | Objeto guardado en el inventario | B |
| `safezone_sell` | Objeto vendido | B |

### BreathJump (9)

| Archivo | Cuándo suena | Prioridad |
|---|---|---|
| `bj_inhale` | Al mantener pulsado (inspirar); se corta con un fundido al soltar. **Grabación de respiración real de 4 s** | A |
| `bj_exhale` | Al soltar y saltar (espirar); sigue sonando al aterrizar y se corta con un fundido si se vuelve a inspirar antes. **Grabación de respiración real de 6 s** | A |
| `bj_jump` | Al soltar: la nutria salta | A |
| `bj_land` | Aterriza en una plataforma | A |
| `bj_fall` | Cae al agua (chapuzón suave) | A |
| `bj_perfect` | Respiración valorada como perfecta | B |
| `bj_good` | Respiración valorada como buena | B |
| `bj_off_rhythm` | Respiración fuera de ritmo | C |
| `bj_goal` | Llega a la meta | A |

### FruitNinja (7)

| Archivo | Cuándo suena | Prioridad |
|---|---|---|
| `fn_slice` | Corta una pompa (con variación de tono automática) | A |
| `fn_launch` | Sale una pompa (muy suave, de fondo) | C |
| `fn_combo` | Combo de 3 (una vez por combo) | B |
| `fn_big_combo` | Combo grande con zoom y congelado | B |
| `fn_special` | Pompa especial (ráfaga, lluvia, laterales, cámara lenta) | B |
| `fn_miss` | Una pompa cae sin cortar | B |
| `fn_time_up` | "¡Tiempo!" | A |

### StarFisher (12)

| Archivo | Cuándo suena | Prioridad |
|---|---|---|
| `sf_charge` | Barra de fuerza cargando (**en bucle**; se corta al soltar) | B |
| `sf_cast` | Lanzamiento | A |
| `sf_perfect_cast` | Lanzamiento perfecto (suena a la vez que `sf_cast`) | B |
| `sf_hook_land` | El anzuelo llega a su sitio y empieza la espera | C |
| `sf_bite` | ¡Ha picado! (aviso claro: el jugador tiene que reaccionar) | A |
| `sf_reel_tap` | Cada toque al recoger (con variación de tono) | A |
| `sf_tier_up` | La estrella sube de rareza mientras se recoge | B |
| `sf_caught` | Estrella pescada (destello blanco) | A |
| `sf_new_star` | Ficha de una estrella nueva para la colección | B |
| `sf_release` | La estrella sube al soltarla | B |
| `sf_escape` | La estrella se escapa | A |
| `sf_finish` | Fin de la partida | B |

Resumen: 20 de prioridad A, 18 de B y 4 de C.

### Música de gameplay (3)

| Archivo | Minijuego | Idea |
|---|---|---|
| `music_breathjump` | BreathJump | Muy tranquila, ritmo lento (que acompañe el 4-6 de la respiración, sin marcar un pulso que compita con él) |
| `music_fruitninja` | FruitNinja | Más animada al principio; la partida pasa de Descarga a Calma, así que mejor algo de energía media |
| `music_starfisher` | StarFisher | Espacial, ambiental, onírica |

Beatmaker no lleva música: la hace el usuario.

## Cómo funciona

- `Core/Audio/AudioManager.cs`: servicio que se crea solo (`GameManager` lo crea al arrancar y,
  si se prueba una escena de minijuego suelta, se crea al primer sonido). Pool de 12 voces para
  efectos y una fuente para la música.
  - `AudioManager.Play(SoundId.X)`: efecto suelto.
  - `AudioManager.PlayStoppable(SoundId.X, loop)` → `SoundHandle`; `AudioManager.Stop(handle)`.
  - `AudioManager.PlayMusic(MusicId.X)` / `StopMusic()` / `SetMusicPaused(bool)`.
- `Core/Audio/SoundId.cs`: enums `SoundId` y `MusicId` (los nuevos, al final).
- `Core/Audio/SoundCatalog.cs`: archivo, volumen, variación de tono y separación mínima de cada uno.
- **Música de minijuegos**: `MinigameBase.GameplayMusic` (override en cada minijuego). Empieza en
  `StartGame`, baja al 35 % en pausa (diálogo de salir, libro de estrellas), vuelve al reanudar y
  se para con fundido en `EndGame`. Mientras suena, el audio ambiental del tema (`ThemeManager`)
  se funde a 0 y vuelve al salir (`AudioManager.AmbientScale`).
- **Toque automático**: al pulsar se busca por raycast de la UI el elemento que recibiría el clic
  (`IPointerClickHandler`); al soltar (si el dedo apenas se ha movido) se decide en `LateUpdate`,
  después del clic del botón. **No suena si ese clic ya suena a otra cosa**, para que no se solapen:
  - si en ese frame ha sonado cualquier otro efecto (p. ej. un error de validación), o
  - si el clic llama a `AudioManager.SuppressClickSound()` antes de su primer `await`. Lo hacen las
    acciones que suenan al terminar: comprar, colocar, guardar y vender en la Zona Segura, guardar
    el diario, confirmar el check-in y enviar el WHO-5. **Acción nueva con sonido propio → llamarlo**
    (y asegurarse de que todos sus finales suenan: éxito o `ui_error`).
- **Pausa de minijuegos**: `MinigameBase.PauseGame` congela los efectos que suenan
  (`AudioManager.PauseSfx`) y `ResumeGame` los continúa donde iban (`ResumeSfx`); si la partida
  termina en pausa se descartan. Los de interfaz no se congelan. La inspiración de BreathJump sí se
  corta (al pausar se anula y hay que volver a pulsar); la espiración sigue al reanudar. Usa el Input System
  (`LutraCore.asmdef` referencia `Unity.InputSystem`).
- **Eventos de la app** escuchados por `AudioManager` en el `EventBus`: `OnEmotionRegistered`
  (check-in), `OnDiaryEntrySaved`, `OnRewardGranted` con `RewardSource.StreakMilestone`.
  El resto se llama desde su controlador (`ToastNotification`, `SafeZoneController`,
  `Who5Controller`, `PostMinigameScreen`, el `ShowError` de `LoginView` / `RegisterView` / `OnboardingProfileView` y los tres minijuegos).
- Beatmaker sigue con su propio motor (`BeatmakerAudioEngine`), pero sus golpes, el metrónomo y los loops se multiplican por el ajuste "Efectos" (`AudioManager.SfxVolume`); un cambio en Ajustes se nota al momento (los golpes al programarse, los loops cada frame).

## Añadir un sonido nuevo

1. Valor nuevo **al final** de `SoundId`.
2. Línea en `SoundCatalog._sounds` con el nombre de archivo.
3. `AudioManager.Play(SoundId.Nuevo)` donde toque.
4. Añadirlo a la tabla de este documento.
