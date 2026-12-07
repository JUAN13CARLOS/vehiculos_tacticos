# GUÍA TÉCNICA DE REALISMO EXTREMO EN UNITY 6 + URP 17 (ZERO-CONFIG PROCEDURAL)

> **Propósito de este documento**: Manual técnico completo para que cualquier IA o desarrollador pueda replicar exactamente el nivel de **realismo visual, físico, sonoro e inmersivo** logrado en el proyecto **PVVT (Unity `6000.4.6f1` + URP `17.4.0`)**, 100% por código C# sin depender de escenas prearmadas ni assets externos pesados.

---

## 1. Filosofía Base: Arquitectura Zero-Configuración en Unity 6

Todo el sistema arranca automáticamente al presionar **Play** mediante `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` en `PVVTBootstrapper.cs`:
- Construye entorno (`EnvironmentBuilder.Build()`), vehículo (`VehicleBuilder.Build()`), cámara (`CameraRigController`), audio (`ProceduralDieselAudio`), lector de entrada (`VehicleInputReader` con `UnityEngine.InputSystem`) y HUD (`DashboardHUD`).
- **Ventaja clave para reproducibilidad con IA**: No hay referencias rotas en el Inspector ni prefabs corruptos; cualquier ajuste vive en código versionable.

### Reglas obligatorias de API en Unity 6 (`6000.x`)
1. `Rigidbody`: usar `rb.linearVelocity`, `rb.linearDamping`, `rb.angularDamping` (no `velocity`/`drag`/`angularDrag`).
2. Búsqueda de objetos: `UnityEngine.Object.FindObjectsByType<T>()` (o `FindObjectsSortMode.None`).
3. Entrada: `UnityEngine.InputSystem` (`Keyboard.current`, `Mouse.current`, `InputSystemUIInputModule`).
4. Shaders URP: `Shader.Find("Universal Render Pipeline/Lit")`, `Shader.Find("Universal Render Pipeline/Unlit")` y `Shader.Find("Universal Render Pipeline/Particles/Unlit")`.
5. `ShadowQuality`: calificar explícitamente `UnityEngine.ShadowQuality.All` para evitar ambigüedad con `UnityEngine.Rendering.Universal.ShadowQuality`.

---

## 2. Gráficos Cinematográficos en URP 17 (`PC_RPAsset`, `PC_Renderer`, `Volume` y Cámara)

Uno de los errores más comunes por los que un proyecto Unity se ve "plano" o "de juguete" es dejar la configuración por defecto de URP: sombras cortadas a 50 m, sin MSAA/TAA y sin oclusión ambiental real.

### 2.1. Configuración del Pipeline Asset (`Assets/Settings/PC_RPAsset.asset`)
- `m_MainLightShadowmapResolution: 4096` (sombras nítidas en vehículos, antenas, postes y estructuras).
- `m_ShadowDistance: 200` (en lugar de `50`; evita que las sombras del entorno aparezcan de golpe frente al vehículo).
- `m_ShadowCascadeCount: 4` con `m_SoftShadowsSupported: 1` (`m_SoftShadowQuality: 3`).
- `m_MSAA: 4` (4x Multi-Sample Anti-Aliasing) y `m_SupportsHDR: 1`.
- `m_ReflectionProbeBlending: 1` y `m_ReflectionProbeBoxProjection: 1`.

### 2.2. Oclusión Ambiental en Pantalla (`Assets/Settings/PC_Renderer.asset`)
El `ScreenSpaceAmbientOcclusion` (SSAO) es lo que **pega visualmente las llantas al suelo** y oscurece uniones, bajos del chasis, bases de barreras y costillas de hangares:
- `Intensity: 0.72`
- `DirectLightingStrength: 0.22`
- `Radius: 0.55`
- `Source: 1` (DepthNormals)

### 2.3. Skybox Procedural + Post-Procesamiento (`EnvironmentBuilder.SetupSkyAndPostProcessing`)
```csharp
Shader skyShader = Shader.Find("Skybox/Procedural");
var skyMat = new Material(skyShader);
skyMat.SetFloat("_SunSize", 0.045f);
skyMat.SetFloat("_AtmosphereThickness", 1.1f);
skyMat.SetFloat("_Exposure", 1.15f);
RenderSettings.skybox = skyMat;
RenderSettings.ambientMode = AmbientMode.Skybox;
RenderSettings.fog = true;
RenderSettings.fogMode = FogMode.ExponentialSquared;
RenderSettings.fogDensity = 0.0012f;
DynamicGI.UpdateEnvironment();
```
Y en un `Volume` global (`isGlobal = true`):
- **Tonemapping**: `TonemappingMode.ACES` (respuesta fílmica a luces altas y sol).
- **Bloom**: `threshold = 0.92f`, `intensity = 0.68f`, `scatter = 0.62f` (solo brillan faros HDR, balizas y reflejos especulares).
- **ColorAdjustments**: `contrast = 14f`, `saturation = 10f`.
- **Vignette**: `intensity = 0.18f`, `smoothness = 0.38f`.
- **MotionBlur**: `intensity = 0.26f`, `quality = MotionBlurQuality.High` (vende la sensación de velocidad real a 60–100 km/h).
- **ChromaticAberration**: `intensity = 0.04f` (imperceptible pero aporta óptica de lente real).

