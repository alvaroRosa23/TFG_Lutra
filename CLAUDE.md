# CLAUDE.md

Guía para Claude Code en este repositorio.

> Documentación detallada en `docs/`:
> - `docs/SYSTEMS.md` — sistemas, EventBus, Firebase, UI components, prefabs
> - `docs/FEATURES.md` — features Auth, EmotionCheck, Diary, Minigames, Charts, Settings
> - `docs/DATA_MODELS.md` — modelos SQLite, enumeraciones, ScriptableObjects
> - `docs/MINIGAMES.md` — infraestructura base y minijuegos pendientes
> - `docs/STARFISHER.md` — minijuego StarFisher, colección de estrellas y telescopio
> - `docs/BUGS.md` — bugs resueltos, pendientes de build y auditoría de calidad
> - `docs/METRICS.md` — catálogo de datos y métricas: qué se registra, fórmulas, base científica, bibliografía
> - `docs/PROFESSIONAL_REPORT.md` — pantalla de Estadísticas, WHO-5, informe exportable para profesionales, seguridad (edad, consentimiento, protocolo de apoyo)
> - `docs/NOTIFICATION_CENTER.md` — centro de notificaciones (recompensas, WHO-5 anclado)
> - `docs/LOCALIZATION.md` — textos en español e inglés: tabla, `Loc`, `LocalizedText`, fases
> - `docs/AUDIO.md` — efectos de sonido y música de minijuegos: lista de archivos, cuándo suena cada uno
> - `docs/ROADMAP.md` — fases de implementación pendientes y registro de decisiones

---

## Proyecto

**Lutra** — aplicación móvil de bienestar emocional. Unity 6000.4.1f1, URP 2D, targets Android e iOS.

## Entorno de desarrollo

- **Unity**: 6000.4.1f1 (gestionar con Unity Hub)
- **IDE**: Visual Studio 2022 Community o JetBrains Rider
- **Abrir proyecto**: Unity Hub → Add → seleccionar esta carpeta
- **Build**: File > Build Settings → Android o iOS → Build (perfiles en `Assets/Settings/Build Profiles/`)
- **Tests**: Window > General > Test Runner → EditMode (ensamblado `Lutra.Tests.EditMode` en `Assets/_Project/Tests/EditMode/`, para clases puras sin Unity)

## Arquitectura central

### Patrones
- **MVC** por feature: cada carpeta en `Features/` tiene su Model, View y Controller
- **Service Locator**: punto de acceso global a servicios (no Singleton directo)
- **BaseService**: clase abstracta base de todos los servicios MonoBehaviour; se auto-registra y desregistra en `ServiceLocator`
- **ScriptableObjects** como datos de configuración y como canales de eventos
- **UIScreen**: clase base abstracta para todas las pantallas; `OnScreenFocused` / `OnScreenUnfocused` son los puntos de entrada de cada pantalla

### Sistemas clave

