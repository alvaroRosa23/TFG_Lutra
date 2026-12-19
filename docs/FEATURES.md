# Features — Documentación detallada

## Features/Auth

### LoginController + LoginScreen + LoginView
- Tras login correcto con perfil: llama a `ThemeManager.SetActiveCulture(profile.Culture)`, `CloudSync.SyncAllAsync` (todo: diario, emociones, partidas, estrellas, inventario, monedas, preferencias) → comprueba check-in → navega
- Perfil local de otra cuenta → `DeleteAllData` antes de restaurar
- `OpenLogin` → `LoginView.ClearAll()`: email y contraseña vacíos al entrar (nunca se ven los del último usuario) y contraseña oculta.
- Botón **Ver / Ocultar** dentro del campo de contraseña: `PasswordVisibilityToggle` (`UI/Components`), asignado en `LoginView._passwordToggle`.

### RegisterController + RegisterScreen + RegisterView
Registro Firebase → navega a OnboardingProfile. `OpenRegister` vacía los campos.
- **Registro a medias** (`RegistrationFlow`): la cuenta de Firebase se crea aquí, pero el registro termina al aceptar el consentimiento. Atrás en el primer paso del onboarding o "No acepto" en el consentimiento → `RegistrationFlow.CancelAsync()` borra la cuenta recién creada (datos locales, perfil de Firestore y usuario de Auth, reautenticando con las credenciales que `AuthManager` guarda solo en memoria) para que el email quede libre. Una cuenta sin perfil que llega por el login o al abrir la app solo cierra sesión (podría tener datos en Firestore que no se han podido leer).

### OnboardingProfileController + Screen + View
5 pasos: nombre/apellido, fecha de nacimiento, cultura, hobbies, resumen; guarda en SQLite y crea el perfil en Firestore con el saldo inicial (`SaveUserProfile(profile, includeCoins: true)`, sin esperar).
- `OpenOnboarding` → `OnboardingProfileView.ResetAll()`: campos vacíos, primera cultura marcada y **ninguna afición marcada** (en la escena estaban todas a `isOn`, por eso "elige al menos una" no frenaba).
- Aficiones: 18 toggles en `Step3/HobbiesGrid`, en el mismo orden que `_hobbyTypes` (Deporte = `Fitness`, Cine, Videojuegos, Lectura, Música, Pintura, Fotografía, Escritura, Cocina, Manualidades, Jardinería, Idiomas = `Languages`, Baile, Meditación, Viajes, Pasear = `Hiking`, Teatro, Voluntariado). Si se añade o reordena un toggle, actualizar `_hobbyTypes` en el Inspector.
- `_finishOnboarding`: llama a `ThemeManager.SetActiveCulture(profile.Culture)` tras guardar el perfil, antes de navegar a `EmotionCheck`

### OnboardingProfileData
DTO temporal entre pasos del onboarding.

---

## Features/EmotionCheck

### EmotionCheckScreen
- `PendingMode` — campo estático `EmotionCheckMode`; `MainMenuScreen` lo establece antes de navegar
- Guard `_hasInitialized` para evitar reinicializar si `OnScreenFocused` se llama dos veces
- Al desenfocarse (`OnScreenUnfocused`): resetea `_hasInitialized = false`

### EmotionCheckController
- `OpenDayCheck()` / `OpenMomentCheck()` — puntos de entrada diferenciados
- Tras guardar un check-in de Día: `SupportProtocol.CheckLowMoodStreak()` (protocolo de apoyo)
- `OnConfirmClicked`: si `IsMorningCheck=true` y existe registro de hoy → `UpdateEmotion`; si no → `RegisterCheckIn`; si `IsMorningCheck=false` → `SaveEmotion` sin tocar racha
- Marca el último check-in en Firestore (`SaveLastCheckIn`, sin esperar; el registro completo lo sube DataRepository) y emite `EmitEmotionRegistered` + `EmitCurrentEmotionChanged` (después de transición a MainMenu para que la pantalla ya esté suscrita)

### EmotionCheckView
Tags de emoción como radio buttons (seleccionar uno deselecciona los demás de ambos contenedores).
Por eso `SelectedEmotionTags` contiene solo la emoción elegida (repite `EmotionType`).
- Las 9 emociones se ven siempre en la misma cuadrícula (3×3) (sin "Ver más"). Cuadrículas de emociones y motivos: 3 columnas, celdas 265×100, espaciado 16 (`GridLayoutGroup` en la escena); texto del `EmotionTagPrefab` a 40.
- Motivos: `MotiveTags.ForProfile(hobbies)` → primero los fijos (`MotiveTags.Fixed`) y después las aficiones del perfil sin repetir (Deporte es fijo, así que la afición Deporte no se duplica) + "Otro" con texto libre.
- Foto: el botón queda desactivado con el texto "Próximamente" debajo (`PhotoSection/ComingSoonLabel`); las fotos no se implementan.

### EmotionTagButton
Tag seleccionable reutilizable.

### EmotionCheckData / EmotionRecommender
IService, ScriptableObject.

