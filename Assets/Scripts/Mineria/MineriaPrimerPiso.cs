using UnityEngine;
using UnityEngine.InputSystem;

// Controla la minería de los tres pisos: golpes, recolección y avisos en pantalla.
public sealed class MineriaPrimerPiso
{
    // Alcance de interacción y radio de colisión, en coordenadas del mapa.
    private const float Alcance = 82f;
    private const float RadioRoca = 36f;
    // El daño se aplica a los 0,28 s y la animación dura 0,58 s.
    private const float InstanteImpacto = 0.28f;
    public const float DuracionGolpe = 0.58f;


    // Cada roca guarda su configuración y su estado durante la partida.
    private sealed class Roca
    {
        // Datos fijos: posición, imagen, nombre, vida máxima, potencia mínima y porcentajes.
        public readonly Vector2 Posicion;
        public readonly int Sprite;
        public readonly string Nombre;
        public readonly int VidaMaxima;
        public readonly int PotenciaMinima;
        public readonly int[] Probabilidades;
        // Estado actual. Mineral = -1 indica que todavía no hay un resultado del sorteo.
        public int Vida;
        public int Mineral = -1;
        public int Tirada;
        public bool Recogido;
        public float TiempoRota;

        public Roca(int x, int y, int sprite, string nombre, int vida, int potencia, params int[] probabilidades)
        {
            // Convierte la columna y la fila al centro de una casilla de 64 unidades.
            Posicion = new Vector2((x + 0.5f) * 64f, (y + 0.5f) * 64f);
            Sprite = sprite;
            Nombre = nombre;
            Vida = VidaMaxima = vida;
            PotenciaMinima = potencia;
            Probabilidades = probabilidades;
        }
    }

    // Cada ubicación usa la tabla de probabilidades de su tipo de roca.
    private static readonly (int X, int Y, int Tipo)[][] RocasAdicionales = {
        new (int X, int Y, int Tipo)[] { (3, 17, 0), (6, 19, 0), (8, 14, 0), (4, 15, 1), (7, 17, 1), (9, 12, 1), (11, 14, 2), (14, 10, 2), (15, 6, 2), (19, 4, 3), (23, 17, 3), (27, 11, 3) },
        new (int X, int Y, int Tipo)[] { (4, 18, 0), (6, 17, 0), (6, 15, 0), (4, 12, 1), (6, 10, 1), (10, 9, 1), (11, 5, 2), (14, 6, 2), (16, 10, 2), (18, 13, 3), (23, 12, 3), (28, 4, 3) },
        new (int X, int Y, int Tipo)[] { (26, 16, 0), (13, 17, 1), (6, 10, 2), (26, 5, 3) }
    };

    private readonly Roca[][] pisos = {
        CrearRocas(0), CrearRocas(1), CrearRocas(2)
    };

    private static Roca[] CrearRocas(int piso)
    {
        var tipos = PrediccionMinerales.Pisos[piso];
        var adicionales = RocasAdicionales[piso];
        var resultado = new Roca[tipos.Length + adicionales.Length];
        for (int i = 0; i < tipos.Length; i++)
        {
            var datos = tipos[i];
            resultado[i] = CrearRoca(datos.X, datos.Y, datos);
        }

        for (int i = 0; i < adicionales.Length; i++)
        {
            var (x, y, tipo) = adicionales[i];
            resultado[tipos.Length + i] = CrearRoca(x, y, tipos[tipo]);
        }
        return resultado;
    }

    private static Roca CrearRoca(int x, int y, PrediccionMinerales.DatosRoca datos) =>
        new(x, y, datos.Sprite, datos.Nombre, datos.Vida, datos.Potencia, datos.Probabilidades);

    // El índice interno empieza en cero: el piso 1 corresponde al índice 0.
    private int pisoActivo;
    private Roca[] rocas => pisos[pisoActivo];

    // Cargamos las láminas de imágenes de las rocas y de los minerales.
    private const int TotalSpritesRoca = 12;
    private readonly Texture2D imagenesRocas = Resources.Load<Texture2D>("RocasCatalogoMina");
    private readonly Texture2D sprites = Resources.Load<Texture2D>("VetasMina");
    // El objetivo y los temporizadores permiten sincronizar el golpe, las partículas y el aviso.
    private Roca objetivo;
    private float tiempoGolpe;
    private bool impactoAplicado;
    private Vector2 ultimoImpacto;
    private float tiempoImpacto;
    private string aviso;
    private float tiempoAviso;
    private GUIStyle titulo;
    private GUIStyle texto;

