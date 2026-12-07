## UNIVERSIDAD DE LAS FUERZAS ARMADAS ESPE-L

## GESTIÓN DE PROYECTOS DE SOFTWARE

## TAREA:

Historias de Usuario Vehículos Tácticos

## INTEGRANTES:

Darwin Joel Guagchinga Lema

Juan Carlos Jacome Guarochico

## DOCENTE:

Ing. Edison Gonzalo Espinosa Gallardo

## NRC:

37776

## PERÍODO:

S-II SEP 26 – FEB 27


## INTRODUCCIÓN

Cuando se arma un proyecto de software, lo primero es tener claro qué necesita de verdad la persona que lo va a usar. En Scrum, esas necesidades se ordenan en el Product Backlog, y una de las formas más sencillas de escribirlas es con historias de usuario: frases cortas, en lenguaje de todos los días, que dicen quién quiere algo, qué quiere y para qué lo quiere.

Este trabajo reúne las historias de usuario del Proyecto VVT, un simulador de vehículo táctico blindado pensado para capacitar a personal militar. Como los usuarios son personas que están aprendiendo a manejar un vehículo pesado, cada historia está contada desde su lugar y describe lo que ven, oyen y sienten dentro de la cabina mientras practican.

El documento tiene tres partes. En el desarrollo se presentan las diez historias, cada una con su prioridad y su estimación en puntos. Después vienen las conclusiones y, al final, la bibliografía que se consultó.

## DESARROLLO

En el marco de la metodología ágil Scrum, el Product Backlog constituye la lista ordenada de los requerimientos funcionales del sistema expresados desde la perspectiva del usuario final.

Para el Proyecto VVT, las siguientes historias de usuario traducen las necesidades operativas del personal militar en capacitación en acciones concretas dentro del simulador, abarcando desde el encendido del vehículo táctico y las maniobras básicas de conducción hasta el reconocimiento de rutas y la evaluación final de desempeño, priorizadas y estimadas según su complejidad técnica.

| ID | Acción | Descripción |
| --- | --- | --- |
| HU- 01 | Encender el vehículo táctico Prioridad: Alta Estimación: 5 pts | Como personal militar en capacitación, quiero girar la llave o accionar el interruptor de encendido eléctrico del blindado para poner en marcha el motor y los sistemas de cabina; al hacerlo, se escucha el sonido de arranque y el motor queda regulando en ralentí, se encienden los testigos de batería y presión de aceite en el tablero, la aguja del tacómetro sube hasta las revoluciones de encendido, el velocímetro permanece en 0 km/h y el volante activa su resistencia hidráulica inicial. |


| ID | Acción | Descripción |
| --- | --- | --- |
| HU- 02 | Acelerar y avanzar Prioridad: Alta Estimación: 8 pts | Como personal militar en capacitación, quiero pisar gradualmente el pedal del acelerador y engranar las marchas de la caja para iniciar el desplazamiento del blindado; al hacerlo, la aguja del tacómetro sube con cada cambio de marcha, el sonido del motor aumenta de tono e intensidad, el velocímetro incrementa progresivamente reflejando el peso e inercia reales del vehículo pesado y el escenario 3D avanza con fluidez y sin retardo visual. |
| HU- 03 | Girar y cambiar de dirección Prioridad: Alta Estimación: 8 pts | Como personal militar en capacitación, quiero girar el volante hacia la izquierda o derecha y activar las luces direccionales para tomar curvas y mantener el rumbo en caminos estrechos; al hacerlo, las ruedas delanteras giran en pantalla, el blindado cambia de trayectoria sintiendo su inercia lateral, el volante devuelve resistencia física proporcional a la velocidad y al tipo de vía, y parpadean los indicadores verdes de direccionales en el tablero. |
| HU- 04 | Frenar y detener el vehículo Prioridad: Alta Estimación: 8 pts | Como personal militar en capacitación, quiero presionar el pedal del freno de servicio para reducir la velocidad y detener el blindado incluso en pendientes pronunciadas; al hacerlo, se encienden las luces rojas traseras de freno, la cabina del vehículo inclina ligeramente su peso hacia adelante por la transferencia de carga, bajan las agujas del velocímetro y del tacómetro hasta 0 km/h y el blindado queda completamente inmóvil sin resbalar. |


