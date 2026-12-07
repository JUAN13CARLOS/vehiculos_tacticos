# Arquitectura Técnica — Proyecto VVT

## 1. Principio de Cero Configuración (*Zero-Config Bootstrap*)

El proyecto no depende de prefabs ni jerarquías prearmadas en la escena. Al iniciar el modo **Play**, Unity ejecuta automáticamente `PVVTBootstrapper` mediante el atributo:

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
```

Ubicación: `Assets/Scripts/PVVT/Core/PVVTBootstrapper.cs`.

### Flujo de Inicialización
1. `PVVTBootstrapper` crea el objeto raíz de la simulación y registra los sistemas centrales.
2. `EnvironmentBuilder` genera el terreno montañoso 3D, la pista multi-terreno, las zonas de superficie (`SurfaceZone`), la iluminación, el Skybox y el `Volume` global de post-procesado.
3. `VehicleBuilder` ensambla el chasis blindado 6x6, los `WheelCollider`, las mallas 3D, los amortiguadores articulados, las luces y los espejos retrovisores con cámaras en vivo.
4. `ArmoredVehicleController` conecta el motor, transmisión, dirección, frenos, sistema de daño y telemetría.
5. `VehicleInputReader` captura las entradas del **New Input System** (`Keyboard.current`, `Mouse.current`).
6. `CameraRigController` inicializa la cámara principal (`MainCamera`), el modo por defecto (`CabinFirstPerson`) y la órbita libre.
7. `ProceduralDieselAudio` y `TireSkidmarkManager` inicializan el audio en tiempo real y el *ring-buffer* de huellas.
8. `DashboardHUD` construye la interfaz de usuario (`Canvas` + `uGUI`) con relojes, indicadores, minimapa y ficha de evaluación.

## 2. Configuración Centralizada

Todos los parámetros clave (masas, marchas, límites de velocidad, umbrales de temperatura/combustible, modos de cámara y estados de motor) residen en:
- `Assets/Scripts/PVVT/Core/PVVTConfig.cs`

## 3. Módulos en `Assets/Scripts/PVVT/`

| Carpeta | Responsabilidad |
| :--- | :--- |
| `Core/` | Arranque automático (`PVVTBootstrapper`) y configuración global (`PVVTConfig`) |
| `Vehicle/` | Construcción 3D (`VehicleBuilder`), control y físicas (`ArmoredVehicleController`), huellas (`TireSkidmarkManager`) |
| `Camera/` | Gestión de 5 vistas, órbita libre y vibración/impactos (`CameraRigController`) |
| `Environment/` | Terreno procedural, pista, clima, post-procesado (`EnvironmentBuilder`), texturas (`ProceduralPBRTextures`), superficies (`SurfaceZone`) y props destructibles (`DestructibleProp`) |
| `Input/` | Lectura de teclado y mouse con Unity Input System (`VehicleInputReader`) |
| `Audio/` | Síntesis procedural de motor, rodadura, derrape, freno neumático e impactos (`ProceduralDieselAudio`) |
| `UI/` | Tablero completo, notificaciones *toast*, minimapa, PIP de reversa y ficha final (`DashboardHUD`) |
