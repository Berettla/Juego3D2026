# Juego3D2026

Evaluación Sumativa N°04: Proyecto 3D – Interacción Avanzada, UI y Escenarios Conectados
Desarrollo de Video Juegos (TILE22), INACAP

**Integrantes:** Agustín Inzunza y Yordy Montecino
**Motor:** Unity 6000.2.3f1 (Universal 3D / URP)
**Escena principal:** `Assets/Scenes/SampleScene`

## Descripción

Un robot explorador recorre dos escenarios conectados recogiendo monedas antes de que se acabe el tiempo. Al juntar todas las monedas del primer escenario se abre una compuerta hacia el segundo, el **Volcán**. Se gana al recolectar las 22 monedas de ambos escenarios. Se pierde al quedarse sin vidas o sin tiempo.

## Controles

- **Flechas o WASD:** mover
- **Espacio:** saltar (solo apoyado en una superficie)
- **Esc o P:** pausa

## Cómo se cumple cada requisito

| Requisito | Implementación |
|---|---|
| **A. Obstáculos estáticos y dinámicos** | Estáticos: muros, pasarelas angostas y estrechamientos con colisiones. Dinámicos con movimiento continuo: barra giratoria (escenario 1), cruz giratoria, 2 bloques que patrullan y 2 pistones (escenario 2). También hay 3 plataformas que caen al pisarlas y una pista de hielo. Además: 4 cañones que disparan balas periódicas (pista de hielo y puente del escenario 1, y plataformas de piedra del Volcán) y 2 enemigos perseguidores: un slime que salta y un golem de lava. |
| **B. Vidas, daño y checkpoints** | El jugador parte con 3 vidas. Pierde 1 al tocar un obstáculo peligroso (incluidas las balas y los enemigos), la lava o caer al vacío, y reaparece en el último checkpoint con la velocidad en cero. Hay 5 checkpoints. Con 0 vidas se activa la derrota. |
| **C. Dos escenarios conectados** | El escenario 2 (Volcán) tiene otra geometría, materiales oscuros, lago de lava, luces anaranjadas y 12 monedas nuevas. Una compuerta lo bloquea hasta recoger las 10 monedas del escenario 1. Al entrar se actualiza el checkpoint y cambian el cielo, la luz y la niebla. |
| **D. Temporizador y bonificadores** | Cuenta regresiva de 2:30 que activa la derrota al llegar a 0. Hay 3 esferas celestes que suman 15 segundos cada una. |
| **E. HUD con TextMeshPro** | Monedas recolectadas sobre el total (con aviso de apertura del escenario 2), vidas en corazones y tiempo en formato mm:ss. El Canvas se adapta a la resolución (Scale With Screen Size). |
| **F. Pantallas de victoria y derrota** | Panel oculto durante el juego que aparece al ganar o perder, con el mensaje y el resumen de monedas por escenario. El juego se detiene de fondo y el botón **Reiniciar** vuelve a empezar la partida. |

## Scripts

| Script | Función |
|---|---|
| `GameManager` | Estado de la partida: vidas, checkpoints, tiempo, monedas, compuerta, HUD, pausa, sonidos y paneles de fin. |
| `movimiento` | Control del jugador (modo personaje o pelota), salto, caída al vacío, recolección y daño. |
| `AnimacionPersonaje` | Animación por código del robot: caminar, saltar, respirar y celebrar. |
| `CamaraController` | Cámara que sigue al jugador y se sacude al recibir daño. |
| `Checkpoint` | Punto de reaparición al pasar por él. |
| `Compuerta` | Acceso al escenario 2 que se abre al completar el escenario 1. |
| `Peligro` | Marca un obstáculo o la lava como dañino. |
| `ObstaculoPatrulla` / `BarraGiratoria` | Movimiento continuo de los obstáculos dinámicos. |
| `PlataformaCaediza` | Plataforma que cae al pisarla y reaparece. |
| `BonusTiempo` | Ítem que suma segundos al temporizador. |
| `MonedaAnimada` | Monedas que giran y flotan. |
| `GeneradorSonidos` | Genera por código los efectos de sonido (no usa archivos de audio). |
| `Canon` / `Bala` | Cañones que disparan balas cada cierto tiempo, solo mientras la partida está activa. Las balas avanzan en línea recta, desaparecen solas y quitan una vida al tocar al jugador. |
| `EnemigoPerseguidor` / `AnimacionEnemigo` | Enemigos que persiguen al jugador dentro de una zona limitada y vuelven a su origen si este se aleja. El slime avanza a saltos reales y el golem de lava camina con balanceo y brillo pulsante. |

Las herramientas del menú **Juego** (`Assets/Scripts/Editor`) se usaron para construir la escena: escenario 2, compuerta, checkpoints, obstáculos, monedas, HUD, cielo, cámara, personaje y forma de las monedas.

## Recursos externos

Cielos HDRI de [Poly Haven](https://polyhaven.com) (licencia CC0): *Kloofendal 48d Partly Cloudy* y *The Sky is on Fire*. Se guardan con Git LFS, así que hay que tener Git LFS instalado para descargarlos.

## Cómo abrirlo

1. Clonar el repositorio con Git LFS instalado (`git lfs install`).
2. Abrir el proyecto con Unity 6000.2.3f1 desde Unity Hub.
3. Abrir la escena `SampleScene` y presionar Play.
