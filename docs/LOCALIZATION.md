# Localización

Español (referencia) e inglés. Sistema propio: una tabla CSV, `Loc` en el código y `LocalizedText` en las escenas.

## Piezas

| Pieza | Qué hace |
|---|---|
| `Assets/Resources/Localization/Strings.csv` | Todos los textos: `key;es;en;context`. `context` es una nota para quien traduce |
| `Loc` (`Core/Localization`) | Textos en el idioma actual: `T`, `Plural`, `Culture`, `For(idioma)` (otro idioma sin cambiar el de la app) |
| `Localizer`, `LocalizationTable`, `Languages` | Clases puras con tests: un idioma concreto, lectura del CSV, idiomas y su formato de fechas |
| `LocalizedText` (`UI/Components`) | Texto fijo de escena o prefab: clave → texto. No ponerlo en textos que escribe el código |
| `EventBus.OnLanguageChanged` | Se emite al cambiar de idioma; quien pinte con `Loc.T` y pueda estar visible debe repintarse |
| `SettingsManager.ApplyLanguage` | Decide el idioma: el elegido en Ajustes o, si no ha elegido, el del móvil |

## Uso

```csharp
Loc.T("common.cancel")                                  // Cancelar
Loc.T("home.hello", ("name", profile.Name))             // "Hola, {name}"
Loc.T("stats.mean", ("m", 3.5f), ("d", date))           // "Media {m:0.0} el {d:d MMM}"
Loc.Plural("units.days", days)                          // units.days.one / units.days.other, número en {n}
```

- Claves en inglés y minúsculas: `pantalla.elemento` (`settings.delete.confirm`). Compartidas: `common.*`, `units.*`, `emotion.*`.
- Nombres de enums: `emotion.ToDisplayName()` para mostrar, `emotion.LocKey()` para la clave.
- Formatos propios en los datos: `{fecha:short}` ("9 sep") y `{nombre:lower}` (en mitad de una frase).
- Texto que se guarda en la base de datos (recompensas y notificaciones): `StoredText.Of("reward.diary.title")`, `StoredText.Plural(...)`, nunca `Loc.T`.
- Asignar los textos al enfocar o abrir la pantalla, no una sola vez en `Awake`: el idioma puede cambiar.
- Frases enteras en la tabla, nunca trozos unidos en el código: el orden cambia de un idioma a otro.
- No guardar en base de datos textos traducidos: guardar claves o valores de enum.
- Al añadir un texto se rellenan los dos idiomas (lo exigen los tests).

## Editar la tabla

Se abre con Excel (separador `;`). Guardar **siempre** como *CSV UTF-8*; si no, se rompen las tildes (hay un test que lo detecta). `\n` es un salto de línea. Un texto con `;` va entre comillas (Excel las pone solo). Después: *Lutra > Localización > Recargar tabla de textos*.

## Tests (`LocalizationTests`)

Fallan si hay claves repetidas, textos sin traducir, datos `{x}` o etiquetas distintos entre idiomas, plurales incompletos, o claves usadas en código, escenas o prefabs que no están en la tabla.

## Probar

*Lutra > Localización > Vista previa*: **Inglés** o **Pseudoidioma** (español alargado un 40 % entre corchetes: lo que salga sin corchetes no está localizado; lo que se corte no cabrá). Dura hasta cerrar el editor.

`Languages.Released` son los idiomas que se ofrecen: español e inglés. Sin idioma elegido en Ajustes manda el del móvil; si no es ninguno de los dos, inglés.

## Fases

1. **Hecha (2026-12-26):** sistema, tabla inicial, tests y menús.
2. **Hecha (2026-12-26):** 206 textos fijos en 4 escenas. Ningún prefab tiene textos fijos: los escribe el código.
3. **Hecha (2026-12-26):** todos los textos del código salvo los de las fases 4 y 5.
4. **Hecha (2026-12-26):** estrellas, objetos de la Zona Segura y minijuegos (clave a partir de su id).
5. **Hecha (2026-12-26):** informe (PDF, CSV), WHO-5, diccionario del diario, consentimiento y email de recuperar contraseña.
6. **Hecha en código (2026-12-26):** repaso del inglés e inglés en `Languages.Released`. Pendiente: repaso visual en Unity y revisión humana del consentimiento inglés.

