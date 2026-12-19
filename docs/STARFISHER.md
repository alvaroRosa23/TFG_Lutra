# StarFisher — Universo Lutra (Pescador de Estrellas)

> Estado: **escena montada y jugable con arte provisional**. Pendientes: arte, audio y los paneles de SafeZone (libro de la colección y cielo del telescopio, con el rediseño de la Zona Segura).
> Emociones objetivo: tristeza, soledad. `MinigameType.StarFisher`.
> Sin arte asignado todo funciona con estrellas y brillos generados en tiempo de ejecución.

## 1. Concepto

Un astronauta sentado en una silla plegable sobre la Luna lanza su caña al espacio para pescar
estrellas. Cada estrella tiene su propio arte, historia y una frase con la que el jugador puede
identificarse. Las estrellas **siempre se liberan**: lo que se conserva es el registro en la
colección (el "librito"). Formato vertical; referencia visual: ilustración del astronauta (Tierra,
galaxias, nebulosa y vía láctea al fondo, Luna con cráteres en primer plano).

## 2. Estructura de la partida

- **5 lanzamientos** por partida; al terminar el 5º → `EndGame(completedNaturally: true)` → PostMinigame.
- Cada lanzamiento acaba en: **estrella pescada** o **estrella perdida** (escapó al picar o durante la recogida).
- **Abandono**: la sesión no se guarda y no hay monedas (comportamiento estándar de `MinigameLoader`),
  pero **las estrellas ya pescadas se quedan en la colección**, que se guarda en el momento de pescarlas.

## 3. Ciclo de un lanzamiento

### 3.1 Lanzar (pose 1 del astronauta: lanzando)
- Mantener pulsado → aparece una **barra de fuerza que oscila** (sube y baja).
- Soltar → se lanza con la fuerza del momento. **Dirección siempre fija** (hacia la izquierda y arriba).
- La fuerza decide la **distancia**: cuanto más lejos, mejores opciones de rareza.
- **Lanzamiento clavado** (zona "perfecta" de la barra) → bonificación extra de rareza.

### 3.2 Espera (pose 2: esperando)
- Duración aleatoria de **5 a 10 s**.
- Dentro de una **zona segura** delimitada, el jugador puede mover la caña (y el anzuelo) con el
  dedo, **lentamente** (con suavizado; el anzuelo sigue al dedo con retraso).
- Aparecen **zonas brillantes** en el espacio; mantener el anzuelo dentro de ellas **aumenta la
  probabilidad de rareza**.
- **Picada**: aviso visual + vibración (`Haptics.Vibrate()`, respeta el ajuste "Vibración"; + sonido, pendiente). El jugador tiene **2 s** para tocar la pantalla.
  - Si no toca a tiempo: la estrella se escapa con un mensaje suave, sin castigo visual. Ese
    lanzamiento cuenta como perdido (ya no se puede alcanzar el 100 %).

### 3.3 Recogida (pose 3: tirando)
- La **rareza se decide al picar**, pero el jugador no la conoce todavía: la estrella enganchada
  empieza siempre como la de Común (`estrella_capturada_gris`) y cambia de sprite con cada calidad
  que revela la recogida (verde, azul, morada, amarilla).
- Tocar repetidamente la pantalla para tirar de la estrella. Número de toques según la rareza:

  | Rareza | Toques |
  |---|---|
  | Común | 5 |
  | Poco común | 7 |
  | Rara | 9 |
  | Épica | 12 |
  | Legendaria | 15 |

- **Revelación progresiva**: al empezar la recogida los bordes toman el color de Común. Cada vez que
  se supera el umbral de una rareza inferior (5, 7, 9, 12 toques) sin haberla pescado, se sabe que es
  al menos la siguiente: **golpe de zoom** (se acumula +0,07 por nivel) y **los bordes cambian al
  color de esa rareza** con un destello. Una legendaria pasa por los cinco colores.
- Una barra opcional muestra el tiempo que queda antes de que escape.
- La estrella se acerca visualmente con cada toque; el sedal se tensa.
- **Se puede perder**: si pasan **1,5 s sin tocar**, la estrella escapa.
- Al completarla: **pantalla en blanco 1–2 s** → pantalla de estrella.