    // El inventario guarda los minerales recogidos y define el daño y potencia del pico.
    private readonly System.Action reproducirGolpe;

    public MineriaPrimerPiso(System.Action reproducirGolpe)
    {
        this.reproducirGolpe = reproducirGolpe;
    }

    public InventarioMinero Inventario { get; } = new();

    // El cartel consulta cuántas rocas tiene un piso y cómo se llama cada una.
    public int CantidadTiposRoca(int piso) => PrediccionMinerales.Pisos[piso].Length;

    public string NombreRoca(int piso, int indice) => pisos[piso][indice].Nombre;

    // Los minerales omitidos al final de una fila tienen 0 % de probabilidad.
    public int Probabilidad(int piso, int indice, int mineral)
    {
        int[] tabla = pisos[piso][indice].Probabilidades;
        return mineral < tabla.Length ? tabla[mineral] : 0;
    }

    // Dibuja la imagen que identifica a la roca en el cartel.
    public void DibujarImagenRoca(int piso, int indice, Rect area) =>
        DibujarSprite(area, imagenesRocas, pisos[piso][indice].Sprite, TotalSpritesRoca);

    // Una roca con vida bloquea el paso dentro de su radio de colisión.
    public bool BloqueaPaso(Vector2 punto)
    {
        foreach (Roca roca in rocas)
        {
            if (roca.Vida > 0 && (punto - roca.Posicion).sqrMagnitude < RadioRoca * RadioRoca)
                return true;
        }
        return false;
    }

    // Detecta si el clic fue sobre una roca con vida y comprueba el alcance del minero.
    public bool Clic(Vector2 punto, MineroSuperficie minero)
    {
        foreach (Roca roca in rocas)
        {
            if (roca.Vida <= 0 || !AreaRoca(roca.Posicion).Contains(punto))
                continue;

            if (Cerca(minero.Posicion, roca.Posicion))
                IniciarGolpe(roca, minero);
            else
                MostrarAviso("Acércate a la roca para golpearla.", 2f);
            return true;
        }
        return false;
    }

    // Actualiza los temporizadores y comprueba si el jugador golpea o recoge un mineral.
    public void Actualizar(MineroSuperficie minero, float delta)
    {
        tiempoImpacto = Mathf.Max(0f, tiempoImpacto - delta);
        tiempoAviso = Mathf.Max(0f, tiempoAviso - delta);
        if (objetivo != null)
        {
            tiempoGolpe += delta;
            // Aplica el daño una sola vez, cuando el pico alcanza la roca en la animación.
            if (!impactoAplicado && tiempoGolpe >= InstanteImpacto)
            {
                impactoAplicado = true;
                AplicarImpacto(objetivo);
            }
            if (tiempoGolpe >= DuracionGolpe)
                objetivo = null;
        }

        // Espacio selecciona la roca con vida más cercana dentro del alcance.
        if (Keyboard.current?.spaceKey.wasPressedThisFrame == true && objetivo == null)
        {
            Roca roca = RocaCercana(minero.Posicion);
            if (roca != null)
                IniciarGolpe(roca, minero);
        }

        foreach (Roca roca in rocas)
        {
            if (roca.Mineral < 0 || roca.Recogido)
                continue;

            // El mineral puede recogerse tras 0,55 s si el minero está a 50 unidades o menos.
            roca.TiempoRota += delta;
            if (roca.TiempoRota < 0.55f || (minero.Posicion - roca.Posicion).sqrMagnitude > 50f * 50f)
                continue;

            Inventario.Recoger(roca.Mineral);
            roca.Recogido = true;
            MostrarAviso($"+1 {InventarioMinero.Nombre(roca.Mineral)} · Tirada {roca.Tirada}/100", 3f);
        }
    }

    // Conserva la vida de las rocas y los minerales de cada piso durante la partida.
    public void ActivarPiso(int piso)
    {
        CancelarGolpe();
        if (piso > 0)
            pisoActivo = piso - 1;
    }

    // Limpia el golpe pendiente y los efectos visibles al cambiar de zona.
    public void CancelarGolpe()
    {
        objetivo = null;
        tiempoImpacto = 0f;
        tiempoAviso = 0f;
    }

