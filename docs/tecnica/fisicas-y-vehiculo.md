# Físicas, Tren Motriz y Sistema de Daño

## 1. Dinámica del Vehículo (`ArmoredVehicleController` & `VehicleBuilder`)

- **Masa y Estabilidad**: El vehículo utiliza un `Rigidbody` de `14,000 kg` con `RigidbodyInterpolation.Interpolate` para movimiento suave entre pasos de física (`FixedUpdate`).
- **Tracción 6x6**: Tres ejes (delantero, medio y trasero) con `WheelCollider` independientes y asistencia de tracción anti-atasco.
- **Transmisión**: Caja manual con **Reversa (`R`)**, **Neutro (`N`)** y **5 marchas adelante (`1` a `5`)**.
  - Velocidad máxima aproximada adelante: ~`96–104 km/h`.
  - Velocidad máxima en reversa: ~`22–26 km/h`.
- **Suspensión 3D Articulada**: Cada una de las 6 ruedas cuenta con amortiguadores visuales conectados dinámicamente entre el chasis y el buje de la rueda según la compresión real del `WheelCollider`.

## 2. Interacción con Superficies (`SurfaceZone` & `TireSkidmarkManager`)

- `SurfaceZone.cs` define zonas físicas diferenciadas: asfalto, tierra, lodo y grava/piedra, modificando el agarre y la resistencia al avance.
- `TireSkidmarkManager.cs` mantiene un *ring-buffer* de **1024 segmentos** para dibujar marcas de frenado/derrape en asfalto y surcos de rodadura en terrenos blandos bajo las 6 ruedas.

## 3. Daño del Blindaje y Props Destructibles (`DestructibleProp`)

- **Colisiones**: `OnCollisionEnter` evalúa la energía del impacto y reduce `HullIntegrityPercent` (`0–100%`) con un *cooldown* de `0.40s` entre eventos de daño.
- **Consecuencias**: Impactos graves activan pérdida de potencia (*limp mode*) y fallas mecánicas simulables. La tecla `R` permite realizar una reparación en campo.
- **Entorno Destructible**:
  - Conos ligeros y tablas de cajas astilladas pasan a la capa `Ignore Raycast` (Layer 2) para no interferir con el raycast de los `WheelCollider`.
  - Postes y señales utilizan `FixedJoint` rompible (`breakForce = 2200f`) para desprenderse de forma física al ser golpeados.
