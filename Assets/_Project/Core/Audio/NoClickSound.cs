using UnityEngine;

namespace Lutra.Core.Audio
{
    /// <summary>
    /// Marca un botón (o un contenedor entero) para que no suene el toque de interfaz automático
    /// de AudioManager: p. ej. botones que ya tienen su propio sonido.
    /// </summary>
    [DisallowMultipleComponent]
    public class NoClickSound : MonoBehaviour { }
}
