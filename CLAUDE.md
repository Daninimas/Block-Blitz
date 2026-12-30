# Block Blitz

Puzzle de bloques en Unity: se arrastran poliominós a un tablero 8x8 y se limpian filas y columnas completas.
Objetivo actual: mejorar game feel y apartado visual **siguiendo la estructura existente**, sin introducir otra arquitectura.

## Base técnica

- Unity 6.7 (6000.7.1f1), URP 2D, uGUI + TextMeshPro, DOTween, Input Manager antiguo. Vertical.
- Sin asmdef propios (todo en `Assembly-CSharp`) y sin tests: los cambios se comprueban jugando en el editor.
- **Dar a Play siempre desde `MainMenu`**: los managers persistentes solo existen en esa escena.
- `SceneController.SceneName` se convierte a build index: el orden del enum debe coincidir con Build Settings.

## Carpetas (`Assets/GameAssets/`)

- `Scripts/ActionPhase/`: gameplay (`Board`, `Desk`, `Polyominoes`, `Score`)
- `Scripts/Managers/`: audio, guardado, escenas, inicialización y pantallas
- `Scripts/UI/Screens/`: pantallas concretas
- `Scripts/Tools/`: `Singleton`, `Log`, interfaces y utilidades
- `ScriptableObjects/`: datos configurables
- `Resources/UI/Screens/`: prefabs de pantallas, cargados por nombre

`Assets/Tetris_Asset_Pack` (arte y sonido) y `Assets/Plugins/Demigiant` son de terceros: no modificarlos.

## Arquitectura

**Arranque:** `SceneInitializerBase` → `ManagersLoader` → `IManageable.LoadAssets()` de cada manager, en orden. Cada manager debe poner `initialized = true`.

**Sistemas de gameplay (Board, Desk, CameraEffects, Score, ParticleEffects):**

- **Controller**: clase C# normal que implementa `IController`, con constructor privado y `Builder` anidado. Contiene la lógica.
- **View**: `MonoBehaviour` con referencias serializadas. Contiene lo visual.
- **Model**: envuelve los datos y el estado.
- **Data**: `ScriptableObject` con los valores configurables.

`ActionPhaseManager.LoadAssets()` los construye en orden: Board → Desk → CameraEffects → HUD → Score → ParticleEffects (el último porque escucha a los demás). `UnloadData()` llama a `Destroy()` en cada uno.
`BoardCell` es controller + view sin model. `Polyomino` y `Block` son `MonoBehaviour` creados por factorías.

**Añadir un sistema:** crear Controller/View/Model/Data, serializar View y Data en `ActionPhaseManager`, construirlo en `LoadAssets()` después de aquello de lo que dependa y destruirlo en `UnloadData()`. Comunicarlo con eventos de C#.

**Pantallas:** heredan de `ScreenBase`; el prefab se llama `UI_<Clase>`. Se usan con `ScreenManager.Instance.Show<T>(data)` / `Hide<T>()`.

## Flujo de una jugada

1. `Polyomino.OnBeginDrag` pide permiso a `Desk.TryStartDrag`: solo se arrastra una pieza a la vez. `OnDrag` → `Board.HoverByPolyomino`: hover y resaltado de líneas completas.
2. `Polyomino.OnEndDrag` → `Board.PlacePolyominoInLastHoveredPos`.
3. El board marca las celdas y limpia las líneas. **El estado lógico cambia al instante; lo visual va con retardo.** Si hay líneas, lanza `OnLinesCleared(líneas, retardo)` → `CameraEffects` y `ParticleEffects`. Además lanza `OnBlockPlaced` y `OnBlockCleared` por cada celda → `ParticleEffects`.
4. `Board.OnPolyominoPlacedAndScored` → `ScoreController` → `ScoreView`.
5. `Polyomino.OnPolyominoSuccessfullyPlaced` (estático) → `Desk` destruye la pieza, repone si no quedan y comprueba game over.
6. `Desk.OnUnableToPlaceMorePolyominoes` → `ActionPhaseManager` muestra `GameOverScreen` y lanza `OnGameOver` → el board se rellena. El récord se guarda en cuanto se supera, no aquí.