### 2.4. Cámara Principal con TAA (`CameraRigController.cs`)
En URP 17 es indispensable agregar `UniversalAdditionalCameraData` a la cámara creada por código:
```csharp
var urpCam = gameObject.AddComponent<UniversalAdditionalCameraData>();
urpCam.renderPostProcessing = true;
urpCam.antialiasing = AntialiasingMode.TemporalAntiAliasing;
urpCam.antialiasingQuality = AntialiasingQuality.High;
```

### 2.5. Reflejos en Tiempo Real sobre la Carrocería (`VehicleBuilder.cs`)
Una `ReflectionProbe` montada sobre el vehículo (`mode = ReflectionProbeMode.Realtime`, `refreshMode = ReflectionProbeRefreshMode.EveryFrame`, `timeSlicing = ReflectionProbeTimeSlicingMode.IndividualFaces`, `resolution = 128`) hace que el blindaje metálico, el vidrio del parabrisas y los espejos reflejen el cielo, montañas y postes en movimiento.

---

## 3. Texturas PBR Procedurales (`ProceduralPBRTextures.cs`)

Incluso usando geometría simple, un material sin mapas de rugosidad ni normales se ve plástico. En `ProceduralPBRTextures.CreatePbrMaterial(...)` se generan en memoria:
1. **Mapa Albedo (`Texture2D`)**: Ruido fractal/granular + variaciones tonales (asfalto con agregado, lodo oscuro, blindaje con placas/remaches, concreto poroso).
2. **Mapa Normal (`Texture2D`, `linear = true`)**: Calculado mediante gradiente de alturas (`dx`, `dy`) codificado en RGB normalizado y asignado a `_BumpMap` con `_BumpScale`.
3. **Parámetros URP Lit**:
   - `_Metallic` y `_Smoothness` ajustados por material (ej. lodo húmedo con `smoothness = 0.82f` para reflejar el cielo; blindaje con `metallic = 0.45f..0.85f`).

---

## 4. Terreno Montañoso 3D Procedural (`EnvironmentBuilder.BuildProceduralTerrain`)

En lugar de usar esferas estiradas para simular colinas, se genera una **malla de terreno real (`96 × 96` vértices, `1100 m × 1600 m`)**:
- Se calcula la distancia transversal desde el corredor de la pista (`distFromRoad`).
- Dentro del corredor (`< 42 m`), una máscara suave (`Mathf.SmoothStep`) mantiene el terreno plano para la vía.
- Fuera del corredor, se suman **3 octavas de `Mathf.PerlinNoise`** para levantar crestas montañosas orgánicas de hasta `~58 m` (y cordillera de cierre al norte).
- Al final se llama a `mesh.RecalculateNormals()` y `mesh.RecalculateBounds()` para que las sombras y la luz solar rasante dibujen relieve real.

---

## 5. Física Vehicular Realista y Tren Motriz (`ArmoredVehicleController.cs` + `PVVTConfig.cs`)

### 5.1. Calibración de Masa, Caja y Torque
Para un vehículo pesado (`14,000 kg`, 6x6):
- **Curva de torque diésel (`EvaluateDieselTorqueFactor`)**: Entrega par máximo entre `35%` y `70%` de RPM (`800–3600 RPM`) y cae hacia el corte.
- **Relaciones de caja completas (`R, N, 1..5`)**: `GearRatios = { -4.40f, 0f, 4.85f, 3.05f, 2.05f, 1.42f, 1.02f }` × `FinalDriveRatio = 4.25f`.
- **Lección crítica de calibración**:
  - Un multiplicador de pérdidas demasiado bajo (ej. `0.42f`) combinado con `wheelDampingRate = 1.2f` hace que el vehículo pierda todo empuje al pasar a 3ra, 4ta y 5ta.
  - Con factor de transmisión **`0.92f`**, `wheelDampingRate = 0.45f` y `linearDamping = 0.018f * _surfaceDrag`, el blindado acelera con fuerza realista en todas las marchas hasta un limitador suave en `96–104 km/h` (y `22–26 km/h` en reversa).