---

## Features/Diary

### DiaryScreen
Delega en `DiaryController.OpenDiary()` al enfocarse.

### DiaryController
- Muestra las entradas **mes a mes** (de la más reciente a la más antigua dentro del mes). Flechas anterior/siguiente y etiqueta "Abril 2026" entre ellas. El historial va del mes de creación de la cuenta (`UserProfile.CreationDate`, o el de la entrada más antigua si es anterior) al mes actual. Mes vacío: "No hubo entradas este mes". Puede haber varias entradas el mismo día.
- La búsqueda busca en todos los meses (con texto, la etiqueta muestra "Resultados" y las flechas se desactivan).
- Al abrir el diario se muestra el mes actual; tras guardar, el mes de la entrada guardada.
- Editor (nueva entrada o edición): oculta la barra inferior con `EventBus.EmitNavBarVisibilityRequested(false)`; al volver a la lista la muestra.
- Al guardar: `SaveDiaryEntry` en SQLite (DataRepository la sube sola a Firestore con su `RemoteId`). La recompensa diaria solo se da con entradas nuevas, no al editar.
- Borrar: diálogo de confirmación → `Repo.DeleteDiaryEntry` (SQLite + marcador de borrado en Firestore, que borra la entrada en los demás dispositivos al sincronizar).
- Servicio lazy: `DataRepository`

### DiaryView
`ShowMainView()` / `ShowEditorView(entry)` / `RefreshEntries(list, emptyMessage, moodFor)` / `SetMonthNavigation(label, canPrev, canNext)` / `ShowDeleteConfirm(entry)` / `HideDeleteConfirm()` / `ClearSearch()` / `GetTitle()` / `GetContent()`.
- Campos: `_previousMonthButton`, `_nextMonthButton`, `_monthLabel`, `_deleteConfirmPanel`, `_deleteConfirmLabel`, `_deleteConfirmButton`, `_deleteCancelButton`.
- `_moodSprites` (5): caritas de la lista, de muy mal a muy bien (`Sprites/UI/Diary_screen/very_bad_icon` … `very_good_icon`). `RefreshEntries(list, emptyMessage, moodFor)` recibe el ánimo (1-5) de cada día: `DiaryController` lo toma de `ReportCalculator.DailySeries` (check-in de Día del usuario, el mismo dato que Estadísticas).
- El icono del editor (`_emotionColorDot`) muestra la misma carita del ánimo del día (1-5, `_moodSprites`) que la tarjeta de la lista; sin check-in ese día no se muestra

### DiaryEntryCard
`SetupCard(entry, moodIcon)`; muestra título, fecha, preview (80 chars) y la **carita del ánimo de ese día** (`_emotionDot`; oculta si ese día no hubo check-in). La tarjeta **no** es pulsable: botones `_editButton` / `_deleteButton` a la izquierda de la carita → `OnEditClicked` / `OnDeleteClicked`.

### DiaryEntryPromptData
ScriptableObject con 10 prompts de escritura.

---

## Features/SafeZone

### SafeZoneScreen / Controller / View / Room / Item / PlacementPoint / DraggableItem / ShopItemView / InventoryItemView
Habitación 2D decorable con tienda, inventario y sistema de colocación.

**SafeZoneRoom** (en `Panel_Room`, 2026-10-17) — habitación panorámica deslizable.
- Jerarquía: `Panel_Room` (ScrollRect horizontal *Clamped* + SafeZoneRoom) → `Viewport` (RectMask2D) → `RoomContent` (3240×1920, tamaño del arte) → `Background_1..3` + `Telescope` (zona táctil, ver `STARFISHER.md` §9) + `PlacementPoint0..N`
- Los `PlacementPoint` se pueden agrupar en un hijo `PlacementPoints` de `RoomContent` (después de `Telescope`, para que los objetos queden por encima): **RectTransform estirado** (anclas 0–1, márgenes 0, pivote 0,5/0,5, escala 1) y sin `Image`. Nada depende del padre directo: `SafeZoneView` los tiene en `_placementPoints` y `SafeZoneRoom` trabaja en coordenadas de mundo. Al moverlos, comprobar que su posición no cambia; su `placementIndex` no se toca
- `RoomContent` se escala al alto del viewport (`LateUpdate`, también en el editor): el arte no se deforma y los puntos, en píxeles del arte, se quedan sobre el mismo sitio del dibujo. Trozos en X: −1620..−540, −540..540, 540..1620
- Fondo día/noche: sprites de `Assets/Sprites/Refugio_seguro/Dia|Noche`, noche de `_nightStartHour` (20) a `_nightEndHour` (7); se revisa al activar, al recuperar el foco y cada 30 s
- `CenterView()` (trozo central al abrir), `SetDragPointer` / `ClearDragPointer` (auto-scroll al arrastrar cerca de los bordes), `IsVisible` / `Reveal` (desliza hasta un punto)
- Se monta y repara con el menú **Lutra > Zona Segura > Montar habitación panorámica** (`Features/SafeZone/Editor/SafeZoneRoomBuilder.cs`, reejecutable): jerarquía, sprites, barra de inventario sobre la BottomNavBar, botón de inventario, cabecera por encima de `Panel_Shop`
- Para editar los puntos en la Scene view: desactivar temporalmente el `RectMask2D` del `Viewport`. Nuevos puntos al final de `_placementPoints` con `placementIndex` = su posición en la lista

