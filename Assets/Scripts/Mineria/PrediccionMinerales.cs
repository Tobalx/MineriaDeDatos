using UnityEngine;

// Modelo de predicción del mineral según el piso y la roca.
public static class PrediccionMinerales
{
    // Configuración de una roca. El constructor guarda los datos que leerá el sistema de minería.
    internal readonly struct DatosRoca
    {
        public readonly int X, Y, Sprite, Vida, Potencia;
        public readonly string Nombre;
        public readonly int[] Probabilidades;

        public DatosRoca(int x, int y, int sprite, string nombre, int vida, int potencia, params int[] probabilidades)
        {
            X = x;
            Y = y;
            Sprite = sprite;
            Nombre = nombre;
            Vida = vida;
            Potencia = potencia;
            Probabilidades = probabilidades;
        }
    }

    // Las filas están agrupadas por piso, de la superficie hacia el fondo.
    // Después de la potencia del pico van los porcentajes, en este orden:
    // piedra, carbón, cobre, hierro, oro, platino y gema.
    // Cada fila suma 100 y conserva una probabilidad de obtener piedra.
    // Cada new(...) sigue el orden: columna, fila, imagen, nombre, vida, potencia mínima y porcentajes.
    internal static readonly DatosRoca[][] Pisos = {
        new DatosRoca[] {
            // Piso 1. Ejemplo: la roca común tiene 30 de vida, requiere potencia 1 y da 75 % piedra o 25 % carbón.
            new(5, 18, 0, "Roca común", 30, 1, 75, 25),
            new(6, 16, 1, "Veta de carbón", 40, 1, 30, 70),
            new(11, 12, 2, "Veta de cobre", 60, 2, 20, 35, 45),
            new(20, 15, 3, "Veta de hierro", 90, 3, 5, 15, 35, 45)
        },
        new DatosRoca[] {
            // Piso 2. En la veta de oro, el 0 de carbón conserva la posición de los porcentajes siguientes.
            new(6, 18, 7, "Cobre oxidado", 60, 2, 12, 26, 47, 15),
            new(5, 14, 8, "Hierro bandeado", 80, 2, 8, 20, 32, 40),
            new(8, 11, 9, "Pizarra carbonífera", 80, 2, 8, 52, 25, 15),
            new(25, 5, 4, "Veta de oro", 110, 3, 5, 0, 10, 40, 45)
        },
        new DatosRoca[] {
            // Piso 3. Los minerales omitidos al final de una fila tienen 0 %, como la gema en el cuarzo aurífero.
            new(24, 17, 10, "Cuarzo aurífero", 120, 3, 5, 0, 10, 32, 45, 8),
            new(17, 16, 5, "Veta de platino", 150, 4, 5, 0, 0, 12, 34, 44, 5),
            new(15, 8, 6, "Veta de gema", 180, 5, 5, 0, 0, 0, 20, 40, 35),
            new(25, 7, 11, "Geoda violeta", 180, 5, 5, 0, 0, 0, 12, 43, 40)
        }
    };

    // La predicción son los porcentajes de la fila. El resultado se sortea al romper la roca.
    public static int Sortear(int[] probabilidades, out int tirada)
    {
        tirada = Random.Range(1, 101); // Unity excluye el límite superior para enteros.
        return ResolverTirada(probabilidades, tirada);
    }

    // Cada mineral ocupa un tramo del 1 al 100 según su probabilidad.
    // Por ejemplo con 75% de piedra y 25% de carbón 1–75 da piedra y 76–100 da carbón.
    // Los valores de 0% no agregan espacio al tramo.
    public static int ResolverTirada(int[] probabilidades, int tirada)
    {
        if (tirada < 1 || tirada > 100)
            return -1;

        // La suma acumulada marca el último número de cada tramo. Se devuelve el índice del primer tramo que alcanza la tirada.
        int acumulada = 0;
        for (int mineral = 0; mineral < probabilidades.Length; mineral++)
        {
            acumulada += probabilidades[mineral];
            if (tirada <= acumulada)
                return mineral;
        }
        // Si ningún tramo cubre la tirada, se devuelve -1 para indicar que no hubo resultado.
        return -1;
    }
}