    // Comprueba que el minero esté libre y que su pico tenga la potencia mínima.
    private void IniciarGolpe(Roca roca, MineroSuperficie minero)
    {
        if (objetivo != null || minero.Golpeando)
            return;
        if (Inventario.PotenciaPico < roca.PotenciaMinima)
        {
            MostrarAviso($"Necesitas un pico de potencia {roca.PotenciaMinima}.", 2.5f);
            return;
        }
        objetivo = roca;
        tiempoGolpe = 0f;
        impactoAplicado = false;
        minero.IniciarGolpe(roca.Posicion);
    }

    // Resta el daño del pico a la vida de la roca, con un mínimo de cero.
    private void AplicarImpacto(Roca roca)
    {
        roca.Vida = Mathf.Max(0, roca.Vida - Inventario.DanoPico);
        reproducirGolpe();
        ultimoImpacto = roca.Posicion;
        tiempoImpacto = 0.30f;
        if (roca.Vida > 0)
            return;

        // Al romperse la roca, sortea un mineral con los mismos porcentajes que ve el jugador.
        roca.Mineral = PrediccionMinerales.Sortear(roca.Probabilidades, out roca.Tirada);
        if (roca.Mineral >= 0)
            MostrarAviso($"Salió {InventarioMinero.Nombre(roca.Mineral)} · Tirada {roca.Tirada}/100. Acércate para recoger.", 3.5f);
    }

    // Dibuja las rocas visibles, los minerales pendientes de recoger y las partículas del impacto.
    public void Dibujar(Vector2 origen, Rect vista)
    {
        Rect visible = new(-90f, -90f, vista.width + 180f, vista.height + 180f);
        foreach (Roca roca in rocas)
        {
            Vector2 punto = roca.Posicion - origen;
            if (!visible.Contains(punto))
                continue;

            if (roca.Vida > 0)
            {
                DibujarSprite(AreaRoca(punto), imagenesRocas, roca.Sprite, TotalSpritesRoca);
            }
            else if (roca.Mineral >= 0 && !roca.Recogido)
            {
                float flotacion = Mathf.Sin(Time.time * 4f) * 3f;
                DibujarSprite(new Rect(punto.x - 17f, punto.y - 29f + flotacion, 34f, 29f), sprites, roca.Mineral, InventarioMinero.Tipos);
            }
        }

        if (tiempoImpacto > 0f)
        {
            Vector2 punto = ultimoImpacto - origen + new Vector2(0f, -21f);
            float progreso = 1f - tiempoImpacto / 0.30f;
            for (int i = 0; i < 8; i++)
            {
                float angulo = i * Mathf.PI / 4f;
                Vector2 deriva = new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * (8f + progreso * 27f);
                DibujarRect(new Rect(punto + deriva, new Vector2(3f, 3f)), new Color(0.79f, 0.65f, 0.45f, 1f - progreso));
            }
        }
    }

    // Muestra el aviso activo y, cerca de una roca, su vida, porcentajes y requisito de pico.
    public void DibujarInformacion(Vector2 posicion, Vector2 origen, Rect vista)
    {
        PrepararEstilos();
        Roca roca = RocaCercana(posicion);
        if (roca != null)
        {
            Vector2 punto = roca.Posicion - origen;
            Vector2 jugador = posicion - origen;
            const float ancho = 232f;
            const float alto = 128f;
            const float margen = 12f;

            // La posición del jugador marca el espacio reservado para el personaje y su pico.
            float x = Mathf.Clamp(punto.x - ancho / 2f, vista.xMin + margen, vista.xMax - ancho - margen);
            float encima = Mathf.Min(punto.y - 54f, jugador.y - 116f) - alto - margen;
            float debajo = Mathf.Max(punto.y + 14f, jugador.y + 16f) + margen;
            bool cabeEncima = encima >= vista.yMin + margen;
            bool cabeDebajo = debajo + alto <= vista.yMax - 56f;
            float y = cabeEncima && (punto.y <= jugador.y || !cabeDebajo) ? encima : debajo;
            Rect panel = new(x, y, ancho, alto);
            DibujarPanel(panel, transparente: true);
            GUI.Label(new Rect(x + 10f, y + 6f, 212f, 19f), roca.Nombre, titulo);

            Rect barra = new(x + 11f, y + 29f, 210f, 19f);
            float fraccion = (float)roca.Vida / roca.VidaMaxima;
            DibujarRect(barra, new Color(0.22f, 0.11f, 0.09f));
            DibujarRect(new Rect(barra.x, barra.y, barra.width * fraccion, barra.height), new Color(0.64f, 0.22f, 0.13f));
            GUI.Label(barra, $"{Mathf.RoundToInt(fraccion * 100f)}% de vida · {roca.Vida}/{roca.VidaMaxima}", texto);

            // Omite los minerales con 0 % y agrupa los demás de dos en dos por línea.
            var probabilidades = new System.Text.StringBuilder();
            int opciones = 0;
            for (int i = 0; i < roca.Probabilidades.Length; i++)
            {
                if (roca.Probabilidades[i] == 0)
                    continue;
                if (opciones > 0)
                    probabilidades.Append(opciones % 2 == 0 ? "\n" : "  ·  ");
                probabilidades.Append($"{InventarioMinero.Nombre(i)} {roca.Probabilidades[i]}%");
                opciones++;
            }
            GUI.Label(new Rect(x + 4f, y + 52f, 224f, 44f), probabilidades.ToString(), texto);
            string accion = roca.PotenciaMinima > Inventario.PotenciaPico ? $"Requiere pico de potencia {roca.PotenciaMinima}" : "Clic en la roca o Espacio";
            GUI.Label(new Rect(x + 5f, y + 101f, 222f, 18f), accion, texto);
        }

        if (tiempoAviso > 0f)
        {
            Rect notificacion = new(vista.center.x - 216f, vista.height - 44f, 432f, 30f);
            DibujarPanel(notificacion);
            GUI.Label(notificacion, aviso, texto);
        }
    }