**Huecos y objetos** (2026-12-15, mapa P/B/M/S de diseño; normas en `ItemSizeRules`)
- 18 huecos `PlacementPoint0..17` en `RoomContent`, pivote abajo-centro sobre la superficie (balda, mueble, alféizar, taburete) y rect = caja del mapa: 0 pared izq. (P) · 1 encima del mueble del tocadiscos (M) · 2 mueble izq., hueco grande (M) · 3 y 4 mueble izq., baldas (S) · 5 balda izq. (S) · 6 pared de la lámpara (P) · 7 ventana izq. (B) · 8 ventana der. (M) · 9 taburete (M) · 10 y 11 balda der. (B) · 12 pared der. (P) · 13 encima del mueble der., izq. (M) · 14 ídem der. (B) · 15 mueble der., balda de arriba (M) · 16 mueble der., hueco grande (B) · 17 mueble der., balda de abajo (M)
- Objetos (`SafeZoneItem_<Nombre>`; id · tamaño · cómo se consigue):

| Objeto | itemId | Tamaño | Desbloqueo |
|---|---|---|---|
| Bonsái | `bonsai` | Grande | Gratis desde el inicio |
| Lámpara de sal | `lampara_sal` | Mediano | Gratis desde el inicio |
| Buda | `buda` | Grande | Racha de 7 días |
| Lámpara de lava | `lampara_lava` | Grande | Racha de 14 días |
| Jarrón | `jarron` | Grande | 90 monedas |
| Altavoz, Tamagochi, Tarro | `altavoz`, `tamagochi`, `tarro` | Mediano | 60 monedas |
| Antifaz, Café, Cámara, Cuarzo, Cuenco tibetano, Libros, Velas | `antifaz`, `cafe`, `camara`, `cuarzo`, `cuenco_tibetano`, `libros`, `velas` | Pequeño | 40 monedas |
| Marco 1, Marco 2 | `marco_1`, `marco_2` | Pared | 50 monedas |

- Los gratis y los de racha tienen `coinCost` 0: no se venden. El sprite se pinta a su tamaño en píxeles del fondo (`roomScale` = 1), como en el diseño; si uno queda grande o pequeño, se ajusta su `roomScale`

- Tienda: `Content` del scroll a todo el ancho (sin ajuste horizontal), `GridLayoutGroup` de 2 columnas centradas (celdas 410×430, espaciado 24); en `ShopItemPrefab` el nombre va en una línea con *auto size* 26–42 para que los nombres largos no pisen el precio

**SafeZoneController** — gestiona inventario (`List<InventoryItem>`), compra con confirmación, colocación tap-to-place y drag-and-drop, y venta al 50%.
- Inspector: `_view` (SafeZoneView), `_allItems` (SafeZoneItem[])
- `OpenSafeZone()` — carga inventario, desbloquea ítems por defecto y por racha, refresca vista
- Flujo compra: `_onBuyRequested` → `ShowConfirmBuyDialog(item, currentCoins, coinsAfter)` → `_onBuyConfirmed` → SpendCoins + UnlockItem (DataRepository sube ambos a Firestore)
- Flujo colocación (popup): tap en ítem de inventario → popup flotante → "Colocar" → `_onPlaceRequested` → `EnterPlacementMode` → tap en PlacementPoint → `_onPlacementConfirmed(index)` → SetItemPlacement
- Flujo colocación (drag): `DraggableItem` sobre `PlacementPoint` → `OnDropReceived(index, itemId)` → SetItemPlacement
- Flujo quitar de habitación: `_onRoomItemTapped(index)` → `ShowRoomItemOptions` → "Guardar" → `_onRemoveConfirmed` → SetItemPlacement(false)
- Flujo venta desde habitación: `ShowRoomItemOptions` → "Vender" → `_onSellPreviewRequested` → `ShowSellConfirmDialog` → `_onSellConfirmed` → RemoveItem + AddCoins(50%)
- Flujo venta desde inventario: popup flotante → "Vender" → `_onSellInventoryRequested` → `ShowSellConfirmDialog` → `_onSellConfirmed` → RemoveItem + AddCoins(50%)

**SafeZoneView** — gestiona tabs Habitación/Tienda, barra de inventario, popups y diálogos. No contiene lógica de negocio.

