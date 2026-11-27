using UnityEngine;

public static class GaleriaInicial
{
    private const int Lado = 64;
    private const int Ancho = 33;
    private const int Alto = 22;
    private static readonly bool[,] PrimerPiso = Construir();
    private static readonly bool[,] SegundoPiso = ConstruirSegundo();
    private static readonly bool[,] TercerPiso = ConstruirTercero();
    private static bool[,] Suelo = PrimerPiso;
    private static int pisoActual = 1;
    public const int TotalPisos = 3;
    private static readonly Vector2Int[] AntorchasPrimerPiso = {
        new(4,16), new(8,13), new(4,8), new(10,6), new(15,12),
        new(20,16), new(25,17), new(25,10), new(28,6), new(19,4)
    };

    private static readonly Vector2Int[] AntorchasSegundoPiso = {
        new(5, 18), new(5, 12), new(9, 8), new(13, 4), new(16, 8),
        new(14, 12), new(21, 14), new(26, 10), new(25, 6), new(28, 3)
    };
    private static readonly Vector2Int[] AntorchasTercerPiso = {
        new(25, 17), new(23, 15), new(16, 16), new(10, 17), new(5, 15),
        new(6, 9), new(12, 7), new(18, 10), new(24, 7), new(27, 4)
    };

    private static Vector2Int[] Antorchas => pisoActual == 2 ? AntorchasSegundoPiso
        : pisoActual == 3 ? AntorchasTercerPiso : AntorchasPrimerPiso;

    public static Vector2 Entrada => pisoActual == 2 ? Centro(5, 19) : pisoActual == 3 ? Centro(25, 18) : Centro(4, 20);
    public static Vector2 Salida => pisoActual == 2 ? Centro(5, 20) : pisoActual == 3 ? Centro(25, 19) : Centro(4, 21);
    public static Vector2 Escalera => pisoActual == 2 ? Centro(27, 3) : Centro(29, 5);
    public static bool TieneBajada => pisoActual < TotalPisos;

    public static void ActivarPiso(int piso)
    {
        pisoActual = piso;
        Suelo = piso == 2 ? SegundoPiso : piso == 3 ? TercerPiso : PrimerPiso;
        ultimaLuz = -1f;
    }

    private static Texture2D texturas;
    private static Texture2D bordes;
    private static Texture2D escaleraDescenso;
    private static Texture2D escaleraSubida;
    private static Texture2D oscuridad;
    private static Texture2D luz;
    private static Texture2D particula;
    private static Color32[] sombras;
    private static byte[] sombraAmbiente;
    private static float ultimaLuz = -1f;
    private static Vector2 ultimoOrigen;