| Sistema | Responsabilidad |
|---|---|
| `AppStateMachine` | Estados globales; `TransitionTo(AppState)` es el único punto de navegación |
| `EventBus` | Comunicación desacoplada; suscribir en `OnEnable`, desuscribir en `OnDisable` |
| `DataRepository` | Capa de persistencia sobre SQLite; todas las operaciones son `async/await` |
| `AuthManager` | Firebase Authentication: registro, login, logout, recuperación |
| `FirestoreManager` | Persistencia remota; SQLite es la fuente local |
| `CloudSync` | Sincronización SQLite ↔ Firestore: subidas automáticas desde `DataRepository` y `SyncAllAsync` al iniciar sesión/abrir la app |
| `ThemeManager` | `ApplyTheme(emotion, animate=true)`; `SetActiveCulture(CultureType)`; publica los colores con `EventBus.OnThemeColorsChanged` — los fondos que cambian de color llevan `ThemedGraphic` |
| `MascotController` | Búho animado con `Animator` (no está en la escena). La nutria del menú es `OtterIdle` con `SpriteFrameAnimator` (41 fotogramas) |
| `MinigameLoader` | Carga y descarga minijuegos con Additive Scene Loading |
| `StreakManager` | `RegisterCheckIn`, `GetCurrentStreak`, `HasCheckedInToday`; hitos 7/14/30 días |
| `RewardSystem` | `GrantAsync(RewardGrant)`: única forma de dar una recompensa (suma las monedas y emite `OnRewardGranted`). También evalúa las `RewardDefinition` tras cada check-in (lista vacía por ahora) |
| `SessionFlow` | `EnterAsync(alwaysWaitForSync)`: entrada con sesión iniciada (perfil, restauración, sincronización, pantalla inicial), común al arranque y al login. Devuelve `false` si no se pudo leer Firestore: nunca abrir el onboarding en ese caso, sobrescribiría el perfil |
| `SettingsManager` | Preferencias de usuario; escribe `ColorblindFeature.CurrentMode`. Los ajustes de cada usuario van en `UserProfile.Preferences["appSettings"]` (se sincronizan con Firestore); en Login/Registro/Onboarding se usan los por defecto, sin filtro |
| `ColorblindFeature` | URP ScriptableRendererFeature (daltonización: Machado 2009 + redistribución del error); propiedad estática `CurrentMode`; shader `Assets/Shaders/Colorblind.shader`. **Solo llega a Canvas en Screen Space - Camera** |
| `NotificationManager` | Push del sistema operativo: recordatorio diario y aviso de racha en peligro |
| `NotificationCenter` | Bandeja dentro de la app: recompensas, resumen semanal, avisos anclados (WHO-5). La crea `GameManager` por código |
| `ConsentGate` | Consentimiento de datos de salud; `ContinueTo(destino)` tras arranque/login/onboarding |
| `SupportProtocol` | Aviso de apoyo (024/112) tras 3 días de ánimo ≤ 2 o WHO-5 ≤ 28; máx. 1 cada 7 días |
| `ReportCalculator` | Todas las métricas de seguimiento (clase pura con tests); `ReportDataLoader.LoadAsync(from, to)` |
| `Who5Scheduler` | Disponibilidad del WHO-5 (línea base y cada 14 días) → notificación anclada |
| `StreakWarningChecker` | Programa aviso si racha ≥ 3 días sin check-in |
| `RegistrationFlow` | Registro a medias: `IsPending`, `Complete()` al aceptar el consentimiento, `CancelAsync()` al abandonarlo (borra la cuenta recién creada) |
| `Haptics` | `Vibrate()`: única forma de vibrar; respeta el ajuste "Vibración" |
| `AudioManager` | `Play(SoundId)`, `PlayStoppable`/`Stop`, `PlayMusic(MusicId)`: única forma de sonar algo; respeta "Música"/"Efectos". Clips por nombre en `Resources/Audio/SFX` y `Music` (`SoundCatalog`); toque de UI automático (`NoClickSound` para quitarlo). Se crea solo |
| `Loc` | `T("clave", ("dato", valor))`, `Plural`, `Culture`: textos en el idioma actual desde `Resources/Localization/Strings.csv`; los fijos de las escenas llevan `LocalizedText`. Migración por fases en `docs/LOCALIZATION.md` |
| `ScreenManager` | Lista de pantallas (`_screens`): las registra en `AppStateMachine` al arrancar. No navega |

### Estados de la aplicación (AppState)

```
Splash, Login, Register, OnboardingProfile, EmotionCheck,
MainMenu, Diary, SafeZone, Minigames, MinigameActive, Charts, Settings, Notifications, Who5, Consent
```
Los estados nuevos se añaden siempre **al final** del enum (sus valores se serializan).

### Flujo de navegación principal