Campos serializados principales:
- Tabs: `_roomTabButton`, `_shopTabButton`, `_roomPanel`, `_shopPanel`; `_tabSelectedColor` / `_tabUnselectedColor`: la pestaña elegida de cada par (Tienda/Habitación y Decoración/Accesorios) se queda resaltada aunque se toque otra cosa (`_refreshTabs`)
- Habitación: `_room` (SafeZoneRoom), `_placementPoints` (PlacementPoint[]), `_coinsLabel`
- Inventario: `_rootCanvasOverride` (Canvas), `_inventoryBar`, `_inventoryToggleButton`, `_inventoryToggleLabel`, `_inventoryContainer`, `_inventoryItemPrefab`
- Tienda: `_shopContainer`, `_shopItemPrefab`, `_shopTabDecorationButton`, `_shopTabAccessoryButton`
- Diálogo compra: `_confirmBuyDialog`, `_confirmBuyPreview`, `_confirmBuyNameLabel`, `_confirmBuyPriceLabel`, `_confirmBuyCurrentCoinsLabel`, `_confirmBuyAfterCoinsLabel`, `_confirmBuyButton`, `_cancelBuyButton`
- Diálogo opciones habitación: `_roomItemOptionsDialog`, `_roomItemNameLabel`, `_removeButton` (Guardar), `_sellButton`, `_cancelRoomOptionsButton`
- Diálogo confirmación venta: `_sellConfirmDialog`, `_sellMessageLabel`, `_sellCoinsLabel`, `_confirmSellButton`, `_cancelSellButton`
- Popup inventario: `_inventoryItemPopup`, `_popupNameLabel`, `_popupPlaceButton`, `_popupSellButton`, `_popupBackdrop`
- Feedback: `_notEnoughCoinsPanel`

Métodos públicos clave:
- `ResetRoom()` — al abrir: centra la habitación y pliega el inventario
- `ShowConfirmBuyDialog(SafeZoneItem, int currentCoins, int coinsAfter)` — tarjeta opaca con la foto (sin deformar) y las cuentas como una resta: "Tienes" / "Precio  - N" (rojo suave) / barra / "Te quedan" (verde, rojo si no llega); etiqueta a la izquierda y cifra a la derecha en el mismo texto (`_moneyRow`, margen izquierdo 480 para no pisar la foto). Por racha: precio "Gratis"
- `RefreshRoom(inventory, allItems)` — vacía los huecos y pinta en los ocupados el sprite (o el prefab) del objeto
- `RefreshInventoryBar(inventory, allItems)` — muestra ítems no colocados; añade `DraggableItem` en runtime
- Inventario plegable: `_inventoryToggleButton` ("Objetos N" / "Cerrar") abre y cierra la barra; plegada al abrir la pantalla; botón y barra ocultos si no hay nada que colocar o en la tienda
- `_popupBackdrop` (botón invisible a pantalla completa) se apaga en `Awake` y solo se enciende, bajo el popup, mientras el popup está abierto
- `RefreshShop(items, ownedIds, coins)` — instancia ShopItemPrefabs y aplica filtro activo
- `EnterPlacementMode(SafeZoneItem, bool revealValidPoint = false)` — bloquea raycasts del inventario, esconde barra y botón de inventario (CanvasGroup alfa 0; la barra no se desactiva porque el objeto arrastrado vuelve a ella), muestra la vista previa semitransparente del objeto en los huecos donde cabe; con `revealValidPoint` (botón "Colocar") desliza hasta el primer punto válido si no se ve ninguno
- `ExitPlacementMode()` — restaura raycasts e inventario, quita colores de modo colocación

Filtro de tienda: `bool? _activeShopFilter` — `null` = mostrar todos (defecto al abrir), `false` = solo Decoración, `true` = pestaña Accesorios. Los accesorios de la mascota **aún no se venden**: no aparecen en ninguna pestaña y la de Accesorios solo muestra "PRÓXIMAMENTE" (`_shopComingSoonLabel`, `Scroll View_Shop/ComingSoonLabel`).

Eventos: `OnBuyRequested`, `OnBuyConfirmed`, `OnBuyCancelled`, `OnPlaceRequested`, `OnPlacementConfirmed`, `OnPlacementCancelled`, `OnSellInventoryRequested`, `OnRoomItemTapped`, `OnRemoveConfirmed`, `OnSellPreviewRequested`, `OnSellConfirmed`, `OnSellCancelled`, `OnDropReceived`

⚠ **Jerarquía Inspector obligatoria**: `_roomPanel` y `_shopPanel` deben ser **hermanos** (hijos del mismo padre), nunca padre/hijo. Si `_shopPanel` es hijo de `_roomPanel`, al desactivar `_roomPanel` se oculta toda la jerarquía y el tab de tienda no funciona.

**PlacementPoint** — MonoBehaviour de escena; IDropHandler + IPointerClickHandler.
- Inspector: `placementIndex` (int, único por punto), `acceptedTypes` (PlacementType[], vacío = acepta todos), `_itemAnchor` (Transform), `_highlightImage` (Image)
- `SetOccupied(bool, itemId, prefab)` — instancia/destruye el prefab del ítem
- `SetPlacementMode(bool, PlacementType)` — colorea highlight: verde = válido, rojo = inválido
- `_refreshHighlight()` — blanco = vacío, azul = ocupado; `_highlightImage.enabled` **siempre true**, nunca se desactiva
- Eventos: `OnDropReceived(int, string)`, `OnTapped(int)`

