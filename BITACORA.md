# BITÁCORA DEL PROYECTO — SIMULADOR VVT (PROYECTO VVT)

Registro cronológico de avances técnicos, decisiones de arquitectura y estado del Product Backlog para el simulador de vehículo táctico blindado en **Unity 6 (`6000.4.6f1`)**.

---

## Registro de Avances

### 2026-12-06 — Fase 1: Diagnóstico del Proyecto y Arquitectura Base
- **Inspección del entorno**:
  - Carpeta raíz: `C:\juegosunity\PVVT`
  - Motor: Unity `6000.4.6f1` (`ProjectSettings/ProjectVersion.txt`)
  - Paquetes clave: `com.unity.render-pipelines.universal` (`17.4.0`), `com.unity.inputsystem` (`1.19.0`), `com.unity.ugui` (`2.0.0`)
  - Configuración de entrada verificada: `activeInputHandler: 1` (New Input System activo exclusivamente).
- **Diseño de arquitectura cero-configuración**:
  - Estructura modular en `Assets/Scripts/PVVT/` controlada por `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]`.

### 2026-12-06 — Fase 2: Implementación Inicial de HU-01 y HU-02
- Creación de 9 scripts iniciales en `Assets/Scripts/PVVT/` cubriendo encendido eléctrico, *cranking*, ralentí diésel procedural (`OnAudioFilterRead`), dirección hidráulica con bloqueo, físicas de `14,000 kg`, caja `N, 1..5`, cámara en cabina por defecto y HUD base.
- Documentación de referencia técnica en `PVVT_AI_Blueprint.md` y auditoría contra `Tarea2_Historias_de_Usuario_PVVT (1).md` (10 Historias de Usuario, 58 puntos).

### 2026-12-06 — Fase 3: Implementación Completa HU-01 a HU-10 + Gráficos PBR y Físicas
- Texturas PBR procedurales (`ProceduralPBRTextures.cs`), zonas físicas por superficie (`SurfaceZone.cs`), Skybox procedural + `Volume` global URP (**ACES**, **Bloom HDR**, **Vignette**, **ColorAdjustments**).
- Ruta multi-terreno (asfalto, pendiente de ~11°, curvas en tierra, fosa de lodo reflectante, grava con baches físicos), 6 checkpoints y objetos `Rigidbody` interactivos.
- Caja completa `R, N, 1..5`, faros `SpotLight` con sombras, direccionales, luces de freno/reversa HDR, plumillas 3D, lluvia, cámara PIP de retroceso, minimapa en vivo, simulación de fallas mecánicas y ficha de evaluación final (`HU-10`).

### 2026-12-06 — Fase 4: Limpieza de Git y Subida Inicial a GitHub
- Se creó `.gitignore` estándar de Unity, se limpió el índice de Git (`Library/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.slnx`) y se realizó el primer *push* limpio a `https://github.com/JUAN13CARLOS/vehiculos_tacticos.git` (rama `main`).

### 2026-12-06 — Fase 5: Vistas Múltiples, Órbita Mouse, Tablero Integral y Detalle 3D Realista
- **Cámaras (`CameraRigController.cs`, `VehicleInputReader.cs`)**:
  - 5 vistas ciclando con `[C]`: **Cabina (1ra persona por defecto)**, **Capó Táctico**, **3ra Persona Trasera**, **Lateral Ruedas/Suspensión** y **Aérea**.
  - **Órbita Libre con Mouse** activable con `[M]` en 3ra persona (rotación con mouse + zoom con rueda).
- **Tablero Integral Real (`DashboardHUD.cs`, `ArmoredVehicleController.cs`, `PVVTConfig.cs`)**:
  - Relojes analógicos de **Tacómetro (`0–4000 RPM`)**, **Velocímetro (`0–120 km/h` + Odómetro `km`)**, **Combustible Diésel (`%` + consumo dinámico + testigo `RESERVA`)** y **Temperatura del Motor (`°C` + testigo `TEMP ALTA`)**.
  - Telemetría en vivo de **Presión de Aceite (`BAR`)**, **Batería (`V`)** y **Presión de Aire de Frenos (`PSI`)**.
  - **Indicador textual completo de marcha**: `REVERSA`, `NEUTRO`, `PRIMERA`, `SEGUNDA`, `TERCERA`, `CUARTA`, `QUINTA`.
  - **Notificaciones dinámicas en pantalla (*Toast*)** al activar o desactivar cualquier opción del vehículo o cámara.