```
Login correcto
  ├── Sin perfil local → Firestore → sin perfil → OnboardingProfile
  ├── Sin perfil local → Firestore → perfil restaurado → CloudSync.SyncAllAsync → ver check-in
  └── Con perfil → CloudSync.SyncAllAsync (todos los datos)
        ├── Check-in hecho hoy → MainMenu
        └── Sin check-in hoy → EmotionCheck

Registro correcto → OnboardingProfile → Consent → EmotionCheck → MainMenu
  └── Atrás en el primer paso del onboarding o "No acepto" → RegistrationFlow.CancelAsync → Login
      (la cuenta recién creada se borra para que el email quede libre)

Tras el arranque, el login y el onboarding se navega con ConsentGate.ContinueTo(destino):
si el perfil no tiene el consentimiento de datos de salud vigente, pasa antes por Consent.
```

### Emociones (9)

`Anxiety=0, Overwhelm=1, Frustration=2, Sadness=3, Nostalgia=4, Calm=5, Energy=6, Joy=7, Tiredness=8`

Las 8 primeras van por valencia; `Tiredness` (Cansancio) se añadió al final porque los valores se guardan como número. Emoción nueva = valor al final + `emotion.*` y `postgame.message.*` (1 y 2) en la tabla de textos + `EmotionCircumplex` + `EmotionTheme` (en las listas de `ThemeManager` y `ChartsView`) + entrada en las 5 `CultureOverride_*` + `EmotionMinigameMap`. Las listas de botones se generan solas.

Cada emoción tiene un `EmotionTheme` ScriptableObject en `Core/Data/ScriptableObjects/`.

## Estructura de carpetas

```
Assets/
├── _Project/
│   ├── Core/
│   │   ├── Architecture/  (GameManager, AppStateMachine, ServiceLocator, BaseService, IService, IAppState)
│   │   ├── Data/
│   │   │   ├── Models/    (EmotionRecord, DiaryEntry, MinigameSession, UserProfile, enums...)
│   │   │   ├── Persistence/ (DatabaseManager, DataRepository: clase parcial, un archivo por tema)
│   │   │   └── ScriptableObjects/ (EmotionTheme, CultureColorOverride, MinigameDefinition, EmotionMinigameMap,
│   │   │                          SliceableDefinition; FruitNinja/ = pompas, Minigames/ = definiciones)
│   │   ├── Audio/         (AudioManager, SoundId, SoundCatalog, NoClickSound)
│   │   ├── Events/        (EventBus)
│   │   ├── Localization/  (Loc, Localizer, LocalizationTable, Languages)
│   │   ├── Systems/       (AuthManager, FirestoreManager, CloudSync, RewardSystem, StreakManager,
│   │   │                   NotificationManager, NotificationCenter, SettingsManager, StreakWarningChecker,
│   │   │                   SessionFlow, ConsentGate, RegistrationFlow, Haptics, SupportProtocol,
│   │   │                   Who5Scheduler, Who5Questionnaire, WeeklySummaryBuilder)
│   │   └── Utils/         (LutraBootstrapTest — eliminar antes del build)
│   ├── Features/
│   │   ├── Auth/          (Login, Register, OnboardingProfile)
│   │   ├── EmotionCheck/
│   │   ├── Diary/
│   │   ├── SafeZone/
│   │   ├── Minigames/
│   │   ├── Charts/
│   │   ├── Settings/
│   │   ├── Notifications/ (centro de notificaciones)
│   │   ├── Who5/          (cuestionario de bienestar WHO-5)
│   │   ├── Consent/       (consentimiento de datos de salud)
│   │   ├── StarCollection/ (libro de colección, telescopio y constelación Lutra)
│   │   └── MainMenu/      (MascotController, sin uso en la escena)
│   ├── Minigames/         (IMinigame, MinigameBase, MinigameLoader, MinigameResult)
│   └── UI/
│       ├── Screens/       (UIScreen, ScreenManager, MainMenuScreen, ChartsScreen)
│       ├── Components/    (BottomNavBar, SafeAreaHandler, ToastNotification, StreakIconPrefabSetup,
│       │                   PasswordVisibilityToggle, SpriteFrameAnimator, UIContainer...)
│       └── Theme/         (ThemeManager)
├── Plugins/SQLite/
└── Scenes/Main.unity      (escena principal; cada minijuego es una escena aditiva)
```