**DraggableItem** — IBeginDragHandler/IDragHandler/IEndDragHandler; se añade en runtime a cada InventoryItemView.
- `Setup(itemId, PlacementType, Canvas)` — usar siempre null check explícito para CanvasGroup (ver pitfall Unity fake-null en CLAUDE.md)
- Al drag: sube al canvas raíz, alpha 0.75; `OnDragMoved(item, screenPos)` en cada movimiento (auto-scroll de la habitación); al soltar: vuelve al padre original, dispara `OnDragCancelled`
- Todos los handlers tienen null-guard: `if (_rectTransform == null || _canvasGroup == null || _rootCanvas == null) return;`

**InventoryItemView** — implementa `IPointerClickHandler` directamente en el componente (sin `Button` serializado).
- `Setup(SafeZoneItem, Action<SafeZoneItem, RectTransform> onSelected)`
- Al pulsar, llama a `onSelected` → SafeZoneView muestra el popup flotante en posición fija del editor

**Fuentes de monedas:**
- Check-in diario: +5 monedas; hitos 7/14/30 días → +20/+50/+100 (`StreakManager.RegisterCheckIn`)
- Entrada de diario: +5 monedas la primera vez al día (Preferences["lastDiaryRewardDate"]) (`DiaryController._grantDiaryReward`)
- Completar minijuego: `MinigameResult.CoinReward` si el juego lo calcula (Beatmaker: puntuación/10; StarFisher: `min(coins, maxCoins)`); si no, `Mathf.Max(3, estimatedTimeSeconds/30)` (`MinigameLoader._calculateMinigameCoinReward`, requiere `_minigameDefinitions[]` en Inspector)
- WHO-5 completado: +20 monedas (`Who5Controller`, `Who5Questionnaire.CoinReward`)
- Tabla completa con condiciones: `docs/METRICS.md` §5

### MascotCustomizer
12 colores de plumas predefinidos, accesorios por itemId; persiste en `UserProfile.Preferences` con claves `"featherColorIndex"` y `"mascotAccessoryId"`; restaura al cargar con `LoadSavedCustomization()`.

---

## Features/MainMenu

### Nutria del menú
`CenterArea/Otter/OtterIdle`: `Image` + `SpriteFrameAnimator` con los 41 fotogramas de `Sprites/Animations/animacion_nutria_iddle` (Group 1…39 y los dos `0041`) a 24 fps. `lower_body_otter_0` queda desactivado (la nutria era dos mitades estáticas).

### MascotController
Animator, hashes pre-cacheados, idle aleatorio, EventBus. Pensado para el búho con Animator; **no está en la escena** (la nutria usa `SpriteFrameAnimator`).

---

## Features/Minigames

### MinigamesScreen
`OnScreenFocused` delega en `MinigamesController.OpenMinigames()`; `AppState.Minigames`.

### MinigamesController
Búsqueda y recomendaciones (el filtro por etiquetas se quitó en dic. 2026).
- Inspector: `_view` (MinigamesView), `_allMinigames` (MinigameDefinition[]), `_emotionMap` (EmotionMinigameMap)
- `OpenMinigames()` — suscribe eventos de la vista, carga definiciones, calcula recomendadas por emoción actual
- `_onSearchChanged(string)` — filtra por nombre las dos secciones (`_applySearch`)
- `_getRecordText(MinigameType)` — `DataRepository.GetBestRelaxationScore` → "Mejor puntuación: N" (0-100) o "Sin récord"; se consulta cada vez que se abre el panel de detalle
- `_availableFirst(list)` — en "Todos", búsqueda y recomendados van primero los minijuegos programados (`isAvailable`) y después los bloqueados, manteniendo el orden original dentro de cada grupo

### MinigamesView
UI del selector; campos serializados:
- **Header**: `_searchInput`
- **Recomendados**: `_recommendedSection` (GameObject on/off), `_recommendedContainer`
- **Todos**: `_allMinigamesContainer`
- **Panel detalle**: `_detailPanel`, `_detailTitle`, `_detailPreviewImage`, `_detailDescription`, `_detailTime`, `_detailRecord`, `_detailTagsContainer`, `_detailPlayButton`, `_detailCloseButton`
- **Prefabs**: `_minigameCardPrefab`, `_tagPrefab`
- Tiempo del panel de detalle: "Tiempo Estimado: 3m"; etiquetas con `MinigameTag.ToDisplayName()` (con tildes)
- `PanelDetail` en `Main.unity`: anclado al centro, alto según el contenido (`ContentSizeFitter` vertical, sin hueco bajo "Cerrar"); `RowStats` es un `VerticalLayoutGroup` con tiempo y récord en dos líneas (890×50, centradas) ; la descripción y las etiquetas también van centradas (`ContainerTags`, *Child Alignment* Middle Center)
- El código **no** toca el `RectTransform` del Scroll View (el antiguo filtro le ponía `offsetMax = (0, -160)` al abrir la pantalla y lo desplazaba a la derecha, encima de la barra de búsqueda)
- `_clearContainer` y `_populateContainer` siguen el patrón de layout obligatorio (ver CLAUDE.md)