- **Modelado 3D Detallado (`VehicleBuilder.cs`, `EnvironmentBuilder.cs`)**:
  - Blindado con casco inferior en V, glacis biselado, parrilla de radiador, ganchos de remolque, torreta táctica con cúpula/visor/cañón, antenas, espejos retrovisores cromados, escape con humo diésel, ejes y amortiguadores visibles, llantas con maza/pernos y palanca de cambios 3D animada en cabina.
  - Entorno con colinas 3D, árboles, postes de iluminación, hangares con costillas estructurales y torres con radar.
- **Verificación**: Compilación en Unity `-batchmode` (`Logs/batch_compile_v3.log`) con **ExitCode 0**, **0 errores** y **0 advertencias**.

### 2026-12-06 — Fase 6: Calibración Dinámica, Sistema de Daño, Objetos Destructibles y Escenario Realista
- **Calibración de Tren Motriz (`ArmoredVehicleController.cs`, `VehicleBuilder.cs`)**:
  - Ajuste de entrega de torque a ruedas (`0.42f` -> `0.92f`), reducción de `wheelDampingRate` (`1.2f` -> `0.45f`) y `linearDamping` (`0.018f * _surfaceDrag`), más limitador realista de velocidad (~96–104 km/h adelante, ~22–26 km/h reversa).
- **Sistema de Colisiones y Daño del Blindado (`ArmoredVehicleController.cs`, `VehicleInputReader.cs`)**:
  - `OnCollisionEnter` calcula energía de impacto, reduce `HullIntegrityPercent` (0–100%), cuenta colisiones, activa pérdida de potencia (`limp mode`) y fallas críticas en choques graves, y permite **reparación en campo con `[R]`**.
- **Física Destructible y Escenario Procedural Realista (`DestructibleProp.cs`, `EnvironmentBuilder.cs`)**:
  - **Terreno montañoso 3D procedural** (`96x96`, ruido Perlin multi-octava) reemplazando colinas esféricas, con sombras `ShadowQuality.All` a 180m.
  - **Conos de 3 partes** que salen volando sin dañar el blindaje; **postes de alumbrado y señales de distancia** que se desprenden, vuelan y apagan su luz al impactar; **cajas militares** que se astillan en tablas voladoras; **barreras Jersey** de hormigón (650 kg), **guardarraíles** en el paso elevado, **árboles sólidos** multicapa, **depósito de combustible** y **búnkeres de sacos de arena**.
- **Inmersión en Cámara, Audio y HUD (`CameraRigController.cs`, `ProceduralDieselAudio.cs`, `DashboardHUD.cs`)**:
  - *Shake* de cámara en colisiones, síntesis procedural de golpes/chispas metálicas en `OnAudioFilterRead` y telemetría de `BLINDAJE (%)` + `[R] Reparar` en el HUD y en la Ficha de Evaluación (`HU-10`).
- **Estabilidad Física y Correcciones Post-Prueba (`DestructibleProp.cs`, `ArmoredVehicleController.cs`, `EnvironmentBuilder.cs`)**:
  - Corrección de `ParticleSystem` de chispas (`StopEmittingAndClear` + `playOnAwake = false` antes de fijar `duration`), postes y señales con `FixedJoint` rompible (`breakForce = 2200f`) en lugar de `isKinematic`, conos y tablas rotas en capa `Ignore Raycast` (Layer 2) para evitar que los `WheelCollider` pierdan tracción, asistencia de tracción 6x6 anti-atasco y *cooldown* de `0.40s` entre ticks de daño.
- **Verificación**: Compilación en Unity `-batchmode` (`Logs/batch_compile_v6.log`) con **ExitCode 0**, **0 errores** y **0 advertencias**.