### 3.4 Pantalla de estrella
- Muestra: arte, nombre, rareza, peso, edad, descripción/historia y frase.
- Indicador **"¡Nueva!"** si es la primera vez que se pesca (se registra en la colección).
- Botón **Soltar** → se abre un panel propio (fondo opaco) con solo la estrella y el texto
  *"Arrastra hacia arriba para soltarla"*. El jugador la **arrastra hacia arriba** y la estrella
  vuelve al cielo. Después, **destello blanco** y vuelta a la partida con el siguiente lanzamiento.

## 4. Rarezas y probabilidades

| Rareza | Probabilidad base | Color (`StarCatalog.rarityColors`, provisional) |
|---|---|---|
| Común | 60 % | Blanco / gris claro |
| Poco común | 25 % | Verde |
| Rara | 10 % | Azul |
| Épica | 4 % | Morado |
| Legendaria | 1 % | Dorado |

Bonificación del lanzamiento (`StarRoller`):

```
bonificación = fuerza × 0,3 + (clavado ? 0,4 : 0) + min(1, segundos en zonas / 3) × 0,5
peso(rareza r) = pesoBase(r) × (1 + bonificación × r × 0,5)      (r = 0 Común … 4 Legendaria)
```

| Lanzamiento | Común | Poco común | Rara | Épica | Legendaria |
|---|---|---|---|---|---|
| Flojo, sin zonas | 59 % | 25 % | 10 % | 4 % | 1,1 % |
| A tope | 55 % | 26 % | 12 % | 5 % | 1,5 % |
| A tope y clavado | 49 % | 28 % | 14 % | 7 % | 2 % |
| A tope, clavado y 3 s en zonas | 44 % | 29 % | 16 % | 8 % | 2,5 % |

Elegida la rareza, la estrella concreta se sortea dentro de ella con **peso ×2 para las no
descubiertas**. Si una rareza no tiene estrellas en el catálogo se usa la más cercana.
Todos los valores se ajustan en el Inspector (`StarFisherTuning`).

## 5. Estrella especial de racha

- Estrella **nº 31**, **fuera del sorteo normal** (no cuenta en el reparto de las 30).
- Sale **cada vez** que la racha llega a **5 días** (el día en que `GetCurrentStreak() == 5`).
- Aparece en el **primer lanzamiento de la primera partida de ese día**. Se pesca **sí o sí**:
  en ese lanzamiento no puede escaparse (ni al picar ni en la recogida).
- Solo se puede conseguir **ese día**: si el jugador no juega a StarFisher ese día, la pierde
  hasta la próxima vez que alcance 5 días de racha.
- Para no darla dos veces el mismo día se mira `LastCaughtAt` de su fila en la colección (que ya
  se sincroniza con Firestore): si es de hoy, ya se entregó.
- Condición exacta: hay check-in hoy, `GetCurrentStreak() == streakStarDays` (5) y no se ha pescado hoy.
- En el libro aparece como `???` con la pista *"Se desbloquea en el 5º día de racha"*.

## 6. Contenido: 30 estrellas

Cada estrella es un `StarDefinition` (ScriptableObject):

| Campo | Descripción |
|---|---|
| `starId` | Identificador estable (se guarda en BD y Firestore) |
| `displayName` | Nombre |
| `rarity` | `StarRarity` |
| `sprite` / estilo | Arte propio de cada estrella (+ partículas / estela según rareza) |
| `weight` | Peso (fijo por estrella) |
| `age` | Edad (fija por estrella) |
| `description` | Descripción, vida e historia |
| `phrase` | Frase de identificación / apoyo emocional |
| `isStreakSpecial` | `true` solo para la estrella de racha |

Reparto de las 30: **12 comunes, 8 poco comunes, 5 raras, 3 épicas, 2 legendarias**,
más la especial de racha (nº 31).

## 7. Puntuación y monedas

- **Puntuación**: 20 puntos por estrella pescada → 5/5 = **100 %**. Cada estrella perdida resta
  esa parte (escape al picar o durante la recogida).
- **Monedas**: base **1 por estrella** (máx. 5 con estrellas normales), con bonificaciones por
  rareza hasta un **tope de 10**:

  | Rareza | Monedas |
  |---|---|
  | Común / Poco común | 1 |
  | Rara | 3 (2 raras + 3 comunes = 9; con 3 raras se llega al tope) |
  | Épica / Legendaria | 6 (1 épica + 4 comunes = 10) |

  Se devuelve en `MinigameResult.CoinReward`.