### 5.2. Suspensión 3D Articulada por Cada Rueda (`VehicleBuilder.cs` + `SyncWheelVisuals`)
En `WheelCollider`, la rueda física sube y baja con los baches. Para que se vea mecánicamente real en cámara lateral:
- Se guarda el anclaje superior en el chasis (`SuspensionTopMountsLocal[i]`).
- En cada frame (`SyncWheelVisuals`):
```csharp
Vector3 topWorld = transform.TransformPoint(_build.SuspensionTopMountsLocal[i]);
Vector3 hubWorld = pos; // de _wheels[i].GetWorldPose(out pos, out rot)
Vector3 dir = topWorld - hubWorld;
strut.position = (topWorld + hubWorld) * 0.5f;
strut.up = dir.normalized;
Vector3 sc = strut.localScale;
sc.y = Mathf.Max(0.15f, dir.magnitude) * 0.5f;
strut.localScale = sc;
```
El amortiguador 3D se comprime, estira y pivota exactamente al ritmo de la suspensión real.

### 5.3. Detección de Superficie y Agarre Dinámico (`SampleSurfaceUnderVehicle`)
Cada tramo de pista tiene un componente `SurfaceZone` (`Asphalt`, `Dirt`, `Mud`, `Gravel`) con `GripMultiplier`, `RollingDragMultiplier` y `BumpIntensity`. En `FixedUpdate`, los `WheelHit` ajustan `forwardFriction.stiffness`, `sidewaysFriction.stiffness` y `rb.linearDamping` en tiempo real, además de generar vibración proporcional en el volante 3D de la cabina.

---

## 6. Huellas de Neumáticos y Surcos en Tiempo Real (`TireSkidmarkManager.cs`)

Instanciar `GameObject` por cada marca destruye el rendimiento. La técnica profesional es un **Ring-Buffer de Malla Dinámica (`MaxMarks = 1024`)**:
- Se pre-asignan `vertices`, `normals`, `colors32`, `uvs` y `triangles` una sola vez.
- Para cada una de las 6 ruedas:
  - En **Asfalto**: solo dibuja cuando el deslizamiento (`|forwardSlip| + |sidewaysSlip| > 0.36f`) indica frenada fuerte o derrape (marcas negras).
  - En **Tierra / Lodo / Piedra**: dibuja surcos continuos al rodar (`SpeedKmh > 2.0f`) con color y opacidad propios del terreno.
- Se eleva `hit.normal * 0.018f` para evitar *z-fighting* contra el suelo y se usa shader transparente sin `ZWrite`.

---

## 7. Colisiones, Daño Estructural y Objetos Destructibles (`DestructibleProp.cs` + `ArmoredVehicleController.OnCollisionEnter`)

### 7.1. Errores Críticos de PhysX que se Deben Evitar
1. **Nunca usar `isKinematic = true` en postes rompibles**: En PhysX, un `Rigidbody` cinemático tiene masa infinita en el frame del impacto y frena en seco a un vehículo de 14 toneladas antes de que `OnCollisionEnter` pueda desactivar `isKinematic`.
   - **Solución real**: Usar `isKinematic = false` + un **`FixedJoint`** con `breakForce = 2200f` y `breakTorque = 1200f`. PhysX rompe el *joint* nativamente en el mismo paso físico; el vehículo atraviesa el poste con resistencia realista y `OnJointBreak(float)` apaga la luz del poste y lanza chispas.
2. **Conos y escombros en capa `Ignore Raycast` (`gameObject.layer = 2`)**:
   - `WheelCollider` usa *raycasts* contra la capa `Default` (`0`). Si un cono o una tabla rota queda debajo del chasis en Layer `0`, las ruedas lo pisan como si fuera suelo y el vehículo queda colgado sin tracción. Poniendo conos y escombros (`CrateDebris`) en **Layer 2 (`Ignore Raycast`)**, las ruedas nunca pierden contacto con la pista.
3. **Asistencia 6x6 anti-atasco**: Si menos de 4 ruedas tocan el suelo mientras se acelera a `< 3.5 km/h`, aplicar empuje auxiliar con `AddForce` para que el blindado no quede varado sobre rocas o desniveles.
4. **`ParticleSystem` por código en Unity 6**:
   - Al hacer `go.AddComponent<ParticleSystem>()`, `playOnAwake` viene activo y reproduce el sistema de inmediato, lanzando error si intentas editar `main.duration`.
   - **Solución obligatoria**:
     ```csharp
     var ps = go.AddComponent<ParticleSystem>();
     ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
     var main = ps.main;
     main.playOnAwake = false;
     main.duration = 0.4f;
     ```