### 2026-12-06 — Fase 7: Fotorrealismo URP 17, Huellas de Neumáticos, Suspensión Articulada, Espejos Vivos y Audio Multicapa
- **Calidad URP 17 (`PC_RPAsset.asset`, `PC_Renderer.asset`, `EnvironmentBuilder.cs`, `CameraRigController.cs`)**:
  - Sombras principales a **4096×4096** y **200 m** de alcance, **MSAA 4x**, **SSAO** reforzado (`Intensity 0.72`, `Radius 0.55`), **Temporal Anti-Aliasing (TAA)**, **Motion Blur** de alta calidad y **Aberración Cromática** sutil.
- **Huellas de Neumáticos y Surcos (`TireSkidmarkManager.cs`, `ArmoredVehicleController.cs`)**:
  - *Ring-buffer* dinámico de 1024 segmentos que dibuja marcas negras de frenado/derrape en asfalto y surcos de rodadura en tierra, lodo y piedra bajo las 6 ruedas.
- **Suspensión 3D Articulada y Espejos Retrovisores Reales (`VehicleBuilder.cs`, `ArmoredVehicleController.cs`)**:
  - Amortiguadores 3D conectados dinámicamente entre el chasis y los 6 bujes de rueda en movimiento.
  - Cámaras en vivo (`192×256`) proyectadas con inversión horizontal sobre los espejos retrovisores izquierdo y derecho en cabina.
- **Audio Procedural Multicapa (`ProceduralDieselAudio.cs`)**:
  - Síntesis en tiempo real de rodadura según superficie (asfalto, tierra, lodo, piedra), chirrido de neumáticos por deslizamiento y válvula neumática (*pssshhh*) al liberar frenos.
- **Verificación**: Compilación en Unity `-batchmode` (`Logs/batch_compile_v7b.log`) con **ExitCode 0**, **0 errores** y **0 advertencias**.

---

## CONTEXTO IA (Resumen para Continuidad en Nuevas Conversaciones)

> **Lee esta sección primero si estás retomando el proyecto en una nueva conversación.**

1. **¿De qué trata el proyecto?**
   - **Proyecto VVT** (ESPE-L): Simulador de vehículo táctico blindado en Unity para capacitación de personal militar.
   - Backlog completo en `Tarea2_Historias_de_Usuario_PVVT (1).md`: **10 Historias de Usuario (`HU-01` a `HU-10`, 58 puntos)**.

2. **Entorno y Restricciones Obligatorias**
   - **Unity**: `6000.4.6f1` | **URP**: `17.4.0` | **Input System**: `1.19.0` (`activeInputHandler: 1`).
   - **Repositorio**: `https://github.com/JUAN13CARLOS/vehiculos_tacticos.git` (rama `main`, con `.gitignore` para Unity).
   - **Cero configuración manual**: Todo se construye por código al dar **Play** vía `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` en `Assets/Scripts/PVVT/Core/PVVTBootstrapper.cs`.
   - **APIs de Unity 6**: Usar `rb.linearVelocity`/`linearDamping`/`angularDamping`, `UnityEngine.Object.FindObjectsByType<T>()` sin `FindObjectsSortMode`, `UnityEngine.InputSystem` (`Keyboard.current`/`Mouse.current`/`InputSystemUIInputModule`), `Shader.Find("Universal Render Pipeline/Lit")`, `AudioClip.Create` silencioso para `OnAudioFilterRead` y C# `LangVersion 9.0`.
   - **Verificación**: Compilar con `Unity.exe -batchmode -nographics -quit -projectPath "C:\juegosunity\PVVT"` exigiendo `0` errores y `0` advertencias.

3. **Estado Actual (Todo Implementado y Compilando Limpio)**
   - **HU-01 hasta HU-10 completas**, tablero integral real (RPM, velocidad, odómetro, combustible, temperatura, aceite, batería, aire, integridad de blindaje), 5 vistas de cámara (`[C]`) + órbita con mouse (`[M]`), notificaciones *toast*, marcha en texto completo, audio procedural multicapa (diésel, rodadura, derrape, freno neumático, impactos), URP 4096/TAA/SSAO/Motion Blur, huellas de llantas en vivo, suspensión 3D articulada, espejos retrovisores reales, terreno montañoso 3D procedural, objetos destructibles y reparación en campo (`[R]`).
   - Guía técnica adicional en `PVVT_AI_Blueprint.md`.