    public static void Preparar()
    {
        if (texturas == null)
            texturas = Resources.Load<Texture2D>("TexturasMina");
        if (bordes == null)
            bordes = Resources.Load<Texture2D>("EncuentrosRocaMina");
        if (escaleraDescenso == null)
            escaleraDescenso = Resources.Load<Texture2D>("EscaleraDescenso");
        if (escaleraSubida == null)
            escaleraSubida = Resources.Load<Texture2D>("EscaleraSuperficie");
        if (oscuridad != null)
            return;

        const int anchoSombra = 160;
        const int altoSombra = 90;
        oscuridad = new Texture2D(anchoSombra, altoSombra, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        sombras = new Color32[anchoSombra * altoSombra];
        sombraAmbiente = new byte[sombras.Length];
        for (int y = 0; y < altoSombra; y++)
        for (int x = 0; x < anchoSombra; x++)
        {
            Vector2 delta = new((x / (anchoSombra - 1f) - 0.5f) * 960f, (y / (altoSombra - 1f) - 0.5f) * 540f);
            float intensidad = Mathf.SmoothStep(0.08f, 0.92f, Mathf.InverseLerp(68f, 285f, delta.magnitude));
            sombraAmbiente[y * anchoSombra + x] = (byte)(intensidad * 255f);
        }

        const int ladoLuz = 64;
        luz = new Texture2D(ladoLuz, ladoLuz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var resplandor = new Color[ladoLuz * ladoLuz];
        for (int y = 0; y < ladoLuz; y++)
        for (int x = 0; x < ladoLuz; x++)
        {
            Vector2 delta = new(x / 63f - 0.5f, y / 63f - 0.5f);
            float intensidad = 1f - Mathf.SmoothStep(0f, 1f, delta.magnitude * 2f);
            resplandor[y * ladoLuz + x] = new Color(1f, 0.56f, 0.19f, intensidad * 0.40f);
        }
        luz.SetPixels(resplandor);
        luz.Apply(false, true);

        particula = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixeles = new Color[32 * 32];
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 32; x++)
        {
            float radio = new Vector2(x / 31f - 0.5f, y / 31f - 0.5f).magnitude * 2f;
            pixeles[y * 32 + x] = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, radio));
        }
        particula.SetPixels(pixeles);
        particula.Apply(false, true);
    }

    public static bool SePuedeCaminar(Vector2 punto)
    {
        const float radio = 10f;
        return Piso(punto.x - radio, punto.y - radio) && Piso(punto.x + radio, punto.y - radio)
            && Piso(punto.x - radio, punto.y + radio) && Piso(punto.x + radio, punto.y + radio);
    }

    public static void Dibujar(Rect vista, Vector2 origen)
    {
        int izquierda = Mathf.FloorToInt(origen.x / Lado);
        int arriba = Mathf.FloorToInt(origen.y / Lado);
        int derecha = Mathf.FloorToInt((origen.x + vista.width) / Lado);
        int abajo = Mathf.FloorToInt((origen.y + vista.height) / Lado);

        for (int y = arriba; y <= abajo; y++)
        for (int x = izquierda; x <= derecha; x++)
        {
            bool piso = PisoIndice(x, y);
            bool rocaDeFondo = !piso && !ParedVisible(x, y);
            int variante = ((x * 29 + y * 43) % 11 + 11) % 11;
            Rect tile = new(x * Lado - origen.x, y * Lado - origen.y, Lado + 0.75f, Lado + 0.75f);
            Color anterior = GUI.color;
            Color baseTile = piso ? new Color(0.44f, 0.31f, 0.22f) : new Color(0.24f, 0.23f, 0.24f);
            if (rocaDeFondo)
                baseTile = new Color(0.14f, 0.15f, 0.17f);
            if (texturas != null)
            {
                float tono = piso ? 0.91f + variante * 0.004f : 0.72f + variante * 0.014f;
                if (rocaDeFondo)
                    tono *= Mathf.Lerp(0.52f, 0.72f, Mathf.PerlinNoise(x * 0.17f + 31f, y * 0.17f + 47f));
                GUI.color = pisoActual == 2 ? new Color(tono * 0.90f, tono * 0.94f, tono, 1f)
                    : pisoActual == 3 ? new Color(tono * 0.72f, tono * 0.82f, tono, 1f)
                    : new Color(tono, tono, tono, 1f);
                float u = (piso ? 0f : 0.5f) + 0.008f + (variante % 3) * 0.052f;
                float v = (piso || variante > 3 ? 0.5f : 0f) + 0.008f + (variante % 4) * 0.033f;
                GUI.DrawTextureWithTexCoords(tile, texturas, new Rect(u, v, 0.36f, 0.36f));
            }
            else
                Pintar(tile, baseTile);
            GUI.color = anterior;
        }

        if (bordes != null)
            DibujarEncuentros(origen, izquierda, arriba, derecha, abajo);

        if (pisoActual == 1)
            DibujarRieles(origen);
        DibujarPuertas(origen);

        foreach (Vector2Int antorcha in Antorchas)
        {
            Vector2 punto = Centro(antorcha.x, antorcha.y) - origen;
            if (new Rect(-128f, -128f, vista.width + 256f, vista.height + 256f).Contains(punto))
                DibujarAntorcha(punto, antorcha, Time.time);
        }
    }

    private static float Parpadeo(Vector2Int antorcha, float tiempo) =>
        0.82f + 0.24f * Mathf.PerlinNoise(antorcha.x * 0.41f + antorcha.y, tiempo * 6f)
            + 0.06f * Mathf.Sin(tiempo * 17f + antorcha.y);

    private static void DibujarAntorcha(Vector2 punto, Vector2Int antorcha, float tiempo)
    {
        float pulso = Parpadeo(antorcha, tiempo);
        float diametro = 235f * pulso;
        GUI.DrawTexture(new Rect(punto.x - diametro / 2f, punto.y - diametro / 2f, diametro, diametro), luz);
        Pintar(new Rect(punto.x - 3f, punto.y - 3f, 6f, 15f), new Color(0.24f, 0.125f, 0.07f));

        for (int i = 0; i < 4; i++)
        {
            float edad = Mathf.Repeat(tiempo * 0.55f + i * 0.25f + antorcha.y * 0.13f, 1f);
            float deriva = Mathf.Sin(edad * 4f + antorcha.x) * 14f * edad;
            Vector2 humo = punto + new Vector2(deriva, -12f - edad * 48f);
            DibujarParticula(humo, 11f + edad * 23f, 9f + edad * 18f,
                new Color(0.43f, 0.39f, 0.36f, 0.19f * Mathf.Sin(edad * Mathf.PI)));
        }

        float inclinacion = Mathf.Sin(tiempo * 10f + antorcha.x) * 2.4f;
        DibujarParticula(punto + new Vector2(inclinacion, -9f), 17f, 28f * pulso, new Color(1f, 0.36f, 0.055f));
        DibujarParticula(punto + new Vector2(inclinacion * 0.45f, -6f), 9f, 18f * pulso, new Color(1f, 0.78f, 0.29f));
        DibujarParticula(punto + new Vector2(0f, -4f), 4f, 9f, new Color(1f, 0.96f, 0.74f));

        for (int i = 0; i < 7; i++)
        {
            float edad = Mathf.Repeat(tiempo * (0.58f + i * 0.045f) + i * 0.37f + antorcha.x * 0.09f, 1f);
            float deriva = (Mathf.PerlinNoise(i * 1.5f + antorcha.y, edad * 1.6f) - 0.5f) * 52f * edad;
            Vector2 brasa = punto + new Vector2(deriva, -13f - edad * (37f + i * 4f));
            float tamano = Mathf.Lerp(4.6f, 1.6f, edad);
            float alfa = Mathf.Min(1f, edad * 12f) * (1f - edad) * (1f - edad);
            DibujarParticula(brasa, tamano, tamano * 1.3f, new Color(1f, Mathf.Lerp(0.78f, 0.28f, edad), 0.13f, alfa));
        }
    }

    private static void DibujarParticula(Vector2 centro, float ancho, float alto, Color color)
    {
        Color anterior = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(new Rect(centro.x - ancho / 2f, centro.y - alto / 2f, ancho, alto), particula);
        GUI.color = anterior;
    }

    public static void DibujarLampara(Vector2 jugador)
    {
        // La lámpara acompaña al minero y proyecta luz cálida sobre el suelo.
        Vector2 centro = jugador + new Vector2(0f, -22f);
        DibujarParticula(centro, 290f, 250f, new Color(1f, 0.71f, 0.32f, 0.16f));
    }

    public static void DibujarOscuridad(Rect vista, Vector2 origen)
    {
        float tiempo = Time.time;
        if (tiempo < ultimaLuz || tiempo - ultimaLuz >= 1f / 24f || (origen - ultimoOrigen).sqrMagnitude > 25f)
        {
            ultimaLuz = tiempo;
            ultimoOrigen = origen;
            int ancho = oscuridad.width;
            int alto = oscuridad.height;
            for (int i = 0; i < sombras.Length; i++)
                sombras[i] = new Color32(12, 14, 20, sombraAmbiente[i]);

            foreach (Vector2Int antorcha in Antorchas)
            {
                Vector2 centro = Centro(antorcha.x, antorcha.y) - origen;
                float pulso = Parpadeo(antorcha, tiempo);
                float radio = 132f * pulso;
                float escalaX = ancho / vista.width;
                float escalaY = alto / vista.height;
                int izquierda = Mathf.Max(0, Mathf.FloorToInt((centro.x - radio) * escalaX));
                int derecha = Mathf.Min(ancho - 1, Mathf.CeilToInt((centro.x + radio) * escalaX));
                int abajo = Mathf.Max(0, Mathf.FloorToInt((vista.height - centro.y - radio) * escalaY));
                int arriba = Mathf.Min(alto - 1, Mathf.CeilToInt((vista.height - centro.y + radio) * escalaY));

                for (int y = abajo; y <= arriba; y++)
                for (int x = izquierda; x <= derecha; x++)
                {
                    float dx = (x + 0.5f) / escalaX - centro.x;
                    float dy = vista.height - (y + 0.5f) / escalaY - centro.y;
                    float atenuacion = Mathf.Clamp01(1f - (dx * dx + dy * dy) / (radio * radio));
                    int indice = y * ancho + x;
                    sombras[indice].a = (byte)(sombras[indice].a * (1f - 0.88f * atenuacion * atenuacion));
                }
            }

            oscuridad.SetPixels32(sombras);
            oscuridad.Apply(false);
        }

        GUI.DrawTexture(new Rect(Vector2.zero, vista.size), oscuridad);
    }

    private static void DibujarEncuentros(Vector2 origen, int izquierda, int arriba, int derecha, int abajo)
    {
        for (int y = Mathf.Max(0, arriba - 1); y <= Mathf.Min(Alto - 1, abajo + 1); y++)
        for (int x = Mathf.Max(0, izquierda - 1); x <= Mathf.Min(Ancho - 1, derecha + 1); x++)
        {
            if (!Suelo[x, y])
                continue;

            Vector2 esquina = new Vector2(x * Lado, y * Lado) - origen;
            int variante = (x * 13 + y * 7) % 4;
            if (!PisoIndice(x, y - 1))
                DibujarBorde(esquina + new Vector2(Lado / 2f, 0f), variante, 0);
            if (!PisoIndice(x + 1, y))
                DibujarBorde(esquina + new Vector2(Lado, Lado / 2f), variante, 1);
            if (!PisoIndice(x, y + 1))
                DibujarBorde(esquina + new Vector2(Lado / 2f, Lado), variante, 2);
            if (!PisoIndice(x - 1, y))
                DibujarBorde(esquina + new Vector2(0f, Lado / 2f), variante, 3);
        }
    }

    private static void DibujarBorde(Vector2 centro, int variante, int direccion)
    {
        Rect destino = new(centro.x - Lado / 2f, centro.y - Lado / 2f, Lado + 0.5f, Lado + 0.5f);
        Rect uv = new((variante * 128f + 0.5f) / 512f, ((3 - direccion) * 128f + 0.5f) / 512f, 127f / 512f, 127f / 512f);
        GUI.DrawTextureWithTexCoords(destino, bordes, uv);
    }

    private static void DibujarRieles(Vector2 origen)
    {
        Vector2 inicio = Centro(3, 16) - origen;
        Vector2 final = Centro(7, 16) - origen;
        for (float x = inicio.x; x <= final.x; x += 18f)
            Pintar(new Rect(x, inicio.y - 14f, 7f, 28f), new Color(0.23f, 0.13f, 0.075f));

        float longitud = final.x - inicio.x + 7f;
        Pintar(new Rect(inicio.x, inicio.y - 8f, longitud, 3f), new Color(0.38f, 0.32f, 0.28f));
        Pintar(new Rect(inicio.x, inicio.y + 6f, longitud, 3f), new Color(0.38f, 0.32f, 0.28f));
    }

    private static void DibujarPuertas(Vector2 origen)
    {
        Vector2 salida = Salida - origen;
        Color anterior = GUI.color;
        GUI.color = new Color(1f, 0.86f, 0.68f, 0.75f);
        GUI.DrawTexture(new Rect(salida.x - 86f, salida.y - 77f, 172f, 154f), luz);
        GUI.color = anterior;

        if (pisoActual > 1 && escaleraSubida != null)
            GUI.DrawTexture(new Rect(salida.x - 47f, salida.y - 34f, 94f, 77f), escaleraSubida, ScaleMode.ScaleToFit);

        Vector2 escalera = Escalera - origen;
        if (TieneBajada && escaleraDescenso != null)
            GUI.DrawTexture(new Rect(escalera.x - 58f, escalera.y - 58f, 116f, 100f), escaleraDescenso, ScaleMode.ScaleToFit);
    }

    private static void Pintar(Rect rect, Color color)
    {
        Color anterior = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = anterior;
    }

    private static Vector2 Centro(int x, int y) => new((x + 0.5f) * Lado, (y + 0.5f) * Lado);

    private static bool Piso(float x, float y) => PisoIndice(Mathf.FloorToInt(x / Lado), Mathf.FloorToInt(y / Lado));

    private static bool PisoIndice(int x, int y) => x >= 0 && y >= 0 && x < Ancho && y < Alto && Suelo[x, y];

    private static bool ParedVisible(int x, int y) =>
        PisoIndice(x - 1, y) || PisoIndice(x + 1, y) || PisoIndice(x, y - 1) || PisoIndice(x, y + 1)
        || PisoIndice(x - 1, y - 1) || PisoIndice(x + 1, y - 1) || PisoIndice(x - 1, y + 1) || PisoIndice(x + 1, y + 1);

    private static bool[,] Construir()
    {
        var mapa = new bool[Ancho, Alto];
        RectInt[] espacios = {
            new(2,15,6,5), new(4,19,2,3), new(5,12,5,4), new(8,10,9,6), new(3,5,6,5),
            new(6,8,4,3), new(10,5,6,4), new(12,8,3,3), new(15,3,7,4),
            new(17,6,3,5), new(17,14,7,5), new(16,13,3,3), new(22,16,7,3),
            new(25,9,3,8), new(24,8,5,3), new(26,3,5,6), new(20,5,7,2)
        };
        foreach (RectInt espacio in espacios)
        for (int y = espacio.yMin; y < espacio.yMax; y++)
        for (int x = espacio.xMin; x < espacio.xMax; x++)
            mapa[x, y] = true;
        Vector2Int[] salientes = { new(2,15), new(2,19), new(7,19), new(3,5), new(3,9), new(8,5),
            new(8,15), new(16,10), new(15,3), new(21,3), new(17,18), new(28,18), new(30,3), new(30,8) };
        foreach (Vector2Int roca in salientes)
            mapa[roca.x, roca.y] = false;
        return mapa;
    }

    private static bool[,] ConstruirSegundo() => AbrirSalas(
        new RectInt(3,17,6,4), new RectInt(4,12,3,6), new RectInt(3,9,7,5),
        new RectInt(8,8,5,3), new RectInt(10,3,7,7), new RectInt(15,7,4,4),
        new RectInt(13,10,8,5), new RectInt(18,13,6,4), new RectInt(22,10,7,5),
        new RectInt(24,5,4,6), new RectInt(24,2,6,4), new RectInt(27,7,4,3));

    private static bool[,] ConstruirTercero() => AbrirSalas(
        new RectInt(22,16,7,4), new RectInt(21,14,5,3), new RectInt(14,14,8,4),
        new RectInt(8,15,7,5), new RectInt(4,13,5,6), new RectInt(4,8,4,6),
        new RectInt(6,6,9,4), new RectInt(13,7,7,5), new RectInt(18,9,6,4),
        new RectInt(22,6,5,4), new RectInt(24,3,6,5), new RectInt(12,3,5,4),
        new RectInt(17,11,3,4));

    private static bool[,] AbrirSalas(params RectInt[] salas)
    {
        var suelo = new bool[Ancho, Alto];
        foreach (RectInt sala in salas)
        for (int y = sala.yMin; y < sala.yMax; y++)
        for (int x = sala.xMin; x < sala.xMax; x++)
        {
            bool extremoX = x == sala.xMin || x == sala.xMax - 1;
            bool extremoY = y == sala.yMin || y == sala.yMax - 1;
            if (sala.width > 4 && sala.height > 3 && extremoX && extremoY)
                continue;
            suelo[x, y] = true;
        }

        return suelo;
    }
}