## Dependencias

| Paquete | Uso |
|---|---|
| `sqlite-net-pcl` (Plugins/SQLite/) | ORM SQLite local |
| `com.unity.nuget.newtonsoft-json` | JSON en UserProfile y EmotionRecord |
| `TextMeshPro` | Todos los textos de la UI |
| Firebase Auth + Firestore | SDK instalado via `.unitypackage`. **Analytics no se usa**: su paquete se quitó, y la librería nativa que Auth/Firestore arrastran en Android está desactivada en `Assets/Plugins/Android/LutraPrivacy.androidlib` |
| URP 2D | Pipeline de renderizado |
| `com.yasirkula.nativeshare` (git, MIT) | Menú nativo de compartir para el informe y la exportación de datos (`FileSharer`; define `NATIVE_SHARE` vía *version define* de `LutraCore.asmdef`). Requiere Git instalado |

- `LutraCore.asmdef` referencias: `SQLiteNet`, `Unity.TextMeshPro`
- `SQLite.asmdef` con `allowUnsafeCode: true`
- `sqlite3.dll` nativo en `Assets/Plugins/SQLite/Native/Windows/x86_64/`
- `libsqlite3.so` (Android ARM64, SQLite 3.55.0) en `Assets/Plugins/SQLite/Native/Android/arm64-v8a/`; cómo se compiló, en `docs/BUGS.md`

## Convenciones de código

- **Idioma**: código en inglés, comentarios y logs en español
- **Clases**: `PascalCase`; métodos privados: prefijo `_` — `_miMetodo()`
- **Namespaces**: `Lutra.Core.*`, `Lutra.Features.*`, `Lutra.UI.*`, `Lutra.Minigames`
- **Servicios con patrón lazy**:
  ```csharp
  private DataRepository _repo;
  private DataRepository Repo => _repo ??= ServiceLocator.Get<DataRepository>();
  ```
- **Referencias**: cachear en `Awake()`, nunca `Find()` en `Update()`
- **BD**: todas las operaciones de `DataRepository` son `async/await`
- **Eventos**: suscribir en `OnEnable`, desuscribir en `OnDisable`
- **`async void` PROHIBIDO** salvo lifecycle Unity. Patrón obligatorio:
  ```csharp
  private void _onAlgo() => _ = _safeAlgo();
  private async Task _safeAlgo()
  {
      try { await HacerAlgo(); }
      catch (Exception ex) { Debug.LogError($"[Clase] {ex.Message}"); }
  }
  ```
- **DateTime**: `DateTime.Now` para timestamps, `DateTime.Today` para comparar fechas. **Prohibido `DateTime.UtcNow`**
- **`FormatStreak`**: usar siempre `ChartsCalculator.FormatStreak(int)`, nunca reimplementar
- **`FormatDuration`**: usar `ChartsCalculator.FormatDuration(int seconds)`
- **`RecordSource`**: usar el enum `RecordSource` para distinguir registros de usuario de placeholders Firestore. Nunca usar strings literales en el campo `Notes` como metadatos técnicos.
- **Textos visibles nuevos**: siempre en la tabla (`Loc.T`, los dos idiomas), nunca literales en el código. Estrellas, objetos y minijuegos: `Name`, `Description`… (tabla), nunca el campo `displayName` del asset. En la base de datos (títulos de `RewardGrant` y notificaciones), `StoredText.Of`, nunca `Loc.T`.
- **`AddCoins`**: UPDATE atómico en SQL; nunca hacer ciclo read-modify-write para sumar monedas.
- **Capas**: `Core` no depende de `Features`; lo que comparten varias features va en `Core`. Las features no llaman a `FirestoreManager`: suben con `CloudSync.Push*`.
- **`EventBus.Emit*`**: cada método itera `GetInvocationList()` con try/catch individual; una excepción en un suscriptor no cancela los demás.