## 8. Colección — el librito

- Accesible desde el **botón del libro** del propio minijuego (dibujo `Libros`, arriba a la derecha,
  debajo de "Lanzamiento N de 5" para no taparlo; solo entre lanzamientos; pausa la partida). En SafeZone hay sitio para un libro fijo
  (`SafeZoneView._starBookButton`), aún sin montar.
- Arriba, el título **"Colección de estrellas"** y el total ("12/30 descubiertas").
- **Salen siempre las 31 estrellas**, descubiertas o no: una sección por rareza (Común → Legendaria),
  cada una con su contador ("COMÚN 3/12"); la lista sigue hacia abajo con scroll. Solo cuentan las 30
  normales. La estrella de racha tiene su propia
  sección al final ("ESTRELLA DE RACHA · 5 días seguidos") y no cuenta.
- Los textos se aclaran u oscurecen solos según la página (el libro de StarFisher usa la caja oscura del
  diálogo de salida, así que van en claro): el color de cada rareza del título de sección se aclara
  sobre página oscura y se oscurece sobre página clara (`StarCollectionBookView._readable`). El menú
  de montaje elige el color del texto por la luminosidad de la página.
- Secciones: `StarBookSection` (`Rarity`, `Color`, `Discovered`, `Total`, `Entries` y, opcionales,
  `Title`/`Hint` para cambiar el título y el contador, como en la de racha). Se pintan copiando
  `_sectionTemplate` (hijos `Header` y `Grid`); cada casilla copia `EntryTemplate`.
- Las estrellas aún no tienen arte (`sprite` vacío): la "foto" es la estrella generada teñida, igual que
  en la tarjeta de captura.
- Casillas en cuadrícula de 3: **descubierta** = imagen de la estrella (la misma que en la tarjeta de
  captura) + nombre + franja del color de la rareza; **sin descubrir** = candado
  (`Sprites/Minigames/bloqueado`) + "Sin descubrir", atenuada y sin poder abrirse.
- Al tocar una descubierta se abre **la misma tarjeta que al pescarla** (`StarFisherView.ShowCollectionCard`:
  por encima del libro, sin "¡Nueva estrella!" y con "Cerrar" en vez de "Soltar"), con las veces pescada.
- Sin `DetailOverride` (fuera de StarFisher) el libro usa su propia ficha (`_detailPanel`).

## 9. Telescopio y constelación Lutra (SafeZone)

- El telescopio **está dibujado en el fondo** de la habitación (día y noche). Encima hay una zona
  táctil transparente, `TelescopeHotspot` (hijo de `RoomContent`, se mueve con el arte).
- Hasta completar las **30 estrellas normales** (la de racha no cuenta) no responde (el arrastre pasa a
  la habitación). Completa la colección, late un destello (`star`) sobre la lente y al tocarlo se abre
  el cielo (`StarSkyView`, a pantalla completa: `_fitToScreen` lo recoloca sobre el Canvas raíz al
  abrirse, cuelgue de donde cuelgue) con la **constelación Lutra**: la cara de la nutria de frente, con una
  estrella por punto (las 30 normales; la de racha no entra). Cada parte tiene la rareza que le da su
  color: contorno de la cabeza = 12 comunes (blanco), orejas y bigotes = 8 poco comunes (verde),
  hocico y boca = 5 raras (azul), nariz = 3 épicas (morado), ojos = 2 legendarias (dorado). Las
  estrellas sin arte propio y las líneas toman el color de su rareza (`_rarityTint`, `_lineRarityTint`).
  Aparecen siguiendo las líneas, los ojos al final, y sale el título. La forma está en
  `LutraConstellation` (puntos sacados del dibujo de la cara y líneas; se cambia ahí).
- **Aviso** al completar la colección, una sola vez: notificación *"¡Has registrado todas las
  estrellas!"* en el centro de notificaciones (`RewardSource.StarCollection`) y mensaje en la partida.
  Queda marcado con el ítem oculto `telescope` en el inventario (SQLite + Firestore; no tiene
  `SafeZoneItem`, así que no se ve). Si al pescar falló el guardado, SafeZone avisa al abrirse.