## Convenciones

- Campos privados `_camelCase`; serializados `camelCase`. Código organizado con `#region`.
- Eventos en `SubscribeEvents()` / `UnsubscribeEvents()`; el primero empieza llamando al segundo, y `Destroy()` desuscribe.
- Usar `Log.Info/Warning/Error/Trace(categoría, mensaje)`, no `Debug.Log`.
- La cuadrícula y las formas se indexan `[fila, columna]`; las posiciones son `Vector2Int(x = columna, y = fila)`.
- Al renombrar un campo serializado, usar `[FormerlySerializedAs]`.
- DOTween: guardar la referencia del tween, hacer `Kill()` antes de relanzarlo y usar `SetLink(gameObject)`.
- Los valores ajustables nuevos van en el `ScriptableObject` Data del sistema.

## Dónde encaja cada mejora

| Mejora | Sitio |
|---|---|
| Animación de bloque | `Block.cs` + `BoardData.blockAnimationData` |
| Colores | `BlockColorsDirectory.asset` |
| Efectos de celda, chispas de línea resaltada | `BoardCellView.cs` + `BoardCell.prefab` |
| Resto de partículas | `ParticleEffects/`: cantidades en `ParticleEffectsData.asset`; aspecto y movimiento en `ParticleEffects.prefab` |
| Ritmo y orden de la limpieza | `Board.ScoreFullRowsAndColumns` + `BoardData` |
| Feedback de puntos, combos | `ScoreController` / `ScoreView` / `ScoreData` |
| Sensación de arrastre | `Polyomino.cs` + `DeskData` |
| Sonidos | `AudioDirectory.asset` + `AudioManager.PlaySound(id)` |
| Shake, bloom | `CameraEffects/` + `CameraEffectsData.asset` + `ActionPhaseVolumeProfile.asset` |

`ScoreController.OnAddedScore` ya se lanza y no tiene suscriptores: sirve para enganchar feedback. `OnNewRecordReached` lanza el confeti y no salta si no había récord previo.

## Condicionantes al tocar el game feel

- Al soltar, `Block.DoPlaceAnimation` muestra los bloques donde estaba la pieza, los encaja en su celda y luego hace un punch escalonado.
- `ScoreLine` suena al soltar y la limpieza se ve después **a propósito**: el audio empieza con un silencio. No cambiar ese retardo (`useCellsAnimation*` y `clearCellsAnimationExtraDelay` de `BoardData`) sin revisar el sonido.
- Las listas de `OnPolyominoPlacedAndScored` se vacían al terminar el evento: copiarlas si se usan más tarde.
- Una celda ya libre puede seguir mostrando su bloque; una pieza nueva puede ocuparla antes de que acabe la animación (`Block.IsHiding`).
- En `Polyomino`, `blockContainer` (raíz) lleva arrastre, escala y collider; `visualContainer` (hijo) es solo para animaciones visuales como la inclinación.
- Las duraciones de bloque, pieza y cámara están en los Data. Las de `ScoreView` siguen fijas en código.
- `ParticleEffectsView` tiene un único `ParticleSystem` por efecto y emite con `Emit()`: no instanciar partículas durante la partida. El HUD es un canvas overlay y siempre las tapa.
- `DOVirtual.DelayedCall` usa por defecto tiempo sin escalar: los bloques al ocultarse y sus partículas deben usar el mismo reloj.
- `UniversalRP.asset` debe seguir en Color Grading Mode **HDR**: en LDR, con el post-proceso activo, esta versión de URP desatura los colores.
- Todos los sonidos comparten un `AudioSource`: cambiar el pitch afecta a los que ya suenan.
- Siguen con Animator `UI_GameOverScreen` (y su etiqueta de récord) y el mensaje de récord del HUD. `Block.controller`, `AddedScoreContainer.controller` y sus clips no se usan.