### MinigameCard
Card individual; campos: `_logoImage`, `_nameLabel`, `_timeNumberLabel`, `_timeUnitLabel`, `_tagsContainer`, `_tagPrefab`, `_cardButton`, `_lockedSprite`; método `Setup(MinigameDefinition, Action onClicked)`.
Si `definition.isAvailable` es `false` (sin programar), el logo es `_lockedSprite` (`Sprites/Minigames/bloqueado.png`, asignado en `MinigameCardPrefab`) y el botón no es interactivo: no se abre el panel de detalle.
Imágenes: `MinigameDefinition.logo` = icono de la tarjeta (`logo_*.png`, 195×195) y `previewImage` = foto de presentación del panel de detalle (`caratula_*.png`, 950×483). Asignadas en BeatMaker, BreathJump, FruitNinja y StarFisher.

### PostMinigameScreen
Pantalla post-minijuego; `AppState.MinigameActive`.
- En `OnScreenFocused` lee `MinigameLoader.LastOutcome` (`MinigameOutcome`: sesión ya guardada, nombre, récord previo, `IsNewRecord`, monedas). No depende de `EventBus.OnMinigameCompleted`, que se emite cuando la pantalla aún está desactivada.
- Campos: `_titleLabel`, `_scoreLabel` ("Puntuación: N", 0-100), `_recordLabel`, `_newRecordBadge` (GameObject), `_durationLabel` (`ChartsCalculator.FormatDuration`), `_coinsLabel`, `_messageLabel` (mensaje según `EmotionBefore`)
- Botones de emoción (`_emotionButtons` + `_emotionTypes`, mismo índice) → guarda `EmotionAfter` con `DataRepository.UpdateMinigameSession` y resalta el seleccionado
- `_playAgainButton` → `TransitionTo(Minigames)` + `MinigameLoader.LoadMinigame` (con la emoción elegida o la previa); `_backButton` → `TransitionTo(Minigames)`
- "Jugar otra vez" y "Volver" son más grandes que las píldoras de emoción para distinguirse: `ButtonRow` con `LayoutElement` de 254 de alto (botones ≈ 150) y texto con *auto size* 28–46 y margen lateral de 24, para que "Jugar otra vez" no se salga
- La emoción y la carita elegidas se marcan con `SelectionStyle` (ver `SYSTEMS.md` → UI/Theme)
- `_ensureButtonForEveryEmotion`: si una emoción del enum no tiene botón en la escena (Cansancio), lo crea copiando el último botón; `EmotionGrid` (3 columnas) tiene celdas del tamaño exacto de la píldora (322×93): nunca espaciado negativo, o la zona pulsable invade la fila de abajo
- Caritas (`_moodButtons` + `_moodButtonImages`, índice 0 = muy mal … 4 = muy bien) → guarda `MoodAfter` (1-5) con `UpdateMinigameSession`. Los botones de emoción se mantienen. `MoodBefore` no se pregunta: lo rellena `MinigameLoader` con `GetLatestMood` (`docs/METRICS.md` §2.2 y §4.6)

---

## Features/Charts

Pantalla de Estadísticas (`AppState.Charts`) y exportación del informe profesional. Especificación en `docs/PROFESSIONAL_REPORT.md` §2 y §4; métricas en `docs/METRICS.md`.

### ChartsScreen / ChartsController / ChartsView
- `ChartsScreen.OnScreenFocused` → `ChartsController.OpenCharts()`.
- `ChartsController.LoadDataForPeriod(period)`: rango con `ChartPeriod.GetRange` → `ReportDataLoader.LoadAsync` → `ChartsView.Render(data, period, chartFrom, heatmapFrom, today)`. Descarta resultados de cargas anteriores si se cambia de periodo rápido. En "Semana", el calendario muestra la semana natural en curso (una fila; el lunes siempre cae dentro de los últimos 7 días). En "Todo", el gráfico abarca todo el historial y el calendario las últimas 12 semanas (tope fijo). Expone `CurrentPeriod` y el evento `OnExportRequested`.
- `ChartsView`: bloques periodo · resumen (carita + tendencia) · gráfico de ánimo (`UILineChart`: puntos del color de la emoción, línea diaria y media de 7 días encima; ambas líneas se cortan en los huecos: la diaria a partir de 2 días, la media a partir de `ReportCalculator.MovingAverageWindowDays`; eje X con `_moodChartStartLabel` ("9 sep", `StatsTextBuilder.AxisDate`) y `_moodChartEndLabel` ("Hoy"); el eje Y de caritas se monta solo en Unity; texto explicativo `_moodChartCaptionLabel`; leyenda propia `_moodChartLegendContainer` sin "Sin registro") · calendario (celdas alineadas lunes-domingo, color de la emoción del día, última fila completada con celdas invisibles, celdas reducidas con más de `_heatmapCompactAfterWeeks` filas, también la fila de letras `_heatmapWeekdays`; celdas con `HeatmapCell`: marca X en los días sin registro) · leyenda del calendario (`_legendContainers` + `_legendItemPrefab` con `HeatmapCell`: 9 emociones en orden del enum + "Sin registro", se pinta una vez) · emociones (`StatsBarRow`) · estabilidad (oculta sin 14 pares) · qué influye en ti · qué te ayuda + respiración · WHO-5 (`UILineChart`) · hábitos · botón exportar. Todos los campos son opcionales.

