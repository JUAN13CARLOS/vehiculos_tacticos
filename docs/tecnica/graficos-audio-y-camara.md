# Gráficos URP, Cámaras y Audio Procedural

## 1. Renderizado y Post-Procesado (`EnvironmentBuilder` & `Assets/Settings/`)

- **Render Pipeline**: URP `17.4.0` configurado mediante `PC_RPAsset.asset` y `PC_Renderer.asset`.
- **Sombras y Calidad**: Sombras principales a `4096×4096`, distancia de `180–200 m`, `MSAA 4x` y `SSAO`.
- **Volume Global (`PVVT_PostProcessingVolume`)**:
  - `Tonemapping`: modo `ACES`.
  - `Bloom`: umbral `0.92f`, intensidad `0.68f`.
  - `Vignette`: intensidad `0.18f`.
  - `ColorAdjustments`: contraste `14f`, saturación `10f`.
  - `MotionBlur`: intensidad sutil (`0.04f`, calidad `High`) para conservar sensación de movimiento sin provocar mareo.
  - `ChromaticAberration`: `0.04f`.
- **Texturas PBR Procedurales (`ProceduralPBRTextures.cs`)**: Generación en memoria de mapas albedo, normales y rugosidad sin depender de paquetes externos de texturas.

## 2. Sistema de Cámaras (`CameraRigController`)

- **Anti-Aliasing en Cámara**: `TemporalAntiAliasing` en calidad `High`.
- **5 Modos de Vista (`[C]`)**:
  1. `CabinFirstPerson` (por defecto al iniciar).
  2. `HoodTactical` (capó).
  3. `ChaseThirdPerson` (3.ª persona trasera).
  4. `WheelSuspensionSide` (lateral de ruedas y suspensión).
  5. `AerialTactical` (vista aérea).
- **Órbita Libre (`[M]`)**: Permite rotar la cámara con el mouse y hacer zoom con la rueda en vistas externas.
- **Espejos Retrovisores Reales**: Dos cámaras secundarias (`192×256`) proyectan la vista trasera invertida horizontalmente en los espejos izquierdo y derecho de la cabina.

## 3. Audio Procedural (`ProceduralDieselAudio`)

Toda la síntesis sonora se genera en tiempo real mediante `OnAudioFilterRead`:
- Motor diésel (arranque, ralentí y aceleración proporcional a las RPM).
- Rodadura diferenciada según el tipo de superficie.
- Chirrido de neumáticos por deslizamiento lateral/longitudinal.
- Descarga de válvula neumática al liberar frenos.
- Impactos metálicos proporcionales a la fuerza de colisión.