### 7.2. Lógica Diferenciada por Tipo de Objeto (`PropKind`)
- `Cone`: 3 partes (base de goma + cuerpo naranja + franja reflectante). `HullDamageScale = 0f` (sale volando sin dañar un blindado de 14 t).
- `BreakablePole`: Postes de alumbrado y señales de distancia con `FixedJoint`. Al romperse, apagan `_EmissionColor` y emiten chispas.
- `BreakableCrate`: Cajas de madera que se astillan (`ShatterCrate`) en 6 tablas con `Rigidbody` en Layer 2 cuando `impactSpeed >= 6.5 m/s`.
- `Barrier` / `Rock` / `Barrel`: Barreras Jersey de `650 kg`, rocas y barriles metálicos que transfieren daño real proporcional a `collision.relativeVelocity.magnitude` (con *cooldown* de `0.40s` entre ticks de daño para evitar drenar 100% en un solo roce).
- **Consecuencias en el vehículo**: Pérdida gradual de potencia (`< 60%` y `< 25%` integridad), activación de fallas en impactos severos, inmovilización a `0%` y reparación en campo con `[R]`.

---

## 8. Espejos Retrovisores Funcionales y 5 Cámaras + Órbita Libre

- **Espejos laterales en vivo (`VehicleBuilder.cs`)**: Dos cámaras dedicadas (`192×256`, `farClipPlane = 140f`) montadas en las carcasas izquierda y derecha apuntando hacia atrás, renderizando en `RenderTexture` aplicadas a quads con `mainTextureScale = new Vector2(-1f, 1f)` para reflejo especular real.
- **Cámara PIP de retroceso**: Se activa solo en `Reversa (R)`.
- **5 modos de cámara (`[C]`) + Órbita con Mouse (`[M]`)**: Cabina 1ra persona (por defecto), Capó táctico, 3ra persona trasera, Lateral ruedas/suspensión y Aérea, más *shake* amortiguado en `CameraRigController` al recibir `ImpactOccurred`.

---

## 9. Audio 100% Procedural Multicapa (`ProceduralDieselAudio.cs`)

Todo sintetizado en el hilo de audio (`OnAudioFilterRead`) usando un `AudioClip.Create` silencioso como portador y un PRNG `xorshift32` *lock-free*:
1. **Arranque (`Cranking`)**: Pulsos de compresión a `~4.4 Hz` + motor eléctrico de arranque (`195 Hz`).
2. **Motor Diésel 6 cilindros (`Running`)**: Frecuencia de encendido `(RPM / 60) * 3` con sub-armónico (`0.5x`), armónicos (`2x`, `3x`), ruido de combustión filtrado y saturación suave `Math.Tanh`.
3. **Rodadura por superficie**: Ruido blanco filtrado con corte dinámico según `SurfaceType` (zumbido en asfalto, pulsos granulares en grava/piedra, tono húmedo en lodo).
4. **Chirrido de neumáticos**: Oscilador modulado (~`720 Hz`) cuando `MaxTireSlip > 0.42f` en asfalto.
5. **Freno neumático (*pssshhh*)**: Envolvente de ruido blanco al activar/liberar el freno de mano o soltar el freno de servicio tras frenar fuerte.
6. **Impactos y colisiones**: Golpe sub-grave (`62–107 Hz`) + crujido metálico disparado por `ImpactOccurred`.

---

## 10. Checklist Rápido para Replicar en Otros Proyectos con IA

1. Configurar `PC_RPAsset` (`4096` sombras, `200 m` distancia, `MSAA 4x`, `HDR`) y `PC_Renderer` (`SSAO` intenso).
2. Activar `UniversalAdditionalCameraData` con `TAA` + `Volume` (`ACES`, `Bloom`, `MotionBlur`, `ChromaticAberration`).
3. Añadir `ReflectionProbe` en tiempo real al vehículo.
4. Generar texturas `Albedo + Normal` procedurales (`ProceduralPBRTextures`) para evitar superficies plásticas.
5. Generar terreno por malla `Mesh` con ruido Perlin multi-octava y `RecalculateNormals()`.
6. Implementar `TireSkidmarkManager` con *ring-buffer* de malla y lectura de `WheelHit`.
7. Usar `FixedJoint` rompibles para postes/señales y **Layer 2 (`Ignore Raycast`)** para conos/escombros.
8. Sincronizar amortiguadores 3D con `WheelCollider.GetWorldPose` y añadir cámaras `RenderTexture` en espejos.
9. Sintetizar audio multicapa (motor + rodadura + derrape + aire + golpes) en `OnAudioFilterRead`.