### Patrón obligatorio para limpiar e instanciar en contenedores UI

```csharp
private void _populateContainer(Transform container, List<T> items)
{
    UIContainer.Clear(container);  // única forma de vaciar un contenedor (keep: hijo que se conserva)
    // ... Instantiate(prefab, container, false) por cada item ...
    if (container is RectTransform rt)
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        if (rt.parent is RectTransform parentRt)
            LayoutRebuilder.ForceRebuildLayoutImmediate(parentRt);
    }
}
```

### Canvas y fondos de pantalla

- Los Canvas se pasan solos a **Screen Space - Camera** en ejecución (`CanvasCameraBinder`: `GameManager` para `Main.unity`, `MinigameLoader` para cada minijuego; los minijuegos sin cámara usan la de `Main`). En *Overlay* la UI no pasa por URP y el filtro de daltonismo (`ColorblindFeature`) no le llega. Un minijuego nuevo no necesita configurar nada. Si necesita cámara propia para su mundo, que la pinte en una RenderTexture mostrada en su Canvas (como BreathJump): la UI siempre usa la cámara de `Main`.
- **Opción elegida**: un único color en toda la app, `SelectionStyle.Fill` (texto encima: `SelectionStyle.Text`). Pintar con `SelectionStyle.ApplyFill(fondo, elegido, colorNormal)`; los iconos con color propio (caritas de ánimo) usan `SelectionStyle.ApplyIcon` (no se tiñen: el elegido crece y los demás se atenúan). Nunca un `[SerializeField] Color _selectedColor` propio en una pantalla.
- Los fondos que deben cambiar con la emoción y la cultura llevan `ThemedGraphic` (capa teñible del arte o velo de color). Nunca asignar colores de tema a mano desde una pantalla.
- **Resoluciones**: los `CanvasScaler` escalan por el ancho (referencia 1080×1920, *Match* = 0), así que en un móvil más alargado solo crece el alto. Cada elemento se ancla al borde al que pertenece: cabecera y botones de arriba → arriba; botones y barras de abajo → abajo; formularios y diálogos → centro (todo el grupo con la misma ancla); listas → estiradas en vertical. Los fondos a pantalla completa (Image *Simple* estirada) llevan `CoverImage`, que recorta el arte en vez de deformarlo. Una cámara de mundo ortográfica conserva el ancho de referencia (ver `BreathJumpCameraRig`).

### Patrón para Instantiate en UI

```csharp
Instantiate(prefab, container, false);  // worldPositionStays = false — SIEMPRE
```

## Estado actual del proyecto

Todos los sistemas core y features están completados y sin errores de compilación.
Ver `docs/SYSTEMS.md` y `docs/FEATURES.md` para detalles de cada archivo.

**Pendiente antes del build final** (ver `docs/BUGS.md`):
- Eliminar `LutraBootstrapTest.cs`
- Borrar `Assets/_Recovery/0.unity` (copia de recuperación de Unity) y `Assets/Scenes/SampleScene.unity` (ya desactivada en Build Settings)

`ColorblindFeature` ya está añadido al `Renderer2D.asset` con el shader `Lutra/Colorblind`.

**Minijuegos**: Beatmaker, BreathJump, FruitNinja y StarFisher implementados, con escenas montadas y jugables. El arte de diseño ya está en fondos, iconos y carátulas (tarjetas y panel de detalle) y en las pompas de FruitNinja; quedan elementos provisionales y audio en BreathJump y StarFisher. StarFisher: libro de colección, telescopio (dibujado en el fondo de la habitación, zona táctil `TelescopeHotspot`) y constelación Lutra (la cara de la nutria, una estrella por punto y cada parte con una rareza; `LutraConstellation`) hechos en código; se montan con los menús *Lutra > StarFisher > Montar libro de colección* y *Lutra > Zona Segura > Montar telescopio y constelación* (ver `docs/STARFISHER.md`). 4 por implementar, con `isAvailable = 0`: su tarjeta sale con candado, no se abre y va al final (ver `docs/MINIGAMES.md` y `docs/STARFISHER.md`).