    // Busca la roca con vida más cercana dentro del alcance de interacción.
    private Roca RocaCercana(Vector2 posicion)
    {
        Roca cercana = null;
        float distancia = Alcance * Alcance;
        foreach (Roca roca in rocas)
        {
            float candidata = (posicion - roca.Posicion).sqrMagnitude;
            if (roca.Vida > 0 && candidata <= distancia)
            {
                cercana = roca;
                distancia = candidata;
            }
        }
        return cercana;
    }

    // Compara distancias al cuadrado y define el área de clic alrededor de la roca.
    private static bool Cerca(Vector2 a, Vector2 b) => (a - b).sqrMagnitude <= Alcance * Alcance;
    private static Rect AreaRoca(Vector2 punto) => new(punto.x - 36f, punto.y - 54f, 72f, 68f);

    // Recorta la imagen por su columna en la lámina. Si falta la textura, dibuja un rectángulo.
    private static void DibujarSprite(Rect area, Texture2D imagen, int indice, int columnas)
    {
        if (imagen != null)
            GUI.DrawTextureWithTexCoords(area, imagen, new Rect((float)indice / columnas, 0f, 1f / columnas, 1f));
        else
            DibujarRect(area, new Color(0.32f, 0.30f, 0.29f));
    }

    // Guarda el mensaje y cuántos segundos permanece visible.
    public void MostrarAviso(string mensaje, float segundos)
    {
        aviso = mensaje;
        tiempoAviso = segundos;
    }

    // Crea y reutiliza los estilos de texto para los paneles de minería.
    private void PrepararEstilos()
    {
        if (texto != null)
            return;
        texto = new GUIStyle(GUIStyle.none) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
        texto.normal.textColor = new Color(1f, 0.95f, 0.84f);
        titulo = new GUIStyle(texto) { fontSize = 15, fontStyle = FontStyle.Bold };
        titulo.normal.textColor = new Color(1f, 0.78f, 0.46f);
    }

    // Dibuja el borde y el fondo de los paneles informativos.
    private static void DibujarPanel(Rect rect, bool transparente = false)
    {
        if (transparente)
        {
            Color borde = new(0.62f, 0.43f, 0.26f, 0.65f);
            DibujarRect(new Rect(rect.x, rect.y, rect.width, 1f), borde);
            DibujarRect(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), borde);
            DibujarRect(new Rect(rect.x, rect.y + 1f, 1f, rect.height - 2f), borde);
            DibujarRect(new Rect(rect.xMax - 1f, rect.y + 1f, 1f, rect.height - 2f), borde);
            DibujarRect(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f),
                new Color(0.10f, 0.069f, 0.047f, 0.58f));
            return;
        }

        DibujarRect(rect, new Color(0.62f, 0.43f, 0.26f));
        DibujarRect(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f), new Color(0.10f, 0.069f, 0.047f));
    }

    // Dibuja un rectángulo de color y restaura el color que usaba la interfaz.
    private static void DibujarRect(Rect rect, Color color)
    {
        Color anterior = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = anterior;
    }
}
