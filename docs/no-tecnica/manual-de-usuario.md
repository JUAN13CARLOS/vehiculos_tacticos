# Manual de Usuario — Simulador VVT

Guía práctica para operar el vehículo táctico blindado dentro del simulador.

## 1. Cómo Iniciar una Sesión

1. Abre el proyecto en **Unity (`6000.4.6f1`)** y carga `Assets/Scenes/SampleScene.unity`.
2. Presiona **Play**. Aparecerás directamente dentro de la cabina del blindado.
3. Presiona **`E`** para encender el motor diésel (escucharás el arranque y verás subir las RPM en el tacómetro).
4. Sube a **Primera marcha** con **`Left Shift`** o **`Q`**.
5. Si el freno de mano está activo, libéralo con **`Espacio`** y acelera con **`W`** o **`↑`**.

## 2. Tabla Completa de Controles

### Conducción y Motor
| Tecla | Función |
| :--- | :--- |
| `E` | Encender / apagar motor |
| `W` o `↑` | Acelerar |
| `S` o `↓` | Frenar |
| `A` / `D` o `←` / `→` | Girar volante |
| `Left Shift` o `Q` | Subir marcha (`R → N → 1 → 2 → 3 → 4 → 5`) |
| `Left Ctrl` o `Z` | Bajar marcha (`5 → 4 → 3 → 2 → 1 → N → R`) |
| `Espacio` | Activar / desactivar freno de estacionamiento |

### Cámaras
| Tecla / Acción | Función |
| :--- | :--- |
| `C` | Cambiar entre las 5 vistas (Cabina, Capó, 3.ª Persona, Lateral Ruedas, Aérea) |
| `M` | Activar / desactivar cámara libre con mouse (en vistas externas) |
| Mover Mouse + Rueda | Rotar y hacer zoom cuando la cámara libre está activa |

### Sistemas del Vehículo, Clima y Evaluación
| Tecla | Función |
| :--- | :--- |
| `F` | Encender / apagar luces frontales |
| `1` | Direccional izquierda |
| `2` | Direccional derecha |
| `P` | Activar / desactivar plumillas (limpiaparabrisas) |
| `K` | Activar / desactivar lluvia |
| `H` | Simular falla mecánica para práctica |
| `R` | Reparar el blindaje en campo |
| `Tab` | Mostrar / ocultar la ficha de evaluación final |

## 3. Interpretación del Tablero (`HUD`)

En pantalla verás en todo momento:
- **Tacómetro (`RPM`)** y **Velocímetro (`km/h`)** con **Odómetro**.
- **Marcha actual** en texto claro (`REVERSA`, `NEUTRO`, `PRIMERA` a `QUINTA`).
- **Combustible (`%`)** con alerta de `RESERVA` y **Temperatura del Motor (`°C`)** con alerta `TEMP ALTA`.
- **Presión de Aceite (`BAR`)**, **Batería (`V`)**, **Aire de Frenos (`PSI`)** e **Integridad del Blindaje (`%`)**.
- **Minimapa en vivo** para seguir la ruta y los checkpoints, además de **cámara de retroceso** automática al engranar `REVERSA`.