- El sistema de ítems con `interaction = StarSky` ("Mirar las estrellas" en el menú de un objeto
  colocado) sigue disponible, pero ya no hay ningún objeto telescopio en la tienda ni en el inventario.

## 10. Persistencia (todo en Firestore)

| Dato | SQLite | Firestore | Restauración |
|---|---|---|---|
| Colección | tabla `StarCollection` (`StarCollectionEntry`) | `users/{uid}/stars/{starId}`: `timesCaught`, `firstCaughtAt`, `lastCaughtAt` | `CloudSync` (fusiona: mayor contador, fechas extremas; sube lo que en remoto falta o es menor) |
| Telescopio | `InventoryItems` | `inventoryItems` | `CloudSync` |
| Colocación de muebles (todos los ítems) | `InventoryItem.PlacementIndex` | mapa `inventoryPlacements` { itemId: índice } | `CloudSync` |
| Monedas | `UserProfile.Coins` | `coins` (incrementos atómicos) | `CloudSync` |

- Las capturas se guardan **al momento de pescar** (no al terminar la partida), en segundo plano y
  en orden (`StarCollectionStore._saveChain`).
- Todo lo sube `DataRepository` al escribir (`CloudSync.Push*`): capturas, telescopio, colocaciones
  y cada variación de monedas (`AddCoins`/`SpendCoins` → `IncrementCoins`).

## 11. Arte y audio

- **Capas** (pendiente de confirmar con el equipo de diseño): fondo espacial, Tierra, Luna en primer
  plano, astronauta + silla (`Image` con 3 sprites: lanzando, esperando, tirando), caña (`Image`
  con el pivote en la empuñadura, gira sola) y anzuelo. El sedal lo dibuja el código
  (`StarFisherLine`, curva que se tensa).
- **30 artes de estrella** + la especial (`StarDefinition.sprite`). Sin sprite se usa una estrella
  generada teñida con `tint`.
- Opcionales: sprite de las zonas brillantes y de la viñeta (si no, se generan).
- **Audio**: pendiente.

## 12. Archivos

| Archivo | Rol |
|---|---|
| `Minigames/StarFisher/StarFisherController.cs` | `: MinigameBase`; máquina de fases (`StarFisherPhase`), estrella de racha, catálogo de prueba |
| `Minigames/StarFisher/StarFisherView.cs` | HUD, poses, barra de fuerza, picada, zoom + viñeta de rareza, destello blanco, ficha, liberación, libro y salida |
| `Minigames/StarFisher/StarFisherRod.cs` | Caña (ángulo), vuelo del anzuelo, seguimiento lento del dedo dentro de la zona segura, recogida |
| `Minigames/StarFisher/StarFisherLine.cs` | Sedal (`MaskableGraphic`, curva de Bézier con holgura) |
| `Minigames/StarFisher/StarFisherGlowZones.cs` | Zonas brillantes (pool de `Image`) y detección del anzuelo |
| `Minigames/StarFisher/StarFisherInput.cs` | Zona táctil: pulsar / arrastrar / soltar en coordenadas de la escena |
| `Minigames/StarFisher/StarFisherReleaseDrag.cs` | Arrastrar la estrella hacia arriba para liberarla |
| `Minigames/StarFisher/StarRoller.cs` | Sorteo de rareza y estrella (lógica pura) |
| `Minigames/StarFisher/StarFisherScoring.cs` | Puntuación, monedas y métricas |
| `Minigames/StarFisher/StarFisherTuning.cs` | Todos los parámetros (Inspector) |
| `Minigames/StarFisher/StarFisherEnums.cs` | `StarFisherPhase`, `AstronautPose` |
| `Minigames/StarFisher/Editor/StarFisherCatalogCreator.cs` | Menú *Lutra > StarFisher > Crear catálogo de ejemplo* |
| `Features/StarCollection/StarCollectionStore.cs` | Colección en memoria + guardado (SQLite, Firestore, telescopio) |
| `Features/StarCollection/StarCollectionBookController.cs` / `StarCollectionBookView.cs` / `StarBookEntryView.cs` | Libro de colección |
| `Features/StarCollection/StarSkyView.cs` | Cielo del telescopio y animación de la constelación |
| `Features/StarCollection/LutraConstellation.cs` | Forma de la constelación Lutra (puntos, líneas y reparto de estrellas) |
| `Features/SafeZone/TelescopeHotspot.cs` | Zona táctil del telescopio dibujado en el fondo |
| `Features/StarCollection/Editor/StarCollectionUiBuilder.cs` | Menús *Lutra > StarFisher > Montar libro de colección* y *Lutra > Zona Segura > Montar telescopio y constelación* |
| `Features/StarCollection/StarSpriteFactory.cs` | Sprites generados (estrella, brillo, viñeta) |
| `Core/Data/Models/StarRarity.cs`, `StarCollectionEntry.cs` | Enum de rareza y tabla SQLite |
| `Core/Data/ScriptableObjects/StarDefinition.cs`, `StarCatalog.cs` | Datos de las estrellas |

