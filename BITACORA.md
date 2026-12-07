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
  - Se definió una estructura modular en `Assets/Scripts/PVVT/` controlada por `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` para construir escena, iluminación, vehículo, audio, cámara y HUD automáticamente al presionar **Play**.

### 2026-12-06 — Fase 2: Implementación Inicial de HU-01 y HU-02
- Se crearon **9 scripts C#** iniciales en `Assets/Scripts/PVVT/` cubriendo encendido eléctrico, *cranking*, ralentí diésel procedural (`OnAudioFilterRead`), dirección hidráulica con bloqueo, físicas de `14,000 kg`, caja `N, 1..5`, cámara en cabina por defecto y HUD base.
- Se verificó la compilación en Unity `-batchmode` eliminando advertencias `CS0618` de `FindObjectsSortMode`.
- Se documentó la guía técnica en `PVVT_AI_Blueprint.md` y se auditó el backlog completo en `Tarea2_Historias_de_Usuario_PVVT (1).md` (10 Historias de Usuario, 58 puntos).

### 2026-12-06 — Fase 3: Implementación Completa HU-01 a HU-10 + Gráficos PBR y Físicas
- **Nuevos scripts y mejoras mayores**:
  - `Environment/ProceduralPBRTextures.cs`: Generación procedural de mapas Albedo y Normal Maps para blindaje metálico, asfalto, llantas, tierra, lodo húmedo reflectante y grava.
  - `Environment/SurfaceZone.cs`: Propiedades físicas por superficie (agarre, arrastre de rodadura e intensidad de baches).
  - `Environment/EnvironmentBuilder.cs`: Skybox procedural, `Volume` global URP (**ACES Tonemapping**, **Bloom HDR**, **Vignette**, **ColorAdjustments**), ruta multi-terreno con rampa de pendiente ~11°, curvas en tierra, fosa de lodo, baches de piedra, 6 checkpoints y objetos físicos (`Rigidbody`: conos, cajas, barriles, rocas).
  - `Vehicle/VehicleBuilder.cs`: `ReflectionProbe` en tiempo real, faros `SpotLight` con sombras, luces traseras HDR (freno, reversa, direccionales), plumillas 3D animadas, cámara PIP de retroceso y partículas de lluvia/polvo.
  - `Vehicle/ArmoredVehicleController.cs` & `Input/VehicleInputReader.cs`: Caja completa `R, N, 1..5`, direccionales `[1]/[2]`, faros `[F]`, plumillas `[P]`, lluvia/atardecer `[K]`, freno de mano `[Espacio]`, fallas mecánicas `[H]`, cámara `[C]` y resumen `[Tab]`.
  - `Audio/ProceduralDieselAudio.cs`: Síntesis de motor diésel, ruido de rodadura por superficie, alarma de reversa y alarma de falla en cabina.
  - `UI/DashboardHUD.cs`: Tacómetro, velocímetro, marcha, direccionales, 6 testigos, cámara PIP de retroceso con líneas guía, minimapa en vivo y ficha de evaluación final (`HU-10`).
- **Verificación**: Compilación limpia en Unity `-batchmode` (`Logs/batch_compile_full.log`) con **ExitCode 0**, **0 errores** y **0 advertencias**.

### 2026-12-06 — Fase 4: Control de Versiones (Git / GitHub)
- Se limpió el índice de Git que contenía archivos temporales de Unity (`Library/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.slnx`), se creó `.gitignore` estándar para Unity y se preparó la subida limpia a `https://github.com/JUAN13CARLOS/vehiculos_tacticos.git`.

---

## Plan Siguiente: Mejoras de Realismo Visual, Cámaras y UX en Pantalla (Pendiente)

Requerimientos solicitados por el usuario para la siguiente iteración:
1. **Más vistas y cámara orbital con mouse**:
   - Múltiples ángulos de cámara (cabina 1ra persona, capó/parachoques, seguimiento trasero, lateral de suspensión, vista aérea/táctica).
   - Opción activable por tecla para **mover la cámara libremente con el mouse** cuando se esté en 3ra persona.
