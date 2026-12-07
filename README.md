# Proyecto VVT (PVVT) — Simulador de Vehículo Táctico Blindado

Simulador de conducción y operación de un **vehículo táctico blindado 6x6** desarrollado en **Unity 6 (`6000.4.6f1`)** con **Universal Render Pipeline (URP `17.4.0`)**.

El proyecto está diseñado bajo una arquitectura **100% procedural y de cero configuración manual**: al presionar **Play** en Unity, el sistema construye automáticamente el vehículo blindado, el terreno montañoso 3D, la ruta de entrenamiento multi-terreno, los objetos destructibles, el audio diésel procedural, las cámaras y el tablero de instrumentos completo.

---

## Características Principales

- **Vehículo Táctico Blindado 6x6 (`14,000 kg`)**:
  - Motor diésel con arranque eléctrico y *cranking* (`[E]`), caja manual de **6 marchas (`R, N, 1..5`)**, freno de estacionamiento (`[Espacio]`) y dirección hidráulica.
  - Suspensión 3D articulada en las 6 ruedas, huellas de neumáticos dinámicas en asfalto/tierra/lodo/piedra y sistema de integridad de blindaje (`0–100%`) con reparación en campo (`[R]`).
- **Escenario Multi-Terreno y Física Destructible**:
  - Terreno montañoso 3D procedural con ruta de entrenamiento: asfalto, pendiente pronunciada, curvas en tierra, fosa de lodo, grava con baches físicos y 6 checkpoints.
  - Objetos interactivos y destructibles: conos, postes de alumbrado rompibles, cajas militares que se astillan, barreras de hormigón, señales y guardarraíles.
- **5 Vistas de Cámara + Órbita Libre**:
  - Cabina en 1.ª persona (por defecto, con espejos retrovisores en vivo), Capó Táctico, 3.ª Persona, Lateral de Ruedas/Suspensión y Aérea (`[C]`), más órbita libre con mouse (`[M]`).
- **Tablero Integral y Evaluación (`HUD`)**:
  - Tacómetro (`0–4000 RPM`), velocímetro (`0–120 km/h`), odómetro, nivel de combustible, temperatura del motor, presión de aceite, batería, presión de aire de frenos, blindaje, minimapa en vivo, cámara de retroceso (PIP) y ficha de evaluación final (`[Tab]`).
- **Audio Procedural en Tiempo Real**:
  - Síntesis de motor diésel, rodadura según superficie, chirrido de neumáticos, válvula de freno neumático e impactos metálicos mediante `OnAudioFilterRead`.

---

## Requisitos del Entorno

- **Unity**: `6000.4.6f1` (Unity 6)
- **Render Pipeline**: Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.4.0`)
- **Input System**: `com.unity.inputsystem` (`1.19.0`, New Input System activo)
- **UI**: `com.unity.ugui` (`2.0.0`)

---

## Cómo Ejecutar el Simulador

1. Clona este repositorio:
   ```bash
   git clone https://github.com/JUAN13CARLOS/vehiculos_tacticos.git
   ```
2. Abre la carpeta del proyecto en **Unity Hub** con la versión **Unity `6000.4.6f1`**.
3. Abre la escena [Assets/Scenes/SampleScene.unity](Assets/Scenes/SampleScene.unity).
4. Presiona el botón **Play**. No necesitas arrastrar prefabs ni configurar objetos manualmente: [PVVTBootstrapper.cs](Assets/Scripts/PVVT/Core/PVVTBootstrapper.cs) inicializa todo automáticamente.

---

## Controles Rápidos

| Tecla | Acción |
| :--- | :--- |
| `E` | Encender / apagar motor |
| `W` / `↑` | Acelerar |
| `S` / `↓` | Frenar |
| `A` / `D` o `←` / `→` | Girar dirección |
| `Left Shift` / `Q` | Subir marcha (`R → N → 1..5`) |
| `Left Ctrl` / `Z` | Bajar marcha |
| `Espacio` | Freno de estacionamiento |
| `C` | Cambiar vista de cámara (5 modos) |
| `M` | Activar / desactivar órbita libre con mouse |
| `F` | Luces frontales |
| `1` / `2` | Direccional izquierda / derecha |
| `P` | Plumillas (limpiaparabrisas) |
| `K` | Alternar clima (lluvia) |
| `H` | Simular falla mecánica |
| `R` | Reparar blindaje en campo |
| `Tab` | Ver / ocultar ficha de evaluación |

---

## Documentación del Proyecto

La documentación completa está organizada de forma modular dentro de la carpeta [`docs/`](docs/README.md):

- **Documentación Técnica** ([`docs/tecnica/`](docs/tecnica/arquitectura.md)):
  - [Arquitectura y Arranque Zero-Config](docs/tecnica/arquitectura.md)
  - [Físicas, Tren Motriz y Sistema de Daño](docs/tecnica/fisicas-y-vehiculo.md)
  - [Gráficos URP, Cámaras y Audio Procedural](docs/tecnica/graficos-audio-y-camara.md)
- **Documentación No Técnica** ([`docs/no-tecnica/`](docs/no-tecnica/manual-de-usuario.md)):
  - [Manual de Usuario y Controles](docs/no-tecnica/manual-de-usuario.md)
  - [Propósito y Alcance del Simulador](docs/no-tecnica/proposito-y-alcance.md)
- **Estructura del Proyecto** ([`docs/estructura/`](docs/estructura/estructura-de-carpetas.md)):
  - [Estructura de Carpetas y Módulos](docs/estructura/estructura-de-carpetas.md)

> **Nota:** La carpeta `recursos/` se mantiene localmente fuera de Git (incluida en `.gitignore`) para notas internas, bitácoras y documentos de trabajo.