Cambios en código existente: `DataRepository` / `DatabaseManager` (tabla y métodos de la colección),
`FirestoreManager` y `CloudSync` (estrellas, colocaciones, monedas, restauración),
`SafeZoneItem` (`isRewardOnly`, `interaction`), `SafeZoneView` / `SafeZoneController` (libro,
botón "Usar", telescopio, sincronización de colocaciones).

**Métricas persistidas**: `stars_caught`, `stars_escaped_bite`, `stars_escaped_reeling`, `new_stars`,
`perfect_casts`, `best_rarity` (0-4, −1 si ninguna), `glow_seconds`, `streak_star` (0/1).

## 13. Pendiente

1. ~~Montar la escena~~ (hecho). ~~Libro de la colección y cielo del telescopio~~ (hechos el 2026-12-19, apartado 14; pendientes de probar en Unity). El libro fijo en SafeZone (`_starBookButton`) no se ha montado.
2. **Arte** (capas, 3 poses, 30 + 1 estrellas) y **textos** de cada estrella (nombre, peso, edad, historia, frase).
3. **Audio**.
4. Colores definitivos de cada rareza (`StarCatalog.rarityColors`).

## 14. Montaje en Unity (paso a paso)

**0. Datos**: menú **Lutra > StarFisher > Crear catálogo de ejemplo**. Crea en
`Core/Data/ScriptableObjects/StarFisher/` las 31 estrellas y `StarCatalog.asset`, y en
`SafeZoneItems/` el `Telescope.asset`. No sobrescribe nada que ya exista: se puede volver a lanzar.
Después, rellenar en cada estrella nombre, arte, peso, edad, descripción y frase (**no cambiar
`starId`** una vez publicado).

**1. Escena**: File → New Scene → *Empty*. Guardar como `Assets/Scenes/StarFisher.unity` y añadirla
a Build Profiles → Scene List. **No** añadir EventSystem (ya lo tiene `Main`).

**2. Raíz**: GameObject vacío `StarFisher` → Add Component → `StarFisherController`
(asignar `_catalog` = `StarCatalog`).

**3. Canvas** (hijo de la raíz): UI → Canvas, *Screen Space - Overlay*, **Sort Order = 10**, Canvas
Scaler *Scale With Screen Size* 1080×1920, Match 0. Hijos **en este orden** (los de abajo se dibujan
encima):