2. **Notificaciones en pantalla (Toast / Feedback visual)**:
   - Mostrar un aviso claro en pantalla cada vez que se active o desactive una opción (ej. *"FAROS ENCENDIDOS"*, *"FRENO DE MANO ACTIVADO"*, *"CÁMARA LIBRE CON MOUSE: ON"*).
3. **Indicador textual explícito de marcha**:
   - Además de la letra/número (`R`, `N`, `1`–`5`), mostrar en una zona clara del HUD el nombre completo de la marcha actual (`REVERSA`, `NEUTRO`, `PRIMERA`, `SEGUNDA`, `TERCERA`, `CUARTA`, `QUINTA`).
4. **Salto de realismo visual 3D (menos "juego", más fotorrealismo)**:
   - Rediseñar/detallar mucho más el vehículo blindado (geometría compuesta realista: chasis escalonado, torreta/escotilla, espejos retrovisores, antenas, parrilla frontal, guardabarros, ejes/suspensión visibles, interior de cabina detallado con consola y relojes 3D).
   - Mejorar drásticamente la pista, vegetación/rocas, edificios militares detallados, señalética y objetos físicos del entorno.

---

## CONTEXTO IA (Resumen para Continuidad en Nuevas Conversaciones)

> **Lee esta sección primero si estás retomando el proyecto en una nueva conversación.**

1. **¿De qué trata el proyecto?**
   - **Proyecto VVT** (ESPE-L): Simulador de vehículo táctico blindado en Unity para capacitación de personal militar.
   - Backlog completo en `Tarea2_Historias_de_Usuario_PVVT (1).md`: **10 Historias de Usuario (`HU-01` a `HU-10`, 58 puntos)**.

2. **Entorno y Restricciones Obligatorias**
   - **Unity**: `6000.4.6f1` | **URP**: `17.4.0` | **Input System**: `1.19.0` (`activeInputHandler: 1`).
   - **Cero configuración manual**: Todo se construye por código al dar **Play** vía `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` en `Assets/Scripts/PVVT/Core/PVVTBootstrapper.cs`.
   - **APIs de Unity 6**: Usar `rb.linearVelocity`/`linearDamping`/`angularDamping`, `Object.FindObjectsByType<T>()` sin `FindObjectsSortMode`, `UnityEngine.InputSystem` (`Keyboard.current`/`Mouse.current`/`InputSystemUIInputModule`), `Shader.Find("Universal Render Pipeline/Lit")`, `AudioClip.Create` silencioso para `OnAudioFilterRead` y C# `LangVersion 9.0`.
   - **Verificación**: Compilar con `Unity.exe -batchmode -nographics -quit -projectPath "C:\juegosunity\PVVT"` exigiendo `0` errores y `0` advertencias.

3. **¿Qué ya está hecho y funcionando?**
   - **HU-01 hasta HU-10 implementadas** y compilando limpio (`0` errores / `0` advertencias) en `Assets/Scripts/PVVT/`.
   - Cámara inicia por defecto en **1ra persona dentro de la cabina** (`[C]` alterna a 3ra persona).
   - Incluye PBR procedural, `ReflectionProbe`, `Volume` URP (ACES + Bloom), ruta multi-terreno, objetos físicos, PIP de reversa, minimapa y evaluación final.
   - Guía técnica adicional en `PVVT_AI_Blueprint.md`.

4. **¿Qué falta por hacer en la siguiente iteración?**
   - Implementar las 4 mejoras solicitadas por el usuario en la sección **Plan Siguiente** (múltiples ángulos de cámara + órbita con mouse en 3ra persona, notificaciones en pantalla al activar/desactivar opciones, texto completo de marcha `PRIMERA`/`SEGUNDA`/`NEUTRO`/`REVERSA` y modelado 3D mucho más detallado y realista del blindado, pista y entorno).