| ID | Acción | Descripción |
| --- | --- | --- |
| HU- 05 | Retroceder con el vehículo Prioridad: Media Estimación: 3 pts | Como personal militar en capacitación, quiero engranar la marcha atrás y acelerar suavemente para retroceder o estacionar el blindado en espacios reducidos; al hacerlo, suena de forma intermitente la alarma externa de reversa, se encienden las luces blancas posteriores, se activa la cámara o vista de retroceso en pantalla con líneas guía y el vehículo retrocede de manera controlada y lenta. |
| HU- 06 | Encender luces y limpiar parabrisas Prioridad: Media Estimación: 3 pts | Como personal militar en capacitación, quiero activar los faros frontales y los limpiaparabrisas desde los controles de cabina para mantener la visibilidad cuando oscurece o empieza a llover; al hacerlo, se proyecta el haz de luz de los faros sobre la ruta frente al blindado, se enciende el testigo azul o verde de luces en el tablero y las plumillas se mueven limpiando las gotas de lluvia del parabrisas. |
| HU- 07 | Realizar un reconocimiento de ruta Prioridad: Alta Estimación: 13 pts | Como personal militar en capacitación, quiero recorrer una ruta asignada atravesando distintos tipos de terreno (asfalto, tierra, lodo y piedras) para reconocer la respuesta del blindado en el campo; al hacerlo, cambia el sonido de rodadura de los neumáticos según la superficie, el volante vibra y transmite golpes al pasar por piedras o baches, se levanta polvo o barro alrededor de las ruedas y el minimapa registra cada punto de control superado. |


| ID | Acción | Descripción |
| --- | --- | --- |
| HU- 08 | Detenerse ante una alerta en el tablero Prioridad: Media Estimación: 5 pts | Como personal militar en capacitación, quiero reconocer las luces de advertencia y alarmas sonoras cuando se presenta una falla mecánica para reaccionar a tiempo y detener el blindado de forma segura; al activarse la alerta, se enciende un testigo rojo intermitente en el tablero (como falla de frenos o temperatura), suena una alarma sonora en cabina y el vehículo pierde fuerza o capacidad de frenado obligando a detenerlo con precaución. |
| HU- 09 | Apagar el vehículo táctico Prioridad: Baja Estimación: 2 pts | Como personal militar en capacitación, quiero accionar el freno de estacionamiento y girar la llave de apagado al finalizar la misión para desactivar por completo el sistema del blindado; al hacerlo, se enciende el testigo de freno de mano, se apaga el sonido del motor, las agujas del tacómetro y velocímetro caen a cero, se apagan las luces del tablero y el volante libera toda su resistencia. |
| HU- 10 | Ver el resumen de la práctica Prioridad: Baja Estimación: 3 pts | Como personal militar en capacitación, quiero consultar mi resumen de desempeño al terminar la sesión para conocer qué maniobras realicé bien y qué aspectos debo corregir; al finalizar, se muestra en pantalla una ficha clara con el tiempo total del recorrido, la velocidad máxima y promedio, las alertas o errores cometidos durante la conducción y la calificación final de aprobado o reprobado. |

## CONCLUSIONES

Las diez historias cubren el recorrido completo de una práctica en el simulador: se enciende el vehículo, se maneja, se reconoce una ruta, se reacciona ante una falla, se


apaga y se revisa cómo le fue al conductor. Con esto el equipo ya tiene una base clara para empezar a planificar el trabajo.

En el backlog, cinco historias tienen prioridad alta (HU-01, HU-02, HU-03, HU-04 y HU-07), tres medias y dos bajas, y la suma de estimaciones da 58 puntos. La más grande es el reconocimiento de ruta (HU-07, con 13 puntos), porque junta varios terrenos, vibración en el volante, polvo y barro, y el minimapa. Lo más lógico es construir primero el encendido y las maniobras básicas, que son la base de todo lo demás.

Algo que ayuda mucho es que cada historia dice lo que el usuario debe ver, oír y sentir al hacer la acción: el sonido del motor, los testigos del tablero, la resistencia del volante. Así queda más fácil comprobar después, en las pruebas, si lo construido es lo que se pidió.

Por último, el backlog no es un documento cerrado. Las prioridades y los puntos pueden cambiar a medida que el equipo avance en los sprints y reciba comentarios de quienes prueben el simulador.

## BIBLIOGRAFÍA

Beck, K., Beedle, M., van Bennekum, A., Cockburn, A., Cunningham, W., Fowler, M., …

Thomas, D. (2001). Manifiesto por el desarrollo ágil de software. https://agilemanifesto.org/iso/es/manifesto.html

Cohn, M. (2004). User stories applied: For agile software development. Addison-Wesley.

Cohn, M. (2005). Agile estimating and planning. Prentice Hall.

Schwaber, K., & Sutherland, J. (2020). La Guía de Scrum: La guía definitiva de Scrum, las

reglas del juego. https://scrumguides.org

Wake, B. (2003). INVEST in good stories, and SMART tasks. XP123.

https://xp123.com/invest-in-good-stories-and-smart-tasks/