### ChartPeriod / ChartPeriodExtensions
`Week` = últimos 7 días, `Month` = últimos 30 días (ventanas móviles: el periodo anterior tiene la misma duración), `AllTime` = desde el alta. `GetRange(now)`, `CurrentText()`, `PreviousText()`.

### StatsTextBuilder
Clase pura (con tests): frases en lenguaje sencillo y positivo a partir de `ReportData` (resumen, tendencia, estabilidad, motivos, qué te ayuda, respiración, WHO-5, constancia, diario) y los textos de "faltan datos". Sin términos técnicos ni etiquetas clínicas.

### ChartsCalculator
Solo formato compartido: `FormatStreak(int days)` → "1 día" / "X días"; `FormatDuration(int seconds)` → "Xs" / "Xm Ys" / "Xh Ym".

### Report (`Features/Charts/Report/`)
Motor de métricas (`docs/METRICS.md` §4).
- `ReportInput` → `ReportCalculator.Calculate` (clase pura, con tests) → `ReportData`.
- `ReportDataLoader.BuildInputAsync(from, to)` reúne los datos de `DataRepository`, el periodo anterior, las rachas y el diccionario; `LoadAsync` además calcula.
- `DiaryLexicon` + `DiaryLanguageAnalyzer`: análisis del lenguaje del diario con `Assets/Resources/DiaryLexicon_es.txt`.

### Export (`Features/Charts/Export/`)
- `PdfDocumentWriter`: PDF 1.4 propio (Helvetica / Helvetica-Bold WinAnsi, texto, líneas, rectángulos, polilíneas, medida de texto con las métricas de Helvetica). Los símbolos que no existen en WinAnsi se sustituyen (≤ → "<=", ≥ → ">=", ≈ → "~", − → "-").
- `ReportPdfBuilder.Build(input, data, options)`: las secciones del informe (§4.3), con tablas, gráficos, avisos de atención, notas opcionales, anexos y pie "Página N de M".
- `ReportCsvBuilder.Build(input, data, includeNotes, appVersion)`: CSV + `LEEME.txt` (§4.4).
- `ReportExporter.ExportAsync(period, includeNotes, includeCsv)`: genera PDF y ZIP (UTF-8 con BOM) en `temporaryCachePath/LutraExport` (borra la exportación anterior). `ExportPeriod`: 7 días, 30 días, 3 meses, todo.
- `ExportPanelView` + `ReportExportController`: panel con periodo, "Incluir notas y diario" (desmarcado) e "Incluir datos en bruto (CSV)" (marcado); genera y abre el menú de compartir (`FileSharer`). El periodo por defecto sigue al de la pantalla.

### WeeklySummaryBuilder
Clase pura: texto del resumen semanal del centro de notificaciones (`docs/NOTIFICATION_CENTER.md` §9).

---

## Features/Notifications

Centro de notificaciones (`AppState.Notifications`). Especificación completa en `docs/NOTIFICATION_CENTER.md`.

### NotificationsScreen
`UIScreen`; `OnScreenFocused` → `NotificationsController.OpenNotifications()`. La barra inferior se oculta.

### NotificationsController
Carga ancladas y la primera página (30, pide una más para saber si hay otra), marca como leídas las no ancladas al abrir y pagina con "Cargar más". Atrás → MainMenu. Acción de anclada según `NotificationType`: `Who5Available` → `AppState.Who5`. Papelera → `NotificationCenter.Dismiss` sin confirmación.

### NotificationsView
Campos: `_backButton`, `_pinnedSection`, `_pinnedContainer`, `_pinnedCardPrefab`, `_listContainer`, `_cardPrefab`, `_groupHeaderPrefab`, `_loadMoreButton`, `_emptyState` y sprites opcionales por tipo/origen. Agrupa por "Hoy", "Ayer", "Esta semana" y fecha. Eventos: `OnBackRequested`, `OnLoadMoreRequested`, `OnActionRequested(AppNotification)`, `OnDeleteRequested(AppNotification)`. Al borrar quita la tarjeta al momento y la cabecera de grupo si se queda vacía.

### NotificationCard
Icono, título, cuerpo, hora, `_unreadDot`, `_actionButton`/`_actionLabel` y `_deleteButton` (papelera) opcionales. `Setup(notification, icon, timeText, actionText)`. La papelera solo aparece si `AppNotification.CanBeDismissed` (no en el WHO-5 pendiente).
- `PinnedNotificationPrefab`: su `HorizontalLayoutGroup` controla la altura de los hijos (*Control Child Size → Height*); sin eso la columna de textos se quedaba con la altura del editor y el texto y el botón del WHO-5 se solapaban.