**Estadísticas, informe profesional y centro de notificaciones** (fases 1-7 completas en código, con tests, y montadas en Unity; falta la comprobación de edad ≥ 18): usuarios ≥ 18 años; un profesional usa Lutra con sus pacientes y el paciente exporta el informe (PDF + CSV). Antes de tocar `Features/Charts`, minijuegos (ánimo antes/después), recompensas o el diario, leer `docs/METRICS.md` y el registro de decisiones de `docs/ROADMAP.md`. Puntos clave:
- Las estadísticas excluyen siempre los registros con `Source != RecordSource.User`
- `IntensityLevel` es una copia de `MoodLevel`: no usarlo en métricas
- Toda recompensa nueva se entrega con `RewardSystem.GrantAsync` (monedas + centro de notificaciones), nunca con `AddCoins` y `EmitRewardGranted` sueltos
- `NotificationCenter` (bandeja dentro de la app) ≠ `NotificationManager` (push del sistema operativo)
- Las métricas se calculan **solo** en `ReportCalculator` (no reimplementarlas en las vistas); los textos para el usuario en `StatsTextBuilder`; el efecto de minijuegos usa `MinigameSession.IsValidForMoodEffect()`
- Compartir archivos siempre con `FileSharer.Share` (NativeShare en el móvil, carpeta en el editor)
- Navegar a MainMenu / EmotionCheck tras login, arranque u onboarding con `ConsentGate.ContinueTo`, nunca con `TransitionTo` directo
- Descartado hasta nuevo aviso: Affect Grid y sueño en el check-in. Pendiente: comprobación de edad ≥ 18
- Vibrar siempre con `Haptics.Vibrate()` (respeta el ajuste "Vibración"), nunca con `Handheld.Vibrate`
- Sonar siempre con `AudioManager` (nunca `AudioSource` sueltos fuera de Beatmaker); sonido nuevo = valor al final de `SoundId` + línea en `SoundCatalog` + fila en `docs/AUDIO.md`. Música de un minijuego: override de `MinigameBase.GameplayMusic`. Una acción con sonido propio llama a `AudioManager.SuppressClickSound()` en el clic (antes del primer `await`) para que no se solape con el toque
- Registro: la cuenta de Firebase se crea en Registro pero el registro termina al aceptar el consentimiento; abandonarlo pasa por `RegistrationFlow.CancelAsync()` (borra la cuenta recién creada)
- Sin modo oscuro, sin filtro de minijuegos; fotos del check-in y accesorios de la mascota = "Próximamente"

**Firestore**: todo lo que consigue el usuario debe sincronizarse para restaurarse en otro dispositivo. Las features **no** suben nada a mano: cada escritura de `DataRepository` llama a `CloudSync.Push*` y `CloudSync.SyncAllAsync` reconcilia al iniciar sesión y al abrir la app. Al añadir datos nuevos: id estable (`RemoteId` GUID), `Save`/`Get` en `FirestoreManager`, `Push*` en la escritura de `DataRepository` y un paso en `CloudSync._syncAll`. Las escrituras que vienen de Firestore usan `sync: false`. Las subcolecciones nuevas de `users/{uid}` ya están cubiertas por las reglas (`firestore.rules`); una colección fuera de `users` necesitaría una regla nueva (en la consola y en ese archivo).

---

## SafeZone — detalles de implementación

### Archivos principales