## Localizar los textos de una escena (fase 2)

Con la escena abierta (`Main`, `BreathJump`, `FruitNinja` y `StarFisher`; `Beatmaker` no tiene), *Lutra > Localización > Localizar textos de la escena abierta* pone `LocalizedText` según `Core/Localization/Editor/SceneTexts.csv`. No guarda la escena, se deshace con Ctrl+Z y se puede repetir. Si un texto se ha editado, no lo toca y lo avisa en la consola.

Desde entonces el texto se cambia **en la tabla**: lo que se escriba en el Inspector lo pisa `LocalizedText` al ejecutar. Un texto fijo nuevo: añadir su clave a la tabla y el componente a mano.

No se localizan a propósito: "Lutra", "Español", "English" y el modo oscuro (desactivado).

## Estrellas, objetos y minijuegos

| Asset | Claves | En el código |
|---|---|---|
| `StarDefinition` | `star.{starId}.name/weight/age/description/phrase` | `star.Name`, `star.Weight`… |
| `SafeZoneItem` | `item.{itemId}.name` (y `.interaction` si tiene botón propio) | `item.Name`, `item.InteractionText` |
| `MinigameDefinition` | `minigame.{tipo}` y `minigame.{tipo}.description` | `def.Name`, `def.Description` |

Usar siempre las propiedades en mayúscula, no los campos del asset (`displayName`…): esos son solo la reserva para un asset que aún no está en la tabla. **Para cambiar un texto hay que cambiarlo en la tabla y en el asset**; un test avisa si no coinciden.

Los nombres de las estrellas son nombres propios y no se traducen. Los packs y loops de Beatmaker ya tienen nombre en inglés y no pasan por la tabla. `RewardDefinition.displayName` tampoco (no hay ninguna): al crear la primera, darle clave.

## Casos especiales

- **Motivos del check-in** (`MotiveTags`): "Trabajo", "Otros"… son la clave guardada y no se traducen; lo que se ve sale de `DisplayName`.
- **Notificaciones** (`AppNotification.Title/Body`): se guardan con `StoredText` (clave + datos) y se muestran con `StoredText.Render`. Las guardadas antes, ya redactadas en español, las reconoce y traduce `LegacyNotificationText`. Los avisos del móvil ya programados se reprograman al cambiar de idioma en Ajustes.
- **WHO-5** (`who5.item.*`, `who5.option.*`): texto oficial de la OMS (inglés, edición de 2024; español, su traducción de 1998 con formas "/a"). No reescribirlo.
- **Diario**: `DiaryLexicon_es.txt` y `DiaryLexicon_en.txt`; `DiaryLanguageDetector` elige según el idioma de cada entrada, no el de la app.
- **Consentimiento** (`consent.*`): el inglés está **pendiente de revisión humana**. Se guarda en qué idioma se aceptó (`consentLanguage`). Si cambia el texto, subir `ConsentGate.CurrentVersion`.
- **Email de recuperar contraseña**: lo envía Firebase en el idioma de la app (`FirebaseAuth.LanguageCode`).
- **Informe** (`report.*`, `csv.*`): en el idioma de la app, con opción de cambiarlo en el panel de exportar. Quien lo genera usa el `Localizer` que recibe, **nunca `Loc.T` ni `ToDisplayName()`**. Los CSV traducen nombres de archivo, columnas y códigos; emociones, minijuegos y aficiones van con su código en inglés en los dos idiomas.
- **Ayuda**: mantener 024 (indicando que es de España) y 112, y un texto general para otros países.
- **Aficiones**: las casillas del registro (`hobby_label.*`) y `HobbyType.ToDisplayName()` usan palabras distintas ("Leer" / "Lectura"); pendiente decidir si se unifican.
- **Fuente**: a `cheeseusauceu SDF` le faltan `–`, `—` y `…`: comprobar cómo se ven.
