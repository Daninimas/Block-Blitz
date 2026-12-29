# Block Blitz

Puzzle de bloques en Unity: se arrastran poliominós a un tablero 8x8 y se limpian filas y columnas completas.
Objetivo actual: mejorar game feel y apartado visual **siguiendo la estructura existente**, sin introducir otra arquitectura.

## Base técnica

- Unity 2022.3.62f2, URP 2D, uGUI + TextMeshPro, DOTween, Input Manager antiguo. Vertical.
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

**Sistemas de gameplay (Board, Desk, Score):**

- **Controller**: clase C# normal que implementa `IController`, con constructor privado y `Builder` anidado. Contiene la lógica.
- **View**: `MonoBehaviour` con referencias serializadas. Contiene lo visual.
- **Model**: envuelve los datos y el estado.
- **Data**: `ScriptableObject` con los valores configurables.

`ActionPhaseManager.LoadAssets()` los construye en orden: Board → Desk → HUD → Score. `UnloadData()` llama a `Destroy()` en cada uno.
`BoardCell` es controller + view sin model. `Polyomino` y `Block` son `MonoBehaviour` creados por factorías.

**Añadir un sistema:** crear Controller/View/Model/Data, serializar View y Data en `ActionPhaseManager`, construirlo en `LoadAssets()` después de aquello de lo que dependa y destruirlo en `UnloadData()`. Comunicarlo con eventos de C#.

**Pantallas:** heredan de `ScreenBase`; el prefab se llama `UI_<Clase>`. Se usan con `ScreenManager.Instance.Show<T>(data)` / `Hide<T>()`.

## Flujo de una jugada

1. `Polyomino.OnDrag` → `Board.HoverByPolyomino`: hover y resaltado de líneas completas.
2. `Polyomino.OnEndDrag` → `Board.PlacePolyominoInLastHoveredPos`.
3. El board marca las celdas y limpia las líneas. **El estado lógico cambia al instante; lo visual va con retardo.**
4. `Board.OnPolyominoPlacedAndScored` → `ScoreController` → `ScoreView`.
5. `Polyomino.OnPolyominoSuccessfullyPlaced` (estático) → `Desk` destruye la pieza, repone si no quedan y comprueba game over.
6. `Desk.OnUnableToPlaceMorePolyominoes` → `ActionPhaseManager` muestra `GameOverScreen` y lanza `OnGameOver` → el board se rellena y se guarda el récord.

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
| Animación de bloque | `Block.cs` |
| Colores | `BlockColorsDirectory.asset` |
| Efectos de celda, partículas | `BoardCellView.cs` + `BoardCell.prefab` |
| Ritmo y orden de la limpieza | `Board.ScoreFullRowsAndColumns` + `BoardData` |
| Feedback de puntos, combos | `ScoreController` / `ScoreView` / `ScoreData` |
| Sensación de arrastre | `Polyomino.cs` + `DeskData` |
| Sonidos | `AudioDirectory.asset` + `AudioManager.PlaySound(id)` |
| Shake, bloom | No existe; el post-proceso está desactivado en las cámaras |

`ScoreController.OnAddedScore` y `OnNewRecordReached` ya se lanzan y no tienen suscriptores: sirven para enganchar feedback.

## Condicionantes al tocar el game feel

- Al soltar, la pieza se destruye y los bloques aparecen desde escala 0 tras `useCellsAnimationStartDelay` (0.1 s) o más: hay un hueco visual.
- `ScoreLine` suena al soltar; la limpieza empieza a verse unos 0.3–0.7 s después, según el tamaño de la pieza.
- Las listas de `OnPolyominoPlacedAndScored` se vacían al terminar el evento: copiarlas si se usan más tarde.
- Una celda ya libre puede seguir mostrando su bloque; una pieza nueva puede ocuparla antes de que acabe la animación.
- `Polyomino.blockContainer` es el Transform raíz del prefab: arrastre, escala y collider comparten objeto. Shake o balanceo necesitan un hijo visual.
- Las duraciones de DOTween están fijas en código, aunque los retardos del tablero estén en `BoardData`.
- Todos los sonidos comparten un `AudioSource`: cambiar el pitch afecta a los que ya suenan.
- Siguen con Animator `UI_GameOverScreen` (y su etiqueta de récord) y el mensaje de récord del HUD. `Block.controller`, `AddedScoreContainer.controller` y sus clips no se usan.

## Problemas conocidos (detectados leyendo el código, sin corregir)

1. Multitouch: las piezas comparten `Board._hoveredCells`; con dos dedos, una puede colocarse en las celdas de la otra.
2. `BoardCellView`: `sortingOrder` sube al resaltar y no se restaura al limpiar la celda.
3. `Board.HoverByPolyomino`: el `(int)` trunca hacia 0 y acepta casi una celda de más por los bordes izquierdo y superior.
4. `Board.IsValidCell` cruza los límites de filas y columnas: solo funciona con tableros cuadrados.
5. `ManagersLoader.OnDisable` usa `+=` en vez de `-=`. `UnloadManagers` nunca lanza `OnUnloaded` y `AudioManager.UnloadData` lanza una excepción (ruta sin uso hoy).
6. Empatar el récord se muestra como récord nuevo. El récord solo se guarda en game over.
7. `Board._interactable` nunca pasa a `false`.