| Archivo | Rol |
|---|---|
| `SafeZoneView.cs` | Vista MVC; todos los campos UI son `[SerializeField]`; no contiene lógica de negocio |
| `SafeZoneController.cs` | Controlador; se suscribe a eventos de la vista en `OnEnable`/`OnDisable` |
| `PlacementPoint.cs` | Hueco de la habitación (`slotSize`), con el pivote abajo en el centro: ahí se apoya la base del objeto, que se pinta con su `previewSprite` (o su `prefab` si tiene). `IDropHandler` + `IPointerClickHandler` |
| `DraggableItem.cs` | Drag & drop de ítems del inventario; `IBeginDragHandler`, `IDragHandler`, `IEndDragHandler` |
| `InventoryItemView.cs` | Icono en la barra de inventario; implementa `IPointerClickHandler` directamente (sin Button serializado) |
| `ShopItemView.cs` | Ítem en la tienda; contiene el botón de compra |
| `SafeZoneRoom.cs` | Habitación panorámica en `Panel_Room`: `ScrollRect` horizontal → `Viewport` → `RoomContent` (tamaño del arte, 3240×1920, escalado al alto de pantalla) con `Background_1..3` y los `PlacementPoint`. Fondo día/noche por hora local (20:00–7:00), auto-scroll al arrastrar cerca de los bordes, `Reveal` del primer punto válido al pulsar "Colocar". Scroll *Clamped* (sin rebote: fuera del arte no hay nada). Inventario plegable: `_inventoryToggleButton` ("Objetos N" / "Cerrar") abre la barra, que se oculta (CanvasGroup, sin desactivarla) durante la colocación. Se monta con **Lutra > Zona Segura > Montar habitación panorámica** (`Editor/SafeZoneRoomBuilder.cs`) |
| `SafeZoneItem.cs` | ScriptableObject con: `itemId`, `displayName`, `previewSprite`, `prefab`, `coinCost`, `requiredStreakDays`, `category` (ItemCategory), `size` (ItemSize), `roomScale` (1 = tamaño del PNG en píxeles del fondo), `isUnlockedByDefault`. Assets `SafeZoneItem_<Nombre>` en `Core/Data/ScriptableObjects/SafeZoneItems/`, todos en `_allItems` de `SafeZoneController` |

### Enumeraciones relevantes

```csharp
enum ItemCategory    { Furniture, Plant, Decoration, WallItem, MascotAccessory }
enum ItemSize        { None, Small, Medium, Large, Wall }  // ItemSizeRules.Fits(objeto, hueco)
```

### Tamaños y huecos (mapa de diseño)

Normas (`ItemSizeRules.Fits`): **Pared** = solo cuadros/marcos · **Grande** = grandes, medianos y pequeños · **Mediano** = medianos y pequeños · **Pequeño** = solo pequeños. Los 18 huecos (`PlacementPoint0..17`, nombre con tamaño y sitio) salen del mapa P/B/M/S de diseño, pasado a píxeles del fondo (×1,294): 3 de pared, 5 grandes, 7 medianos y 3 pequeños. Los objetos: ver la tabla de `docs/FEATURES.md`.

### Flujo de compra

1. Usuario pulsa ítem en tienda → `OnBuyRequested(item)` → controller llama `ShowConfirmBuyDialog(item, currentCoins, coinsAfter)`
2. `ShowConfirmBuyDialog` rellena: nombre, precio, monedas actuales (`_confirmBuyCurrentCoinsLabel`), monedas restantes (`_confirmBuyAfterCoinsLabel`)
3. Confirmar → `_safeBuyConfirmed()` → `Repo.SpendCoins` → `RefreshView`

### Flujo de colocación (inventario → habitación)

1. Tap en ítem del inventario → popup flotante (Colocar / Vender) en posición fija del editor
2. "Colocar" → `OnPlaceRequested` → `EnterPlacementMode(item)`
3. Los huecos donde cabe muestran una **vista previa del objeto semitransparente** (opacidad ~0,45 que late); los demás no muestran nada
4. Tap en punto válido → `OnPlacementConfirmed(index)` → `Repo.SetItemPlacement`
5. Drag & drop alternativo: `DraggableItem` suelta sobre `PlacementPoint` → `OnDropReceived`

### Flujo contextMenu de ítem colocado (habitación)