| # | Objeto | Componentes / ajustes |
|---|---|---|
| 1 | `Scene` | `RectTransform` a pantalla completa (anchors stretch, offsets 0, **pivote 0,5/0,5**): es lo que hace zoom. Todo lo de la escena va dentro |
| 1a | `Scene/Background`, `Earth`, `Moon` | `Image` (Raycast Target off) con las capas de fondo |
| 1b | `Scene/GlowZones` | `RectTransform` a pantalla completa + `StarFisherGlowZones` (`_space` = Scene, `_safeZone` = SafeZone, `_container` = él mismo) |
| 1c | `Scene/SafeZone` | `RectTransform` (sin imagen) que delimita por dónde puede moverse el anzuelo: la zona del cielo a la izquierda del astronauta |
| 1d | `Scene/CastNear`, `Scene/CastFar` | `RectTransform` vacíos dentro de la zona segura: dónde cae el anzuelo con fuerza mínima y máxima (dirección fija) |
| 1e | `Scene/Line` | a pantalla completa + `StarFisherLine` (`_from` = RodTip, `_to` = Hook), color blanco/azulado |
| 1f | `Scene/Hook` | `Image` del anzuelo (`HOOK`, 76×126) con el **pivote en la anilla** (0.66, 0.82): cuelga de la punta y el sedal llega a la anilla. Hijos `HookedGlow` (Image ~200×200, Raycast off) y `HookedStar` (sprite `star`, 192×184, Raycast off) |
| 1g | `Scene/Astronaut` | `Image` con la pose de lanzar |
| 1h | `Scene/Rod` | `Image` de la caña (`ROD`) con el **pivote en la empuñadura**; el rect tiene la **misma proporción que el sprite** (404×654,2) para que `preserveAspect` no deje márgenes. Hijo `RodTip` anclado a la punta dibujada (anchors 0.012, 0.997): si cambia el arte de la caña, recolocar esos anchors en la punta nueva |
| 2 | `InputArea` | `Image` a pantalla completa, alfa 0, Raycast Target **on** + `StarFisherInput` (`_space` = Scene) |
| 3 | `Vignette` | `Image` a pantalla completa, Raycast Target off (el sprite se genera si se deja vacío) |
| 4 | `HUD` | **RectTransform a pantalla completa** (no un Transform: con un Transform los hijos no siguen los bordes al cambiar de resolución) + `CanvasGroup`; dentro: `CastsLabel` (anclado arriba), `Hint` (cuadro anclado abajo; `_hintBubble`) con `HintLabel` dentro, `MessageLabel` (centrado), `BookButton` y `ExitButton` (esquina superior izquierda) |
| 5 | `PowerBar` | Panel vertical junto al astronauta; hijos `Fill` (`Image` *Filled*, *Vertical*, origen *Bottom*) y opcional `PerfectZone` (Image fina, anchors x stretch; se coloca sola). Desactivado |
| 6 | `BiteIndicator` | "¡!" sobre el anzuelo o arriba + `TimerFill` (`Image` *Filled* radial). Desactivado |
| 7 | `ReelIdleFill` | Opcional: `Image` *Filled* horizontal (tiempo antes de que escape) |
| 8 | `RevealPanel` | Ficha: `Image` grande, TMP de nombre, rareza, peso, edad, descripción, frase y veces pescada, `NewBadge` ("¡Nueva estrella! Añadida a tu colección") y botón `Release` ("Soltar"). Desactivado |
| 9 | `ReleasePanel` | Pantalla completa con `Image` de fondo opaco (Raycast **on**, tapa la partida); hijos `ReleaseStar` (`Image` ~350×350 en el centro, Raycast **on** + `StarFisherReleaseDrag`) y `ReleaseHint` (TMP). Al soltar la estrella: destello blanco → se cierra el panel → siguiente lanzamiento. Desactivado |
| 10 | `WhiteFlash` | `Image` blanca a pantalla completa, Raycast off. Desactivada |
| 11 | `StarBook` | Libro de colección (ver paso 6) |
| 12 | `ExitConfirmPanel` | "¿Salir? Perderás el progreso de la partida (las estrellas pescadas se quedan en tu colección)" con `Yes` / `No`. Desactivado |

**4. View**: `StarFisherView` en el Canvas; asignar `_zoomRoot` = Scene, `_astronaut` + los 3 sprites
de pose, `_hud`, etiquetas, `_powerBar`/`_powerFill`/`_powerPerfectZone`, `_biteIndicator`/`_biteTimerFill`,
`_reelIdleFill`, `_vignette`, `_whiteFlash`, todos los campos de la ficha, `_releasePanel`,
`_hintBubble` (el cuadro del aviso: `SetHint` lo ajusta al texto con `_hintPadding` y salta de línea a
partir de `_hintMaxWidth`; sin texto se oculta),
`_releaseStar`, `_releaseDrag`, `_releaseHint`, `_bookButton`, `_exitButton` y el diálogo de salida.

**5. Rod**: `StarFisherRod` en `Scene` (o donde se quiera); asignar `_space` = Scene, `_rod`, `_rodTip`,
`_hook`, `_line`, `_hookedStar`, `_castNear`, `_castFar`, `_safeZone`.
`_hookedStarSprite` = `star` (la estrella enganchada no revela cuál es); `_hookedStarByTier` (orden de
`StarRarity`) cambia el diseño cada vez que la recogida revela una calidad más. Asignado en la escena con
`estrella_capturada_gris`, `_verde`, `_azul`, `_morada` y `_amarilla` (Común → Legendaria). `_hookedGlow` se deja sin asignar: el color
de la rareza ya lo dan el propio sprite y el borde de la pantalla. Ajustar
`_restAngle` y `_chargeBackAngle` (signo según hacia dónde mire la caña).

