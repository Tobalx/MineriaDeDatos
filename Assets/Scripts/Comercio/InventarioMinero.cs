public sealed class InventarioMinero
{
    private static readonly string[] Nombres = { "Piedra", "Carbón", "Cobre", "Hierro", "Oro", "Platino", "Gema" };
    private static readonly int[] Precios = { 1, 2, 4, 6, 9, 13, 16 };
    private readonly int[] cantidades = new int[Nombres.Length];

    public static int Tipos => Nombres.Length;
    public readonly struct Pico
    {
        public readonly string Nombre;
        public readonly int Precio;
        public readonly int Potencia;
        public readonly int Dano;

        public Pico(string nombre, int precio, int potencia, int dano)
        {
            Nombre = nombre;
            Precio = precio;
            Potencia = potencia;
            Dano = dano;
        }
    }

    private static readonly Pico[] Picos = {
        new Pico("Pico de piedra", 0, 1, 10),
        new Pico("Pico de hierro", 6, 2, 20),
        new Pico("Pico de acero", 16, 3, 30),
        new Pico("Pico de titanio", 30, 4, 45),
        new Pico("Pico de diamante", 50, 5, 60)
    };

    public static int TotalPicos => Picos.Length;
    public static Pico ObtenerPico(int indice) => Picos[indice];
    public int Monedas { get; private set; }
    public int NivelPico { get; private set; }
    public string PicoEquipado => Picos[NivelPico].Nombre;
    public int PotenciaPico => Picos[NivelPico].Potencia;
    public int DanoPico => Picos[NivelPico].Dano;


    public static string Nombre(int mineral) => Nombres[mineral];
    public static int Precio(int mineral) => Precios[mineral];
    public int Cantidad(int mineral) => cantidades[mineral];

    public bool ComprarPico(int indice)
    {
        if (indice != NivelPico + 1 || indice >= TotalPicos || Monedas < Picos[indice].Precio)
            return false;

        Monedas -= Picos[indice].Precio;
        NivelPico = indice;
        return true;
    }

    public void Recoger(int mineral) => cantidades[mineral]++;

    public int ValorTotal()
    {
        int total = 0;
        for (int i = 0; i < Tipos; i++)
            total += cantidades[i] * Precio(i);
        return total;
    }

    public int VenderUno(int mineral)
    {
        if (cantidades[mineral] == 0)
            return 0;

        cantidades[mineral]--;
        int importe = Precio(mineral);
        Monedas += importe;
        return importe;
    }

    public int VenderTodo()
    {
        int importe = ValorTotal();
        System.Array.Clear(cantidades, 0, cantidades.Length);
        Monedas += importe;
        return importe;
    }
}
