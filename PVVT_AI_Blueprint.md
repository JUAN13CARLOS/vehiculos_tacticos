# Blueprint Técnico para IA — Simulador Táctico Blindado (Unity 6 + URP + Input System, Cero Configuración Manual)

Este documento describe la arquitectura completa, las tecnologías, las convenciones de API de **Unity 6** y las reglas de implementación necesarias para que cualquier agente de IA pueda generar, desde cero y sin intervención manual en el Editor, un simulador vehicular táctico funcional al presionar **Play** en cualquier escena.

---

## 1. Stack Tecnológico y Entorno Verificado

- **Motor**: Unity 6 (`6000.4.6f1`)
- **Render Pipeline**: Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.4.0`)
- **Entrada**: New Input System (`com.unity.inputsystem` `1.19.0`, con `activeInputHandler: 1` en `ProjectSettings/ProjectSettings.asset`)
- **UI**: Unity UI (`com.unity.ugui` `2.0.0`) con `InputSystemUIInputModule`
- **Lenguaje**: C# (`LangVersion 9.0` en `Assembly-CSharp.csproj`, usar *block-scoped namespaces*)
- **Audio**: Síntesis 100% procedural en tiempo real mediante `OnAudioFilterRead` (sin archivos `.wav` ni `.mp3` externos)
- **Escenario y Vehículo**: Geometría 100% procedural por código usando primitivas de Unity y materiales `"Universal Render Pipeline/Lit"`

---

## 2. Principio de Cero Configuración Manual ("Zero-Setup")

Para que el usuario no tenga que crear `GameObject`s, configurar prefabs ni arrastrar referencias en el Inspector:

1. **Punto de entrada automático**: Usar `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` en una clase estática (`PVVTBootstrapper`).
2. **Idempotencia**: Comprobar al inicio si ya existe `GameObject.Find("PVVT_SimulationRoot")` para evitar duplicados.
3. **Limpieza de escena base**:
   - Si no hay luz direccional (`LightType.Directional`), crear una automáticamente.
   - Desactivar cualquier `Camera` y `AudioListener` preexistente en la escena vacía antes de crear la cámara principal del simulador (evita el warning de múltiples `AudioListener`).
   - Eliminar `EventSystem` previos y crear uno nuevo con `EventSystem` + `InputSystemUIInputModule` (nunca `StandaloneInputModule`).

---

## 3. Reglas Críticas de API para Unity 6 (`6000.4.6f1`)

Para lograr **0 errores** y **0 advertencias de APIs obsoletas (`CS0618`)**:

- **Físicas (`Rigidbody`)**:
  - Usar `rb.linearVelocity`, `rb.linearDamping` y `rb.angularDamping` (NO `velocity`, `drag` ni `angularDrag`).
- **Búsqueda en escena**:
  - Usar `Object.FindObjectsByType<T>()` sin parámetro `FindObjectsSortMode` (en Unity `6000.4.6f1`, `FindObjectsByType<T>(FindObjectsSortMode.None)` marca advertencia `CS0618`).
- **Entrada (`UnityEngine.InputSystem`)**:
  - Leer exclusivamente desde `Keyboard.current` y `Mouse.current` (NO usar `UnityEngine.Input`).
- **Materiales URP**:
  - Usar `Shader.Find("Universal Render Pipeline/Lit")` y asignar `_BaseColor`, `_Smoothness` y `_Metallic`.
  - Para vidrios/parabrisas translúcidos en URP Lit: configurar `_Surface = 1f`, `_Blend = 0f`, `_SrcBlend = SrcAlpha`, `_DstBlend = OneMinusSrcAlpha`, `_ZWrite = 0`, habilitar `_SURFACE_TYPE_TRANSPARENT`, `SetOverrideTag("RenderType", "Transparent")` y `renderQueue = (int)RenderQueue.Transparent`.
- **Audio Procedural (`OnAudioFilterRead`)**:
  - En Unity 6, adjuntar un `AudioSource` con `loop = true`, `playOnAwake = true` y un `AudioClip` silencioso generado por código (`AudioClip.Create(..., false)` + `SetData`) asegura que `OnAudioFilterRead(float[] data, int channels)` se ejecute de forma continua.
  - Sincronizar variables del hilo principal (`Update`) hacia el hilo de audio usando campos `volatile` (`_stateInt`, `_rpm`, `_throttle`) y usar un PRNG propio (*xorshift32*) en el hilo de audio sin asignaciones de memoria.

---

## 4. Estructura Modular (`Assets/Scripts/PVVT/`)

```text
Assets/Scripts/PVVT/
├── Core/
│   ├── PVVTConfig.cs                 # Constantes físicas, marchas, suspensión y pista
│   └── PVVTBootstrapper.cs           # Arranque automático AfterSceneLoad
├── Input/
│   └── VehicleInputReader.cs         # Keyboard.current: pedales progresivos, dirección y eventos
├── Vehicle/
│   ├── VehicleBuilder.cs             # Blindado 6x6 procedural, cabina, volante 3D y WheelColliders
│   └── ArmoredVehicleController.cs   # Estado de motor, caja secuencial (N, 1..5), físicas 14,000 kg
├── Audio/
│   └── ProceduralDieselAudio.cs      # Síntesis procedural de arranque (cranking) y motor diésel
├── Environment/
│   └── EnvironmentBuilder.cs         # Pista recta de 1,500 m, marcas cada 50 m y base militar
├── Camera/
│   └── CameraRigController.cs        # 1ra persona en cabina por defecto + 3ra persona con [C]
└── UI/
    └── DashboardHUD.cs               # Tacómetro, velocímetro, marcha, testigos y botón de encendido