**6. Libro**: con StarFisher.unity abierta, menú **Lutra > StarFisher > Montar libro de colección**
(crea el botón del libro y el panel con el estilo del diálogo de salida, y asigna las referencias;
guardar la escena). Montaje manual equivalente (prefab `StarCollectionBook`):
- Raíz (siempre activa, a pantalla completa) con `StarCollectionBookController` (`_catalog`,
  `_view`) y `StarCollectionBookView`.
- Hijo `Panel` (= `_root` de la vista, **desactivado**): fondo, `CloseButton`, `CounterLabel`, fila de
  filtros (`All` + 5 botones de rareza en orden Común → Legendaria), `ScrollView` cuyo `Content`
  (Vertical Layout Group + Content Size Fitter) es `_listContainer`, `EmptyLabel` y `DetailPanel`
  (desactivado: imagen, nombre, rareza, peso, edad, descripción, frase, veces pescada, botón cerrar).
- Prefab de fila: `Image` de fondo + `StarBookEntryView` (`_icon`, `_rarityStripe`, `_nameLabel`,
  `_subtitleLabel`, `_countLabel`), con Layout Element de altura fija. Asignarlo a `_entryPrefab`.
- Colocar una instancia en el Canvas de StarFisher (paso 3, fila 11) y asignarla a `_book` del
  controller; otra en la pantalla de SafeZone (paso 8).

**7. Registrar en Main**: `MinigameLoader._minigameScenes` → `type = StarFisher`, `sceneName = StarFisher`;
`_minigameDefinitions` → `Core/Data/ScriptableObjects/Minigames/StarFisher.asset` (ajustar
`estimatedTimeSeconds` y el nombre visible).

**8. SafeZone (escena Main)**: con Main.unity abierta, menú **Lutra > Zona Segura > Montar telescopio y
constelación** (zona táctil `Telescope` dentro de `RoomContent`, justo después del último `Background_`,
centro (793, −220), 430×750, con el destello `Sparkle`; y panel `StarSky` dentro de `SafeZoneScreen`, con
su propio Canvas (orden 50) por encima de la barra inferior: fondo de Universo Lutra + `CoverImage`,
velo, `SkyArea`, título, subtítulo y "Volver"; guardar la escena). Es reejecutable. Si se cambia el arte
del fondo, recolocar `Telescope`. **No** poner `StarSky` dentro del objeto `SafeZoneController` (mide
100×100): las versiones anteriores del menú lo hacían; `_fitToScreen` lo corrige en ejecución, pero
mejor volver a lanzar el menú.
Montaje manual anterior (telescopio como objeto):
- Añadir `Telescope.asset` al array `_allItems` de `SafeZoneController` (y darle `previewSprite` y `prefab`).
- En la habitación, un `Button` con el dibujo del libro → `SafeZoneView._starBookButton`.
- En `Panel_ItemContextMenu`, un botón nuevo "Mirar las estrellas" → `_useItemButton` (+ su TMP en
  `_useItemButtonLabel`). Se muestra solo en ítems con interacción.
- Instancia del prefab `StarCollectionBook` dentro de `SafeZoneScreen` (por encima del resto) →
  `SafeZoneController._starBook`.
- Panel `StarSky` a pantalla completa (fondo oscuro, **desactivado**) con `StarSkyView` (`_root` = él
  mismo, `_skyArea` = un hijo a pantalla completa, `_closeButton`, `_titleLabel`) →
  `SafeZoneController._starSky`. Asignar también `SafeZoneController._starCatalog`.

**9. Probar**: sin catálogo el controller usa 5 estrellas de prueba (no se guardan). Para probar
rápido, bajar en el Inspector `waitSeconds` (p. ej. 1-2) y `casts`; para ver rarezas altas, subir
`rarityWeights` de Épica/Legendaria. Para probar el telescopio, bajar el catálogo a pocas
estrellas en una copia del `StarCatalog`.
