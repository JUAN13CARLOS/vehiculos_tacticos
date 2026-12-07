# Estructura de Carpetas del Proyecto

Organización completa del repositorio y sus módulos.

```text
PVVT/
├── README.md                                # Guía principal del proyecto
├── .gitignore                               # Exclusiones de Unity, IDE y carpeta recursos/
├── docs/                                    # Documentación modular del proyecto
│   ├── README.md                            # Índice general de documentación
│   ├── tecnica/                             # Documentación técnica (arquitectura, físicas, gráficos)
│   │   ├── arquitectura.md
│   │   ├── fisicas-y-vehiculo.md
│   │   └── graficos-audio-y-camara.md
│   ├── no-tecnica/                          # Documentación funcional y de usuario
│   │   ├── manual-de-usuario.md
│   │   └── proposito-y-alcance.md
│   └── estructura/                          # Mapas de organización del repositorio
│       └── estructura-de-carpetas.md
├── Assets/
│   ├── Scenes/
│   │   └── SampleScene.unity                # Escena base (arranque automático al dar Play)
│   ├── Settings/                            # Perfiles URP 17 (PC, Mobile, Renderer, Volume)
│   └── Scripts/
│       └── PVVT/                            # Código fuente modular del simulador
│           ├── Audio/
│           │   └── ProceduralDieselAudio.cs
│           ├── Camera/
│           │   └── CameraRigController.cs
│           ├── Core/
│           │   ├── PVVTBootstrapper.cs
│           │   └── PVVTConfig.cs
│           ├── Environment/
│           │   ├── DestructibleProp.cs
│           │   ├── EnvironmentBuilder.cs
│           │   ├── ProceduralPBRTextures.cs
│           │   └── SurfaceZone.cs
│           ├── Input/
│           │   └── VehicleInputReader.cs
│           ├── UI/
│           │   └── DashboardHUD.cs
│           └── Vehicle/
│               ├── ArmoredVehicleController.cs
│               ├── TireSkidmarkManager.cs
│               └── VehicleBuilder.cs
├── Packages/                                # Dependencias de Unity (URP, Input System, uGUI)
├── ProjectSettings/                         # Configuración global del proyecto Unity
└── recursos/                                # (Local, ignorado en Git) Bitácora y notas internas
```

## Criterio de Modularidad

- **`Assets/Scripts/PVVT/`** separa cada dominio en su propia subcarpeta (`Core`, `Vehicle`, `Camera`, `Environment`, `Input`, `Audio`, `UI`) para evitar acoplamiento innecesario.
- **`docs/`** replica esa modularidad separando `tecnica/`, `no-tecnica/` y `estructura/` con un `README.md` como punto de entrada.
- **`recursos/`** queda fuera del control de versiones mediante `.gitignore` para mantener el repositorio limpio de borradores o bitácoras internas de trabajo.