- Tap en `PlacementPoint` ocupado → `OnRoomItemTapped(index)` → `ShowRoomItemOptions(item)`
- Panel_ItemContextMenu tiene: **Guardar** (`_removeButton`) y **Vender** (`_sellButton`)
- No existe botón "Mover" — para mover: guardar en inventario y volver a colocar
- "Vender" → `OnSellPreviewRequested` → `ShowSellConfirmDialog(item, coinCost/2)`

### Aspecto de PlacementPoint (sin cuadrados)

| Estado | Qué se ve | Recibe toques |
|---|---|---|
| Vacío | Nada | No |
| Ocupado | El sprite del objeto, con la base en el pivote | Sí (Guardar / Vender) |
| Colocando, cabe | El objeto que se coloca, semitransparente (`_previewAlpha`), donde quedaría | Sí |
| Colocando, no cabe u ocupado | Nada (el objeto colocado sigue visible) | No |

`_highlightImage` (hijo `HitArea`) es la zona táctil transparente que cubre el hueco: **nunca** se desactiva (`enabled` siempre `true`); solo cambia su `raycastTarget`.

### Filtro de tienda

Las pestañas (Tienda/Habitación y Decoración/Accesorios) mantienen su color de elegidas con `SafeZoneView._refreshTabs` (no con el color *Selected* del Button, que se pierde al tocar otra cosa).

`_activeShopFilter: bool?` — `null` = mostrar todos (defecto al abrir), `false` = solo Decoración, `true` = pestaña Accesorios, que solo muestra "PRÓXIMAMENTE" (`_shopComingSoonLabel`): los accesorios de la mascota no se venden aún y no aparecen en ninguna pestaña. Solo se filtra al pulsar explícitamente un tab de categoría.

### Pitfalls importantes (bugs ya resueltos)

**Unity fake-null con `??`**
`GetComponent<T>() ?? AddComponent<T>()` falla porque el fake-null de Unity no es C# null. Siempre usar:
```csharp
var cg = GetComponent<CanvasGroup>();
if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
```

**UIScreen.Show() debe resetear alpha**
Un `CanvasGroup` puede quedarse con `alpha` 0. `Show()` debe forzar `alpha = 1f` antes de marcar `IsVisible = true`.

**DraggableItem: null-guard obligatorio en todos los handlers**
Si `Setup()` no se llamó (prefab con componente duplicado), los handlers de drag deben hacer `return` en lugar de lanzar excepción:
```csharp
if (_rectTransform == null || _canvasGroup == null || _rootCanvas == null) return;
```

**ButtonBackdrop activo bloquea toda la Zona Segura**
`_popupBackdrop` es un botón invisible a pantalla completa (cierra el popup del inventario). Si queda activo en la escena tapa la habitación y nada responde. `SafeZoneView` lo apaga en `Awake` y solo lo enciende (justo debajo del popup) mientras el popup está abierto.

**PlacementPoints dentro de `RoomContent`**
Los puntos cuelgan de `RoomContent` para moverse con el fondo; sus coordenadas son píxeles del arte (trozo central: x de −540 a 540). Se pueden agrupar en un hijo `PlacementPoints` de `RoomContent` si es un RectTransform estirado (anclas 0–1, márgenes 0, escala 1) colocado después de `Telescope`. Nunca cambiar el `placementIndex` de un punto existente (se guarda en SQLite y Firestore); los nuevos van al final.

**Tab Tienda oculta todo (resuelto; mantener la jerarquía)**
Al pulsar el tab de Tienda, `_roomPanel.SetActive(false)` apagaba también `_shopPanel` cuando este era hijo de `_roomPanel`. Ya son hermanos en `Main.unity` y el bug no aparece; mantenerlo así. La jerarquía correcta es que sean **hermanos** (hijos del mismo padre), no padre/hijo:
```
SafeZoneScreen
├── Panel_Room    ← _roomPanel
└── Panel_Shop    ← _shopPanel
```
Si están anidados incorrectamente, `SetActive(false)` en el padre desactiva la jerarquía completa y el `SetActive(true)` posterior en el hijo no tiene efecto.
