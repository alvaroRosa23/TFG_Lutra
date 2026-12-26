# Bugs y calidad

## Pendiente antes del build final

- Cambiar el nombre del producto en *Player Settings* (`productName` es `game`) a "Lutra"
- Eliminar `LutraBootstrapTest.cs` (en `Core/Utils/`)
- Borrar `Assets/_Recovery/0.unity` (copia de recuperación automática de Unity, 2 MB) y `Assets/Scenes/SampleScene.unity` (plantilla, ya desactivada en Build Settings)

## Primera prueba en Android (2026-12-26, arreglos sin probar en el móvil)

- **Pantalla azul con la barra inferior al arrancar.** `BottomNavBar.Start` se pintaba como si ya estuviera en `MainMenu`, y sin pantalla activa se veía el azul por defecto de la cámara. Ahora la barra está oculta en `Splash` y `GameManager` pone la cámara del verde del fondo de Login.
- **Login con `Failure` y `Unacceptable certificate: CN=WR2`.** No es de Firebase ni del código: el móvil tenía la fecha en agosto de 2022 y el certificado de Google es válido desde diciembre de 2023. Se arregla activando la fecha y hora automáticas; la app muestra ahora `auth.error.clock`.

## SQLite nativo en Android (2026-12-26, sin probar en el móvil)

El proyecto solo tenía `sqlite3.dll` (Windows): en Android la base de datos no se habría abierto. Se añadió `Native/Android/arm64-v8a/libsqlite3.so`, compilado del código oficial (amalgamation 3.55.0 de sqlite.org, SHA3-256 verificado) con el NDK r27c:

`clang --target=aarch64-linux-android25 -O2 -fPIC -shared -DNDEBUG -DSQLITE_THREADSAFE=1 -DSQLITE_ENABLE_FTS4 -DSQLITE_ENABLE_FTS5 -DSQLITE_ENABLE_RTREE -DSQLITE_ENABLE_COLUMN_METADATA -DSQLITE_TEMP_STORE=2 -DHAVE_USLEEP=1 -Wl,-soname,libsqlite3.so -Wl,-z,max-page-size=16384 -Wl,--build-id=sha1 -Wl,-s sqlite3.c -o libsqlite3.so -lm -ldl`

Solo ARM64 (la única arquitectura activada). `sqlite3.dll` ya no está marcada para Android ni iOS.

## Resuelto — Revisión de arquitectura (2026-12-26)

- **Un fallo de Firestore al entrar podía borrar el perfil.** `FirestoreManager.GetUserProfile` devolvía `null` también cuando fallaba la lectura; sin perfil local se abría el onboarding y al terminarlo se sobrescribían nombre, preferencias y monedas. Ahora lanza, y `SessionFlow` vuelve a Login con un aviso.
- **"Borrar datos" no borraba la nube.** Solo vaciaba el dispositivo y al momento se restauraba todo desde Firestore. Ahora borra ambos y vuelve al onboarding (ver `SettingsManager.DeleteAllData` en `SYSTEMS.md`).
- **"Breath Jump" en Estadísticas.** Las frases de respiración usaban el nombre antiguo; ahora "Lutra Voladora".
- **Informe: "de 8" emociones.** El PDF decía "X de 8" y "ln 8" aunque desde que existe Cansancio son 9 (el cálculo ya usaba 9). Ahora sale del enum.
- Mejoras internas sin cambios visibles: `SessionFlow`, `RewardSystem.GrantAsync`, `UIContainer.Clear`, navegación solo en `AppStateMachine`, `DataRepository` dividido por temas, 7 eventos sin suscriptores y 5 clases sin uso eliminados.

## Pendiente — Objetos de racha sin aviso (2026-12-26)

`SafeZoneController._unlockStreakItems` desbloquea los objetos de racha en silencio: no llama a `RewardSystem.GrantAsync`, así que no llega ninguna notificación. Decidir si debe avisar.

## Pendiente — Auditoría de documentación y privacidad (2026-10-09)

