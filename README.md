# MineriaDeDatos

Juego 2D en Unity y C# donde exploras una mina abandonada, extraes minerales y los vendes para comprar mejores picos y acceder a pisos más profundos.

## Sistema de predicción de minerales

El juego estima qué mineral puedes obtener a partir de dos datos: el **piso** y el **tipo de roca**. Cada combinación tiene una distribución de probabilidades que suma 100 %. Todas las rocas conservan una posibilidad de dar piedra. En los pisos más profundos aparecen resultados como oro, platino y gemas.

Los porcentajes se pueden consultar en el cartel **Probabilidades** de la superficie y en el panel que aparece al acercarse a una roca. Cuando la vida de la roca llega a cero, el juego sortea un entero del 1 al 100 y usa los porcentajes acumulados para decidir qué mineral entregar.

| Roca común del piso 1 | Probabilidad | Tirada |
| --- | --- | --- |
| Piedra | 75 % | 1–75 |
| Carbón | 25 % | 76–100 |

Por ejemplo, una tirada de 82 da carbón. Este modelo usa probabilidades definidas en el código. Los porcentajes se configuran manualmente y el juego no entrena un modelo con partidas anteriores.

- [PrediccionMinerales.cs](Assets/Scripts/Mineria/PrediccionMinerales.cs) contiene las tablas y la lógica del sorteo.
- [MineriaPrimerPiso.cs](Assets/Scripts/Mineria/MineriaPrimerPiso.cs) llama al sorteo al romper la roca y muestra el resultado al jugador.

## Cómo probarlo

1. Abre el repositorio como proyecto en **Unity 6000.6.10f1**.
2. Abre la escena [MapaSuperficie](Assets/Mapas/Superficie/MapaSuperficie.unity), pulsa **Play** y después **Jugar**.
3. Abre **Probabilidades** en la superficie, consulta la ficha de la roca común del piso 1 y cierra el cartel.
4. Acércate a la entrada de la mina y pulsa **E**. Acércate a una roca común y mina con clic o **Espacio**. Al romperla, el aviso muestra el mineral obtenido y la tirada.