### NotificationTimeFormatter
Clase pura: `GroupLabel(createdAt, today)` y `TimeText(createdAt, today)`.

---

## Features/Who5

Cuestionario de bienestar WHO-5 (`AppState.Who5`). Especificación en `docs/PROFESSIONAL_REPORT.md` §3.

### Who5Questionnaire
Clase pura: `Items`, `Options` (etiqueta + valor 5…0), `RawScore`, `ToIndex`, `GetAvailableSince(profileCreated, lastCompletedAt, today)`, `NextAvailableDate`, `NotificationRemoteId` / `TryParseAvailableSince`, constantes (`IntervalDays` 14, `CoinReward` 20, puntos de corte 50 / 28 / 10).

### Who5Screen
`UIScreen`; `OnScreenFocused` → `Who5Controller.OpenQuestionnaire()`; `OnScreenUnfocused` → `DiscardAnswers()`.

### Who5Controller
Estado de las 5 respuestas (índice de opción), navegación entre ítems y envío: guarda `ScaleResponse`, resuelve la anclada, da 20 monedas (`RewardGrant`), programa el siguiente aviso y muestra el agradecimiento. Cerrar o "Listo" → `AppState.Notifications`.

### Who5View
Paneles `_introPanel`, `_questionPanel`, `_thanksPanel`; 6 `_optionButtons` + `_optionLabels`; `_previousButton`, `_nextButton` ("Siguiente"/"Enviar"), `_closeButton`, `_doneButton`. Eventos `OnStartRequested`, `OnOptionSelected(int)`, `OnPreviousRequested`, `OnNextRequested`, `OnCloseRequested`, `OnDoneRequested`.

---

## Features/Consent

Consentimiento de datos de salud (`AppState.Consent`). Especificación en `docs/PROFESSIONAL_REPORT.md` §6.2; lógica de navegación en `ConsentGate`.

### ConsentScreen / ConsentController / ConsentView / ConsentTexts
- `ConsentScreen.OnScreenFocused` → `ConsentController.OpenConsent()` (rellena textos, casilla obligatoria desmarcada y la del diario marcada).
- Aceptar → `ConsentGate.SaveConsent(diaryAnalysis)` → `RegistrationFlow.Complete()` → `TransitionTo(ConsentGate.PendingTarget)`. No acepto → si es un registro a medias, `RegistrationFlow.CancelAsync()` (borra la cuenta) + toast `RegistrationCancelledToast`; si no, `AuthManager.Logout()` + toast. Después, Login.
- `ConsentView`: `_titleLabel`, `_bodyLabel` (rich text), `_requiredToggle` / `_requiredLabel`, `_diaryAnalysisToggle` / `_diaryAnalysisLabel`, `_continueButton` (solo activo con la obligatoria), `_declineButton`.
- `ConsentTexts`: todos los textos. Si cambian, subir `ConsentGate.CurrentVersion`.

---

## Features/Settings

`SettingsController`, `SettingsView`, `SettingsScreen` — `AppState.Settings`.
- Exportar datos: `SettingsManager.ExportUserData()` genera `lutra_datos.json` con todos los datos (perfil, registros, diario, partidas, cuestionarios, notificaciones) y se comparte con `FileSharer`.
- Ayuda y privacidad: `_helpResourcesButton` → `SupportDialog.ShowResources()`; `_diaryAnalysisToggle` → `ConsentGate.SetDiaryAnalysis` (se carga del perfil en `OpenSettings`).
- Sin modo oscuro (quitado en dic. 2026; `RowDarkMode` desactivado en la escena).
- Vibración: `_hapticsToggle` → `OnHapticsSettingsChanged` → `SettingsManager.UpdateHaptics`. Antes el toggle lanzaba el evento de apariencia y no se guardaba. Lo lee `Haptics` (ver `SYSTEMS.md`).

---

## Features/Onboarding (legacy)

`OnboardingScreen` — flujo legacy sin Firebase, mantener por compatibilidad.

---

## Minigames (base)

### IMinigame
Interfaz: `Type`, `IsPlaying`, `Initialize(EmotionType)`, `StartGame/PauseGame/ResumeGame/EndGame(bool)`, evento `OnGameCompleted: Action<MinigameResult>`.

### MinigameBase
Clase base abstracta; implementa `IMinigame`; campos protegidos `_emotionBefore`, `_startTime`, `_isPlaying`, `_result`; método protegido `BuildResult(float relaxationScore, bool completed, Dictionary<string,float> metrics = null)`.

### MinigameLoader
Carga escena aditiva → busca `IMinigame` → `Initialize` → `StartGame` → `OnGameCompleted` → consulta récord previo → guarda `MinigameSession` en BD → `EmitMinigameCompleted` → monedas → `LastOutcome` → descarga escena → `TransitionTo(MinigameActive)` (PostMinigameScreen).