- ~~**Firebase Analytics instalado pero sin usar.**~~ **Resuelto (2026-10-09).** Se quitó el paquete (wrappers C#, librerías nativas de iOS/tvOS/escritorio, `firebase-analytics-unity` y su línea en `mainTemplate.gradle`). En Android, Auth y Firestore siguen declarando `com.google.firebase:firebase-analytics` como dependencia, así que la librería nativa entra en la build: se desactiva por completo con `firebase_analytics_collection_deactivated` (y sin identificador de publicidad) en `Assets/Plugins/Android/LutraPrivacy.androidlib/AndroidManifest.xml`, que Gradle combina con el manifiesto de la app. En iOS, Auth y Firestore no incluyen Analytics. Unity Analytics también está desactivado (`UnityConnectSettings`).
- ~~**Logs con datos personales en release.**~~ **Resuelto (2026-10-09).** `GameManager._configureLogging` (`RuntimeInitializeOnLoadMethod`, antes de cargar la escena) hace `Debug.unityLogger.logEnabled = Debug.isDebugBuild`: sin logs en las builds de release (había `Debug.Log` con email, nombre y UID, que en Android van a logcat). En el editor y en las Development Build se mantienen.
- ~~**Reglas de Firestore fuera del repositorio.**~~ **Resuelto (2026-10-09).** Copia en `firestore.rules` (raíz del repositorio). Comprobado en la consola: `notifications` y `scaleResponses` se sincronizan.
- ~~**Colores del diario duplicados.**~~ **Resuelto (2026-12-17).** Se quitó `DiaryView._getEmotionColor`: el icono del editor teñía la carita con el color de la emoción (salía verde mientras en la lista era amarilla). Ahora muestra la misma carita del ánimo del día que la tarjeta.

## Resuelto — Pruebas de uso (2026-12-14)

Fallos encontrados al probar la app tras los cambios de interfaz de diseño:

- **"Elige al menos una afición" no frenaba**: en `Main.unity` los 18 toggles de `Step3/HobbiesGrid` estaban a `isOn = 1`, y además `_hobbyTypes` seguía el orden del enum antiguo ("Ejercicio" se guardaba como `Football`, "Cine" como `Basketball`…). Por eso en el check-in salían Fútbol, Baloncesto, Tenis… Corregido: toggles a `isOn = 0`, `_hobbyTypes` en el orden de los toggles, `OnboardingProfileView.ResetAll()` al abrir y deportes antiguos agrupados en "Deporte" (`HobbyType.Canonical`, `MotiveTags.KeyForHobby`). Los perfiles de prueba creados antes conservan aficiones erróneas: volver a crearlos.
- **Cuenta "fantasma" al abandonar el registro**: la cuenta de Firebase se creaba y se quedaba aunque no se terminara el onboarding o no se aceptara el consentimiento (el email aparecía "en uso"). Ahora `RegistrationFlow.CancelAsync()` la borra (ver `SYSTEMS.md`).
- **Datos del usuario anterior en Login/Onboarding**: `LoginView.ClearAll()` y `OnboardingProfileView.ResetAll()` al entrar.
- **Scroll de minijuegos desplazado a la derecha al abrir la pantalla**: `MinigamesView.HideFilterDropdown` ponía `_scrollViewRect.offsetMax = (0, -160)` y borraba el margen derecho del diseño. Se quitó el filtro entero.
- **BreathJump: el fondo tapaba el juego**: `World` (RawImage) tenía alfa 0 y la cámara pintaba el cielo opaco. Ahora el cielo es transparente y la RawImage siempre opaca (`BreathJumpCameraRig`).
- **Texto y botón del WHO-5 solapados**: `PinnedNotificationPrefab` no controlaba la altura de sus hijos (`HorizontalLayoutGroup` → *Control Child Size Height* activado).
- **Papelera de notificaciones sin función**: `DeleteButton` del prefab no estaba conectado. Ahora borra sin confirmación (salvo el WHO-5).
- **El toggle "Vibración" no guardaba nada**: `SettingsView._onHapticsChanged` lanzaba el evento de apariencia. Ahora `OnHapticsSettingsChanged` → `UpdateHaptics`, y `Haptics.Vibrate()` lo respeta.

## Resuelto — Pruebas de uso (2026-12-15)

Todo editado sin abrir Unity (escenas y prefabs como YAML): **pendiente de comprobar en Unity**.

- **Beatmaker: la línea de reproducción no empezaba arriba**: `Sequencer/Playhead` tenía un margen de 98 px arriba (de cuando la primera fila llevaba la etiqueta "KICK 1"). Ahora ocupa todo el alto del `Sequencer`.
- **Post partida: al tocar una emoción se marcaba la de abajo**: `EmotionGrid` tenía celdas de 216 px de alto con espaciado vertical **negativo** (−111), así que la zona pulsable de cada botón tapaba la de la fila de abajo. Ahora celdas de 93 px (lo que mide la píldora), espaciado 11,7 y margen superior 62: mismo aspecto, cada botón solo responde donde se ve. **No usar espaciado negativo en rejillas de botones.**
- **StarFisher: el anzuelo y el sedal no salían de la punta de la caña**: el rect de `Rod` no tenía la proporción del sprite (con `preserveAspect` quedaba margen) y `RodTip` estaba arriba en el centro, no en la punta dibujada (arriba a la izquierda). Ahora el rect tiene la proporción del sprite, `RodTip` va anclado a la punta (0.012, 0.997) y el pivote de `Hook` está en la anilla (0.66, 0.82).
- **StarFisher: el HUD no se adaptaba a la resolución**: `HUD` era un `Transform` normal, no un `RectTransform`, y sus hijos se colocaban respecto al centro de la pantalla. Ahora es un `RectTransform` a pantalla completa y cada hijo va anclado a su borde (lanzamientos arriba, botón atrás arriba a la izquierda, aviso abajo).
- **StarFisher: el cuadro del aviso no crecía con el texto**: el `ContentSizeFitter` no tenía layout que medir. Ahora `StarFisherView.SetHint` dimensiona `_hintBubble` con el texto (salta de línea a partir de `_hintMaxWidth`) y lo oculta sin texto.
- **StarFisher: recuadro vacío en la rareza de la ficha**: la fuente no tiene el carácter `\u00A0` (espacio que no se corta) y lo pintaba como un recuadro. Los márgenes van ahora con `padding` de `<mark>` y `<space>`. **No usar `\u00A0` ni el signo "−" (U+2212) en textos con esta fuente.**
- **Zona Segura: objetos colocados invisibles**: solo se pintaba el `prefab` del objeto y ninguno lo tenía. Ahora se pinta su `previewSprite` (rediseño por tamaños, ver `FEATURES.md`). También había 12 objetos con el mismo `itemId` (`7`) y casi todos con la acción del telescopio: corregido.
- **Zona Segura: tienda desplazada a la izquierda y nombres largos encima del precio**: el `Content` tenía ancho fijo por `ContentSizeFitter`. Ahora ocupa todo el ancho con 2 columnas centradas; el nombre va en una línea con *auto size*.
- **Zona Segura: las pestañas perdían el color al tocar otra cosa**: solo usaban el color *Selected* del `Button`, que se pierde al cambiar la selección del EventSystem. `SafeZoneView._refreshTabs` pinta la elegida en *Normal* y *Selected*.
- **Zona Segura: fotos achatadas en la ventana de compra** (y en tienda e inventario): faltaba `preserveAspect`.

## Resuelto — Pruebas de uso (2026-12-17)

- **El check-in de "Hoy" desde el menú no cambiaba la gráfica.** Al editarlo, `EmotionCheckController` buscaba el registro con `GetTodayEmotion`, que devuelve el más reciente del día **de cualquier tipo**: si después del check-in del día había un registro "del momento", se editaba ese y el del día (el único que usan las estadísticas) no cambiaba. Ahora usa `DataRepository.GetTodayDayCheck()` (solo `IsMorningCheck`); `StreakManager.HasCheckedInToday` también, para que un registro del momento no cuente como check-in del día. Los registros del momento que se editaron así antes del arreglo no se pueden recuperar.

## Resuelto — Pruebas de uso (2026-12-19)

Escenas y prefabs editados como YAML o con los menús de montaje: **pendiente de comprobar en Unity**.

- **Tres colores distintos para "elegido"** (check-in, post-minijuego, WHO-5, exportación): cada vista tenía su `_selectedColor`. Ahora todas usan `SelectionStyle` (ver `SYSTEMS.md`); las caritas no se tiñen, la elegida crece y las demás se atenúan.
- **Minijuegos sin programar se podían abrir**: ahora su tarjeta muestra el candado (`bloqueado.png`), no abre el detalle y va después de los jugables (`MinigameDefinition.isAvailable`).
- **Panel de detalle del minijuego**: hueco vacío bajo "Cerrar" (alto fijo) → alto según contenido; "Tiempo Estimado: 3m"; tiempo y récord en dos líneas con margen (antes pegados al borde).
- **Post-minijuego: "Jugar otra vez" y "Volver" iguales a las emociones y luego achatados con el texto saliéndose**: botones más altos (fila de 254) y texto con *auto size* 28–46 y margen.
- **Tienda: los objetos de racha parecían comprables**: el botón ya dice "Bloqueado" y no responde hasta alcanzar la racha (`ShopItemView.Setup(..., locked)`).
- **Etiquetas de minijuegos sin tildes** (Energia, Respiracion, Logica, Contemplacion): se muestran con `MinigameTag.ToDisplayName()`. `MinigameType.ToDisplayName()` usa ahora los mismos nombres que las tarjetas (tests de `WeeklySummaryBuilder` y `StatsTextBuilder` actualizados, sin ejecutar).
- **Faltas de ortografía** en textos de la escena (¡Nuevo récord!, Récord, Día, ¿Cómo te sientes?, Título, ¿Vender este objeto?…), nombres de objetos (Tamagotchi) y descripciones y frases de varias estrellas. Sin cambiar: "Índica".
- **Libro de estrellas sin nombres ni título**: copiaba el color de texto oscuro de la ficha sobre una página oscura. Textos en claro y colores de rareza aclarados; el menú elige el color según la página.
- **Botón del libro encima de "Lanzamiento 1 de 5"**: bajado a (−130, −290) desde la esquina superior derecha.
- **Cielo del telescopio aplastado** (sin fondo, "Volver" en mitad de la pantalla, constelación sobre la habitación): el menú lo había creado dentro de `SafeZoneController` (100×100). Ahora se monta en `SafeZoneScreen` y `StarSkyView._fitToScreen` lo pone a pantalla completa al abrirse.

## Pendiente — Hitos de racha no entregan la decoración

Los hitos de racha (7/14/30 días) no entregan ninguna decoración: no existen ítems con esos ids. El usuario recibe las monedas del hito (20/50/100) pero nunca la decoración. Opciones: crear los `SafeZoneItem` y desbloquearlos con `DataRepository.UnlockItem` en el propio `StreakManager` (y añadir el ítem a su `RewardGrant`), o quitar la emisión. Mientras tanto, la notificación del hito solo menciona las monedas.

## Resuelto — Estadísticas (rediseño, fases 1, 5 y 6)

- Los placeholders restaurados contaban en las estadísticas → `GetUserEmotionsForPeriod` y exclusión en `ReportCalculator`.
- Emoción y minijuego en inglés → `ToDisplayName()`.
- Efecto de minijuegos sesgado a 0 (resta de índices con `EmotionAfter = EmotionBefore` por defecto) → `MoodBefore`/`MoodAfter` y `IsValidForMoodEffect`.
- Mapa de calor fijo en el mes actual → sigue el periodo.
- `GenerateWeeklyReport()` sin usar → eliminado; resumen semanal en el centro de notificaciones.

## Sistema SafeZone implementado

**Nuevos archivos:**
- `InventoryItem.cs` — reemplaza `UnlockedItem`; añade `IsPlaced` y `PlacementIndex` para posición en la habitación
- `PlacementType.cs` — enum: None, Furniture, Plant, WallArt, Decoration; asignable en cada `SafeZoneItem` SO
- `PlacementPoint.cs` — MonoBehaviour de escena (IDropHandler + IPointerClickHandler); gestiona el prefab colocado y resaltado en modo colocación
- `DraggableItem.cs` — drag-and-drop desde el inventario a PlacementPoints vía IBeginDragHandler/IDragHandler/IEndDragHandler
- `ShopItemView.cs` — tarjeta de tienda con preview, precio y botón de compra
- `InventoryItemView.cs` — tarjeta de inventario con botones "Colocar" y "Vender"

**Archivos modificados:**
- `SafeZoneItem.cs` — añadido campo `placementType`
- `InventoryItem` sustituye a `UnlockedItem` en `DatabaseManager`, `DataRepository` (nuevos métodos: `GetInventoryItems`, `SetItemPlacement`, `RemoveItem`)
- `SafeZoneController` — reescrito: compra con confirmación, colocación tap-to-place, venta al 50%, desbloqueo por racha automático, sincronización a Firestore
- `SafeZoneView` — reescrita: tabs Habitación/Tienda, barra de inventario, diálogo de compra, diálogo quitar/vender, PlacementPoints con modo resaltado
- `FirestoreManager` — añadidos `AddInventoryItem`, `RemoveInventoryItem`, `GetInventoryItemIds` (campo `inventoryItems` en documento de usuario)
- `StreakManager.RegisterCheckIn` — añade +5 monedas por check-in diario; +20/+50/+100 en hitos de 7/14/30 días
- `DiaryController.SaveEntry` — añade +5 monedas la primera vez que se escribe en el diario cada día (guarda en `Preferences["lastDiaryRewardDate"]`)
- `MinigameLoader` — añadido `_minigameDefinitions[]` (Inspector) y recompensa `Mathf.Max(3, estimatedTimeSeconds/30)` monedas al completar un minijuego
- `LoginController._navigateAfterAuth` — llama a `_restoreInventoryFromFirestore` tras restaurar el diario

## Bugs resueltos

- **Modo de daltonismo sin efecto visible** (2026-10-09): (1) el Canvas estaba en *Screen Space - Overlay*, que Unity dibuja después de URP, así que `ColorblindFeature` nunca llegaba a la UI → `CanvasCameraBinder` pasa todos los Canvas a *Screen Space - Camera* al arrancar y al cargar cada minijuego (siempre con la cámara de `Main`, que no se puede asignar desde el Inspector de otra escena; la cámara de BreathJump pinta en una RenderTexture que muestra su propio Canvas, así que no sirve para la UI); (2) además el shader aplicaba matrices de **simulación** del daltonismo, que no corrigen → daltonización con Machado et al. (2009) + redistribución del error (`docs/SYSTEMS.md`).
- **El color del tema emocional/cultural no se veía** (2026-10-09): `ThemeManager` teñía la imagen raíz de `MainMenuScreen`, tapada por completo por su hijo `background` (sprite opaco), y ninguna otra pantalla estaba conectada al tema. Ahora `ThemeManager` publica los colores (`EventBus.OnThemeColorsChanged`) y cada fondo que deba cambiar lleva un `ThemedGraphic`.
- **Audio ambiental cortado tras cada cambio de tema** (2026-10-09): `_audioSourceA` y `_audioSourceB` eran el mismo `AudioSource`; al final del crossfade se paraba el que "salía", que era también el que "entraba". `ThemeManager.Awake` crea el segundo si falta o está repetido.
- Login con contraseña incorrecta mostraba "Sesión expirada": con la protección contra enumeración de emails de Firebase (activa por defecto desde 2023), el servidor devuelve `INVALID_LOGIN_CREDENTIALS` sin indicar si falla el email o la contraseña (así un atacante no puede averiguar qué emails están registrados) y el SDK de Unity lo entrega como `AuthError.Failure`, que estaba traducido como sesión expirada. Ahora `AuthManager` muestra "Email o contraseña incorrectos" en ese caso y en `InvalidCredential`
- Token corrupto de Firebase al crear cuenta sin terminar onboarding
- Solapamiento de secciones en EmotionCheckScreen
- MoodButtons sin respuesta visual por Alpha 0
- Tags de emociones y motivos no visibles por prefab mal configurado
- BottomNavBar perdía suscripción al ocultarse con `SetActive(false)`
- Captura de variable en lambda en BottomNavBar (`AppState target`)
- `DateTime.UtcNow` en comparaciones de fecha causaba fallos de racha en zonas UTC+ (reemplazado por `DateTime.Today` / `DateTime.Now` en todo el proyecto; comprobado el 2026-10-09: no queda ningún `UtcNow`)
- `GetCurrentStreak()` podía no reconocer check-in del día actual en dispositivos con offset positivo
- `EmotionCheckController` creaba un segundo registro al re-abrir el check-in de día; ahora actualiza el existente con `UpdateEmotion`
- Tags de emoción permitían selección múltiple; ahora son radio buttons (seleccionar uno deselecciona los demás)
- Entradas del diario se perdían al cerrar sesión o cambiar de dispositivo; ahora se sincronizan a Firestore en `SaveDiaryEntry` y se restauran en `LoginController._restoreDiaryFromFirestore`
- SQLite no inicializaba en Unity Editor; resuelto configurando `sqlite3.dll` con CPU: x86_64, Editor + Standalone en el Inspector
- Paleta cultural ignorada en arranque en frío: `GameManager.StartApp` no llamaba a `SetActiveCulture`; solo lo hacía `LoginController`, por lo que sesiones restauradas automáticamente por Firebase usaban siempre colores por defecto
- Paleta cultural ignorada en primera sesión tras onboarding: `OnboardingProfileController._finishOnboarding` no llamaba a `SetActiveCulture` antes de navegar a `EmotionCheck`
- `EmotionColorEntry` era struct: `Color` se inicializa a `(0,0,0,0)` en structs, causando alpha 0 en los colores del override y haciendo transparente el `_backgroundImage`; resuelto cambiando a clase con `primaryColor = Color.white` y `backgroundColor = Color.black`
- `MinigamesView` — cards antiguas dejaban hueco al buscar y se solapaban al limpiar el buscador: `Destroy` diferido hacía que el LayoutGroup siguiera contando objetos "muertos"; resuelto con `SetActive(false)` antes de `Destroy` + `LayoutRebuilder.ForceRebuildLayoutImmediate` tras repoblar el contenedor
- `MinigamesView` — altura del dropdown de filtros fija (280px) no se adaptaba a su contenido real; reemplazado por corrutina que espera un frame y lee `_filterDropdownRect.rect.height` para ajustar el ScrollView dinámicamente
- `MinigamesView` — `Instantiate(prefab, container)` sin `worldPositionStays = false` causaba posicionamiento en coordenadas mundiales en lugar de locales; corregido en todos los `Instantiate` de cards y tags
- `DateTime.UtcNow` en constructores de modelos (`MinigameSession`, `UnlockedItem`, `UserProfile`, `EmotionCheckData`, `MinigameResult`) podía causar timestamps incorrectos en zonas UTC+; reemplazado por `DateTime.Now` en todos
- `DateTime.UtcNow` en `MinigameBase.StartGame()` y `CalculateDuration()` causaba duraciones de sesión incorrectas en zonas UTC+; corregido a `DateTime.Now`
- `DateTime.UtcNow` en `ChartsController._getDateRange()` excluía registros del día actual en zonas UTC+; corregido a `DateTime.Now`
- `Instantiate` sin `worldPositionStays = false` en `SafeZoneView`, `MascotCustomizer`, `DiaryView`, `ChartsView`, `EmotionCheckView`, `MinigameCard`, `MainMenuScreen` y `ThemeManager` causaba posicionamiento incorrecto de objetos instanciados; corregido en los 10 casos restantes del proyecto
- Limpieza de contenedores UI sin `SetActive(false)` antes de `Destroy` en `SafeZoneView` (room y shop), `DiaryView`, `ChartsView._clearContainer` y `MinigameCard._populateTags`; corregido con el patrón estándar del proyecto
- `ForceRebuildLayoutImmediate` faltaba tras repoblar en `DiaryView`, `SafeZoneView` (shop) y `MainMenuScreen` (barra de racha); añadido en los tres
- `MinigamesView` — tags del dropdown de filtros no respondían al pulsar: `ShowFilterDropdown` buscaba `GetComponent<Button>()` y si el prefab no lo tenía simplemente ignoraba el click; corregido con `GetComponent<Button>() ?? AddComponent<Button>()` para garantizar interactividad sin modificar el prefab
- `MinigamesController` — al aplicar filtro o búsqueda solo se actualizaba la sección "Todos", no "Recomendados"; corregido en `_onFilterChanged`, `_onSearchChanged` y `_onCurrentEmotionChanged` para que ambas secciones pasen por `_applyFilters`

## Bugs resueltos — SafeZone (sesiones de implementación)

- **No se podía interactuar con la Zona Segura** (2026-10-17): en el commit `1d827e8` (arte nuevo del refugio) `ButtonBackdrop` (`_popupBackdrop`, botón invisible a pantalla completa) quedó activo y se quedaba con todos los toques. `SafeZoneView` lo apaga en `Awake` y solo lo activa, justo bajo el popup, mientras el popup del inventario está abierto.
- **Botones Tienda/Habitación tapados con la tienda abierta** (2026-10-17): la cabecera pasó a 247 de alto pero `Panel_Shop` empieza a 120 del borde y se dibujaba después. La cabecera va ahora por encima de `Panel_Shop` en el orden de hermanos (lo corrige el menú de la habitación panorámica).
- **Barra de inventario fuera de pantalla con la habitación panorámica** (2026-10-17): estaba anclada al borde inferior del antiguo `Panel_Room` de 100×100. Ahora va anclada abajo, sobre la BottomNavBar, y es plegable para no tapar los puntos de abajo.

- **DraggableItem crash "Setup() no fue llamado"**: el prefab ya tenía `DraggableItem` en el editor; `AddComponent` añadía un segundo sin configurar y los eventos se disparaban en ambos. Resuelto con `GetComponent<DraggableItem>()` (sin `??`) y null-guards en los tres handlers de drag.
- **Unity fake-null con `??` operator**: `GetComponent<CanvasGroup>() ?? AddComponent<CanvasGroup>()` siempre ejecuta `AddComponent` porque el fake-null de Unity no es C# null. Corregido en `DraggableItem.Setup()`, `SafeZoneView._setInventoryContainerRaycasts()` y cualquier otro uso con el patrón `var x = Get...; if (x == null) x = Add...`.
- **MissingComponentException en `_setInventoryContainerRaycasts`**: mismo problema de fake-null. Corregido con null check explícito.
- **Pantalla azul (alpha=0) al volver al MainMenu**: `PlayExitAnimation()` dejaba el `CanvasGroup.alpha` en 0; `Show()` no lo reseteaba. Corregido en `UIScreen.Show()` añadiendo `if (_canvasGroup != null) _canvasGroup.alpha = 1f`.
- **PlacementPoint highlight siempre desactivado**: `_highlightImage.enabled = false` se llamaba en `SetOccupied` y al salir de modo colocación. Corregido: `enabled` es siempre `true`, solo cambia el color.
- **Popup de inventario aparecía lejos del ítem**: el cálculo de posición mezclaba espacios de coordenadas distintos. Eliminado el posicionamiento dinámico; el popup aparece en la posición fija asignada en el editor de Unity.
- **InventoryItemView sin botón serializado**: el campo `_selectButton` fue eliminado del prefab. Corregido implementando `IPointerClickHandler` directamente en el componente.
- **ExitPlacementMode en tab Tienda causaba pantalla negra**: la llamada añadía un `CanvasGroup` con alpha=0 por defecto. Eliminada la llamada a `ExitPlacementMode` del handler del tab de tienda.
- **HideAllDialogs en tab Tienda ocultaba el panel de tienda**: si algún campo de diálogo apuntaba al panel de tienda, `HideAllDialogs` lo ocultaba justo después de mostrarlo. Reemplazado por `HideInventoryItemPopup` únicamente en `_onShopTabClicked`.
- **Filtro de tienda ocultaba todos los ítems en primer uso**: `_shopShowingAccessories = false` (defecto) mostraba solo Decoración; si todos los ítems del usuario eran accesorios, la tienda aparecía vacía. Corregido con `bool? _activeShopFilter = null` (null = mostrar todos).
- **`ShowConfirmBuyDialog` sin información de monedas**: el diálogo de compra no mostraba el saldo actual ni el saldo resultante. Añadidos `_confirmBuyCurrentCoinsLabel` y `_confirmBuyAfterCoinsLabel`; el controller pasa `_cachedProfile.Coins` y `_cachedProfile.Coins - item.coinCost`.
- **Botón "Mover" eliminado**: el flujo de mover un ítem ya no existe. Para mover: guardar en inventario y volver a colocar. Eliminados `_moveButton`, `OnMoveConfirmed` y `_onMoveConfirmed` de View y Controller.

## Resuelto — Tab Tienda oculta todo (jerarquía Inspector)

**Síntoma**: al pulsar el tab de Tienda se ocultaba todo excepto la BottomNavBar.

**Causa**: `_shopPanel` era hijo de `_roomPanel`; `_roomPanel.SetActive(false)` desactivaba toda la jerarquía.

**Solución**: `Panel_Room` y `Panel_Shop` son **hermanos** (los dos hijos de `SafeZoneScreen`). Comprobado en `Main.unity` el 2026-10-09 y confirmado por el autor: el bug ya no aparece. Mantener esta jerarquía en el rediseño panorámico de la Zona Segura.

## Bugs resueltos — auditoría técnica (sesión 2)

- **Magic strings en `Notes`**: `"restored_from_firestore"` y `"restored_from_firestore_history"` reemplazados por `RecordSource` enum (`User`, `RestoredFirestore`, `RestoredFirestoreHistory`). El campo `Source` en `EmotionRecord` se migra automáticamente en bases de datos existentes (valor por defecto 0 = `User` correcto para todos los registros previos).
- **Comentarios `(UTC)` incorrectos**: `EmotionRecord.Timestamp`, `DataRepository.GetEmotionsForPeriod`, `GetTodayEmotion` y `UserProfile.CreationDate` decían "(UTC)" siendo todo hora local. Corregidos.
- **`SaveEmotion` con `Debug.Log` + StackTrace en producción**: eliminado el log de diagnóstico que imprimía el stack trace completo en cada guardado emocional.
- **`GetCurrentStreak` / `GetLongestStreak` / `GetAllEmotionDates` cargaban toda la tabla**: refactorizados para usar un helper `_getDistinctDates()` compartido. La optimización vía `SELECT DISTINCT date(Timestamp)` se descartó porque `sqlite-net-pcl` almacena `DateTime` como ticks enteros, incompatibles con la función `date()` de SQLite (devuelve NULL → crash en `ParseExact`). Se mantiene la carga en memoria con LINQ.
- **`AddCoins` no era atómica**: reemplazado el ciclo read-modify-write por `UPDATE UserProfiles SET Coins = Coins + ? WHERE Id = ...` atómico en SQL.
- **`SpendCoins` podía decrementar con saldo insuficiente en concurrencia**: el UPDATE ahora incluye `AND Coins >= ?` como condición, haciendo la operación más robusta.
- **`SafeAreaHandler.Update()` ejecutándose cada frame**: reemplazado por `OnRectTransformDimensionsChange()` que solo se llama al cambiar dimensiones de pantalla/orientación.
- **`EventBus` cancelaba suscriptores restantes si uno lanzaba excepción**: los métodos `Emit*` ahora iteran `GetInvocationList()` con try/catch individual por suscriptor.

## Auditoría de calidad completada — código limpio

- 0 instancias de `FindObjectOfType` / `Find`
- 0 `async void` peligrosos (todos convertidos a fire-and-forget wrappers)
- 0 listeners de botones sin limpiar en `OnDestroy`
- 0 `GetComponent` en bucles repetitivos (todos cacheados en `Awake`)
- 0 suscripciones `EventBus` sin desuscribir
- 0 `Instantiate` sin `worldPositionStays = false`
- 0 `DateTime.UtcNow` en todo el proyecto
- 0 limpieza de contenedores UI sin `SetActive(false)` + `ForceRebuildLayoutImmediate`
- 0 magic strings como metadatos técnicos (sustituidos por `RecordSource` enum)
- `Update()` solo donde es estrictamente necesario (`AppStateMachine`); `SafeAreaHandler` usa `OnRectTransformDimensionsChange`
- `FormatStreak` centralizado en `ChartsCalculator`
- Operaciones de monedas atómicas o condicionalmente atómicas en SQL