```

---

## 5. Especificación Funcional de Cada Módulo

### 5.1. `PVVTConfig.cs` (Calibración de Vehículo Pesado)
- **Masa**: `14000f` kg, `CenterOfMassOffset = (0, -0.55f, 0.1f)`.
- **Layout 6x6**: Ejes en `Z = { 2.05f, -0.35f, -2.05f }`, semiancho `1.18f`, radio de rueda `0.56f`, ancho `0.38f`.
- **Suspensión firme**: `SuspensionDistance = 0.24f`, `SuspensionSpring = 195000f`, `SuspensionDamper = 26000f`, `SuspensionTargetPosition = 0.48f`.
- **Motor y transmisión**:
  - `IdleRpm = 800f`, `MaxRpm = 3600f`, `TachometerMaxRpm = 4000f`.
  - `CrankingDurationSeconds = 1.15f`.
  - `PeakDieselTorqueNm = 2650f`, `MaxBrakeTorqueNm = 16000f`, `FinalDriveRatio = 4.25f`.
  - `GearRatios = { 0f, 4.85f, 3.05f, 2.05f, 1.42f, 1.02f }` (`N`, `1`, `2`, `3`, `4`, `5`).

### 5.2. `VehicleInputReader.cs` (Controles Progresivos)
- **Encendido**: `[E]` (o clic en el botón del HUD vía `TriggerIgnitionFromUI()`).
- **Acelerador progresivo**: `[W]` / `[UpArrow]` interpolado con `ThrottleApplyRate = 1.55f` y `ThrottleReleaseRate = 2.4f`.
- **Freno de servicio**: `[S]` / `[DownArrow]` interpolado con `BrakeApplyRate = 3.0f`.
- **Dirección hidráulica**: `[A]`/`[D]` o `[LeftArrow]`/`[RightArrow]`. Cuando `_powerSteeringActive == false` (motor apagado), la dirección queda bloqueada/dura; al encender, responde con `HydraulicSteerRate = 2.1f` y retorno progresivo `HydraulicReturnRate = 2.6f`.
- **Caja secuencial**: `[LeftShift]` / `[Q]` sube marcha; `[LeftCtrl]` / `[Z]` baja marcha.
- **Cámara**: `[C]` alterna vista cabina / exterior.

### 5.3. `ArmoredVehicleController.cs` (Tren Motriz y Físicas)
- **Estados (`EngineState`)**: `Off` → `Cranking` (1.15 s) → `Running`.
- **Neutro (`N`)**: Acelerar sube libremente `EngineRpm` entre `800` y `3600` RPM sin aplicar `motorTorque`.
- **Marchas (`1..5`)**:
  - Acopla `EngineRpm` al promedio de `WheelCollider.rpm` multiplicado por `GearRatios[CurrentGear] * FinalDriveRatio` (con deslizamiento de embrague inicial al arrancar).
  - Al subir de marcha, las RPM caen proporcionalmente y vuelven a empujar siguiendo la curva de par diésel (`EvaluateDieselTorqueFactor`).
- **Velocímetro**: `Vector3.Dot(_rb.linearVelocity, transform.forward) * 3.6f`, fijado exactamente a `0f` en reposo.
- **Sincronización visual**: Actualiza las 6 ruedas con `WheelCollider.GetWorldPose` y rota `SteeringWheelPivot` hasta `±420°`.

### 5.4. `ProceduralDieselAudio.cs` (Síntesis en Tiempo Real)
- **`Cranking`**: Pulsos de compresión (~`4.4 Hz`) combinados con tono eléctrico de arranque (`195 Hz` + armónico) y baja frecuencia mecánica.
- **`Running`**: Frecuencia de encendido de 6 cilindros 4 tiempos `firingHz = (rpm / 60.0) * 3.0`, subarmónico (`0.5 * firingHz`), armónicos `2x` y `3x`, ruido blanco filtrado paso-bajo modulado por carga del acelerador y saturación suave `Math.Tanh`.

### 5.5. `VehicleBuilder.cs`, `EnvironmentBuilder.cs` y `CameraRigController.cs`
- **Vehículo**: Casco blindado, glacis frontal inclinado, faldones laterales, cabina con pilares A, divisor central, parabrisas translúcido, tablero físico y volante 3D animado.
- **Entorno**: Pista asfaltada de `1500 m` de largo y `11 m` de ancho, bordillos, líneas viales, postes con `TextMesh` cada `50 m`, hangares, torres de vigilancia y barreras Jersey.
- **Cámara**: Inicia **por defecto en 1ra persona** en `DriverCameraAnchor` con sutil vibración de motor diésel; al presionar `[C]` cambia suavemente a `ExteriorCameraAnchor`.

### 5.6. `DashboardHUD.cs` (Tablero Táctico)
- **Esferas procedurales**: `Texture2D` generada por código con marcas radiales y zona roja (`3200–4000 RPM`) para el tacómetro (`0–4000 RPM`) y velocímetro (`0–120 km/h`), con agujas rotatorias y lectura digital.
- **Indicador de marcha**: Texto grande (`N`, `1`–`5`).
- **Testigos**: `BATERÍA`, `ACEITE` y `MOTOR ON`.
- **Botón interactivo**: Sincronizado con `[E]` mostrando `ENCENDER [E]` / `ARRANCANDO...` / `APAGAR [E]`.
- **Leyenda**: Recuadro discreto en la esquina superior izquierda con todos los controles.

---

## 6. Prompt Recomendado para Replicar con Cualquier IA

Si deseas pedirle a otra IA que construya un módulo similar o amplíe este simulador (por ejemplo, añadir HU-03 reversa, luces tácticas o terreno con pendientes), puedes darle este archivo junto con la instrucción:

> *"Lee `PVVT_AI_Blueprint.md` y sigue exactamente su arquitectura, convenciones de Unity 6 (`6000.4.6f1`), URP Lit, InputSystem (`Keyboard.current`/`Mouse.current`) y patrón `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` sin configuración manual en el Editor. Verifica la compilación en `-batchmode` asegurando 0 errores y 0 advertencias `CS0618`."*
