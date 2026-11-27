using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public sealed class MapaSuperficie : MonoBehaviour
{
    [SerializeField] private Texture2D mapa;

    private readonly struct Lugar
    {
        public readonly string Nombre;
        public readonly Vector2 Posicion;

        public Lugar(string nombre, float x, float y)
        {
            Nombre = nombre;
            Posicion = new Vector2(x, y);
        }
    }

    private static readonly Lugar[] Lugares = {
        new("Entrar a la mina [E]", 0.50f, 0.36f),
        new("Comerciante", 0.20f, 0.81f),
        new("Herrero", 0.80f, 0.81f)
    };

    private static readonly Color Fondo = new(0.09f, 0.065f, 0.047f);
    private static readonly Color Borde = new(0.60f, 0.41f, 0.24f);
    private static readonly Color FondoIndicador = new(0.17f, 0.105f, 0.062f, 0.75f);
    private static readonly Color BordeIndicador = new(0.76f, 0.54f, 0.32f, 0.58f);
    private static readonly Color FondoComercio = new(0.20f, 0.13f, 0.08f, 0.50f);
    private static readonly Color BordeComercio = new(0.76f, 0.54f, 0.32f, 0.35f);
    private static readonly Color Oro = new(0.98f, 0.78f, 0.49f);
    private static readonly Color Marfil = new(1f, 0.95f, 0.86f);
    private static readonly Rect BotonMochila = new(755f, 18f, 185f, 36f);
    private enum EstadoJuego { MenuInicial, Jugando, Pausado }

    private EstadoJuego estado;
    private float escalaAntesDePausa;
    private bool mochilaAbierta;
    private bool cartelAbierto;
    private int pisoCartel;
    private GUIStyle textoCartel;
    private Texture2D iconosMinerales;
    private int seleccion = -1;
    private int piso;
    private string mensajeVenta;
    private Texture2D imagenesPicos;
    private int picoMostrado;
    private float posicionCarrusel;
    private MineroSuperficie minero;
    private MineriaPrimerPiso mineria;
    private AudioMina audioMina;
    private bool configuracionAbierta;
    private GUIStyle etiqueta;
    private GUIStyle titulo;
    private GUIStyle textoMapa;
    private GUIStyle sombraMapa;

    private void OnEnable()
    {
        estado = EstadoJuego.MenuInicial;
        cartelAbierto = false;
        imagenesPicos = Resources.Load<Texture2D>("PicosHerrero");
        iconosMinerales = Resources.Load<Texture2D>("VetasMina");
        GaleriaInicial.Preparar();
        audioMina ??= new AudioMina(gameObject);
        audioMina.ReproducirMenu();
    }

    private void OnDisable()
    {
        if (estado == EstadoJuego.Pausado)
            Reanudar();
        if (configuracionAbierta)
            CerrarConfiguracion();
        audioMina?.Detener();
    }

    private void EmpezarPartida()
    {
        piso = 0;
        seleccion = -1;
        mensajeVenta = null;
        mochilaAbierta = false;
        cartelAbierto = false;
        pisoCartel = 0;
        picoMostrado = 0;
        posicionCarrusel = 0f;
        mineria = new MineriaPrimerPiso(audioMina.GolpearRoca);
        audioMina.ReproducirSuperficie();
        minero = new MineroSuperficie(mineria.BloqueaPaso);
        estado = EstadoJuego.Jugando;
    }

    private void Pausar()
    {
        escalaAntesDePausa = Time.timeScale;
        Time.timeScale = 0f;
        audioMina.Pausar();
        configuracionAbierta = false;
        estado = EstadoJuego.Pausado;
    }

    private void Reanudar()
    {
        Time.timeScale = escalaAntesDePausa;
        audioMina.Reanudar();
        estado = EstadoJuego.Jugando;
    }

    private void VolverAlMenu()
    {
        Reanudar();
        estado = EstadoJuego.MenuInicial;
        audioMina.ReproducirMenu();
    }

    private static void SalirAlEscritorio()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static int PotenciaParaEntrar(int pisoDestino) => pisoDestino;

    private void CambiarPiso(int nuevo)
    {
        if (nuevo < 0 || nuevo > GaleriaInicial.TotalPisos || nuevo == piso)
            return;

        if (nuevo > piso && mineria.Inventario.PotenciaPico < PotenciaParaEntrar(nuevo))
        {
            MostrarRequisitoDeBajada(nuevo);
            return;
        }

        bool vieneDeAbajo = piso > nuevo;
        seleccion = -1;
        mochilaAbierta = false;
        piso = nuevo;
        if (nuevo > 0)
            GaleriaInicial.ActivarPiso(nuevo);
        mineria.ActivarPiso(nuevo);
        minero.CambiarMapa(nuevo, vieneDeAbajo);
        if (nuevo == 0)
            audioMina.ReproducirSuperficie();
        else
            audioMina.ReproducirMina();
    }

    private void Update()
    {
        if (estado == EstadoJuego.MenuInicial)
            return;

        Keyboard teclado = Keyboard.current;
        if (teclado != null && teclado.escapeKey.wasPressedThisFrame)
        {
            if (configuracionAbierta)
                CerrarConfiguracion();
            else if (estado == EstadoJuego.Pausado)
                Reanudar();
            else
                Pausar();
            return;
        }

        if (estado == EstadoJuego.Pausado || cartelAbierto)
            return;

        if (teclado != null && teclado.bKey.wasPressedThisFrame)
            AlternarMochila();

        if (mochilaAbierta)
            return;

        int lugar = minero.Actualizar(Time.deltaTime);
        if (minero.EnMina)
            mineria.Actualizar(minero, Time.deltaTime);
        if (lugar == 0)
            CambiarPiso(piso == 0 ? 1 : piso - 1);
        else if (lugar == 3 && piso > 0)
            CambiarPiso(piso + 1);
        else if (lugar > 0)
        {
            if (seleccion != lugar)
            {
                mensajeVenta = null;
                if (lugar == 2)
                    posicionCarrusel = picoMostrado = mineria.Inventario.NivelPico;
            }
            seleccion = lugar;
        }

        posicionCarrusel = Mathf.MoveTowards(posicionCarrusel, picoMostrado, Time.unscaledDeltaTime * 5f);
    }

    private void OnGUI()
    {
        if (mapa == null)
            return;

        PrepararEstilos();
        float escala = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        Matrix4x4 matrizAnterior = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(
            new Vector3((Screen.width - 960f * escala) / 2f, (Screen.height - 540f * escala) / 2f, 0f),
            Quaternion.identity, new Vector3(escala, escala, 1f));

        Rect vista = new(0f, 0f, 960f, 540f);
        if (estado == EstadoJuego.MenuInicial)
        {
            DibujarMenuInicial(vista);
        }
        else
        {
            bool pausa = estado == EstadoJuego.Pausado;
            bool controlesActivos = GUI.enabled;
            GUI.enabled = controlesActivos && !pausa;
            if (cartelAbierto)
                DibujarCartel(vista);
            else
                DibujarPartida(vista);
            GUI.enabled = controlesActivos;
            if (pausa)
                DibujarPausa(vista);
        }
        GUI.matrix = matrizAnterior;
    }

    private void DibujarPartida(Rect vista)
    {

        if (minero.EnMina)
        {
            Vector2 origen = minero.Posicion - vista.size / 2f;
            GUI.BeginGroup(vista);
            GaleriaInicial.Dibujar(vista, origen);
            mineria.Dibujar(origen, vista);
            GaleriaInicial.DibujarLampara(minero.Posicion - origen);
            minero.Dibujar(origen);
            GaleriaInicial.DibujarOscuridad(vista, origen);
            if (!mochilaAbierta)
                DibujarAccesos(origen);
            if (minero.EnMina && !mochilaAbierta)
                mineria.DibujarInformacion(minero.Posicion, origen, vista);
            Event evento = Event.current;
            if (GUI.enabled && minero.EnMina && !mochilaAbierta && !BotonMochila.Contains(evento.mousePosition) &&
                evento.type == EventType.MouseDown && evento.button == 0 &&
                new Rect(Vector2.zero, vista.size).Contains(evento.mousePosition))
            {
                Vector2 punto = origen + evento.mousePosition;
                if (!mineria.Clic(punto, minero))
                    minero.IrAPunto(punto);
                evento.Use();
            }
            GUI.EndGroup();
        }
        else
        {
            GUI.DrawTexture(vista, mapa, ScaleMode.ScaleToFit);
            minero.Dibujar(Vector2.zero);
            if (!mochilaAbierta)
                DibujarLugares(vista);
        }
        Rect cabecera = new(20f, 18f, 186f, 45f);
        DibujarMarco(cabecera, FondoIndicador, BordeIndicador);
        DibujarTextoMapa(cabecera, minero.EnMina ? $"Mina · Piso {piso}" : "Superficie");

        Rect controles = new(20f, 68f, 294f, 26f);
        DibujarTextoMapa(controles, minero.EnMina ? "WASD, flechas o clic en el suelo" : "WASD o flechas · E para interactuar");

        if (!minero.EnMina && DibujarBotonMapa(new Rect(541f, 18f, 200f, 36f), "Probabilidades", principal: true))
        {
            mochilaAbierta = false;
            seleccion = -1;
            cartelAbierto = true;
        }

        InventarioMinero inventario = mineria.Inventario;
        if (DibujarBotonMapa(BotonMochila, mochilaAbierta ? "Cerrar mochila [B]" : "Mochila [B]", principal: true))
            AlternarMochila();
        if (mochilaAbierta)
            DibujarMochila(inventario);

        if (seleccion == 1)
            DibujarComerciante(inventario);
        else if (seleccion >= 0)
            DibujarHerrero(inventario);

    }

    private void DibujarMenuInicial(Rect vista)
    {
        GUI.DrawTexture(vista, mapa, ScaleMode.ScaleToFit);
        DibujarVelo(vista, 0.30f);
        DibujarMarco(new Rect(305f, 254f, 350f, 216f), Fondo, Borde);
        GUIStyle nombre = new(titulo) { fontSize = 30 };
        GUI.Label(new Rect(315f, 268f, 330f, 48f), "Mina abandonada", nombre);
        if (DibujarBoton(new Rect(356f, 330f, 248f, 47f), "Jugar", false))
            EmpezarPartida();
        if (DibujarBoton(new Rect(356f, 391f, 248f, 43f), "Salir", false))
            SalirAlEscritorio();
    }

    private void DibujarPausa(Rect vista)
    {
        DibujarVelo(vista, 0.58f);
        DibujarMarco(new Rect(322f, 124f, 316f, 292f), Fondo, Borde);
        if (configuracionAbierta)
        {
            DibujarConfiguracion();
            return;
        }

        GUI.Label(new Rect(342f, 140f, 276f, 36f), "Partida en pausa", titulo);
        if (DibujarBoton(new Rect(354f, 188f, 252f, 42f), "Continuar", false))
            Reanudar();
        if (DibujarBoton(new Rect(354f, 239f, 252f, 42f), "Configuración", false))
            configuracionAbierta = true;
        if (DibujarBoton(new Rect(354f, 290f, 252f, 42f), "Salir al menú", false))
            VolverAlMenu();
        if (DibujarBoton(new Rect(354f, 341f, 252f, 42f), "Salir al escritorio", false))
            SalirAlEscritorio();
    }

    private void DibujarConfiguracion()
    {
        GUI.Label(new Rect(342f, 140f, 276f, 36f), "Configuración", titulo);
        float actual = audioMina.VolumenGeneral;
        GUI.Label(new Rect(354f, 206f, 252f, 30f), $"Volumen general · {Mathf.RoundToInt(actual * 100f)}%", etiqueta);
        float volumen = GUI.HorizontalSlider(new Rect(365f, 253f, 230f, 24f), actual, 0f, 1f);
        if (!Mathf.Approximately(volumen, actual))
            audioMina.AjustarVolumen(volumen);

        if (DibujarBoton(new Rect(354f, 341f, 252f, 42f), "Volver", false))
            CerrarConfiguracion();
    }

    private void CerrarConfiguracion()
    {
        configuracionAbierta = false;
        audioMina.GuardarVolumen();
    }

    private static void DibujarVelo(Rect vista, float opacidad)
    {
        Color anterior = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, opacidad);
        GUI.DrawTexture(vista, Texture2D.whiteTexture);
        GUI.color = anterior;
    }

    private void DibujarCartel(Rect vista)
    {
        GUI.DrawTexture(vista, mapa, ScaleMode.ScaleToFit);
        DibujarMarco(new Rect(26f, 14f, 908f, 512f), Fondo, Borde);
        GUI.Label(new Rect(54f, 23f, 852f, 32f), "Probabilidades de la mina", titulo);
        GUI.Label(new Rect(54f, 53f, 852f, 25f), "Al romper una roca, el juego sortea un solo mineral.", etiqueta);

        for (int i = 0; i < GaleriaInicial.TotalPisos; i++)
            if (DibujarBoton(new Rect(258f + i * 150f, 84f, 142f, 34f), $"Piso {i + 1}", pisoCartel == i))
                pisoCartel = i;

        textoCartel ??= new GUIStyle(etiqueta) { fontSize = 16 };
        int cantidad = mineria.CantidadTiposRoca(pisoCartel);
        for (int i = 0; i < cantidad; i++)
        {
            float x = 55f + i * 216f;
            const float y = 139f;
            DibujarMarco(new Rect(x, y, 202f, 300f), new Color(0.16f, 0.11f, 0.075f), Borde);
            GUI.Label(new Rect(x + 4f, y + 11f, 194f, 26f), $"{i + 1}. {mineria.NombreRoca(pisoCartel, i)}", etiqueta);
            mineria.DibujarImagenRoca(pisoCartel, i, new Rect(x + 42f, y + 44f, 118f, 107f));
            float fila = y + 163f;
            for (int mineral = 0; mineral < InventarioMinero.Tipos; mineral++)
            {
                int probabilidad = mineria.Probabilidad(pisoCartel, i, mineral);
                if (probabilidad <= 0)
                    continue;

                GUI.Label(new Rect(x + 6f, fila, 190f, 23f), $"{InventarioMinero.Nombre(mineral)}  {probabilidad} %", textoCartel);
                fila += 24f;
            }
        }

        if (DibujarBoton(new Rect(378f, 475f, 204f, 34f), "Volver al juego", false))
            cartelAbierto = false;
    }

    private void AlternarMochila()
    {
        mochilaAbierta = !mochilaAbierta;
        if (mochilaAbierta)
            seleccion = -1;
    }

    private void DibujarMochila(InventarioMinero inventario)
    {
        int tiposPresentes = 0;
        for (int i = 0; i < InventarioMinero.Tipos; i++)
            if (inventario.Cantidad(i) > 0)
                tiposPresentes++;

        Rect panel = new(608f, 64f, 332f, 86f + Mathf.Max(1, tiposPresentes) * 34f);
        DibujarMarco(panel, Fondo, Borde);
        GUI.Label(new Rect(622f, 76f, 304f, 25f), $"{inventario.Monedas} monedas", titulo);
        GUI.Label(new Rect(622f, 106f, 304f, 22f), inventario.PicoEquipado, etiqueta);

        if (tiposPresentes == 0)
        {
            GUI.Label(new Rect(622f, 136f, 304f, 30f), "Aún no llevas minerales.", etiqueta);
            return;
        }

        float y = 136f;
        for (int i = 0; i < InventarioMinero.Tipos; i++)
        {
            int cantidad = inventario.Cantidad(i);
            if (cantidad <= 0)
                continue;

            DibujarMarco(new Rect(626f, y, 296f, 30f), new Color(0.16f, 0.11f, 0.075f), Borde);
            if (iconosMinerales != null)
                GUI.DrawTextureWithTexCoords(new Rect(638f, y + 3f, 25f, 25f), iconosMinerales,
                    new Rect((float)i / InventarioMinero.Tipos, 0f, 1f / InventarioMinero.Tipos, 1f));
            GUI.Label(new Rect(675f, y, 130f, 30f), InventarioMinero.Nombre(i), etiqueta);
            GUI.Label(new Rect(837f, y, 70f, 30f), $"×{cantidad}", etiqueta);
            y += 34f;
        }
    }

    private void DibujarLugares(Rect vista)
    {
        for (int i = 0; i < Lugares.Length; i++)
        {
            if (i == 0 && !minero.CercaDeEntrada)
                continue;

            Lugar lugar = Lugares[i];
            Vector2 punto = Vector2.Scale(vista.size, lugar.Posicion);
            Rect boton = new(punto.x - 98f, punto.y, 196f, 38f);
            if (DibujarBotonMapa(boton, lugar.Nombre, comercio: i != 0, cerca: minero.CercaDeLugar(i)))
            {
                seleccion = -1;
                minero.IrA(i);
            }
        }
    }

    private void DibujarAccesos(Vector2 origen)
    {
        if (minero.CercaDeSalida)
        {
            Vector2 salida = GaleriaInicial.Salida - origen;
            Rect boton = new(salida.x - 99f, salida.y + (piso == 1 ? 14f : 46f), 198f, 34f);
            if (DibujarBotonMapa(boton, piso == 1 ? "Salir a superficie [E]" : $"Subir al piso {piso - 1} [E]", cerca: true))
                CambiarPiso(piso - 1);
        }
        else if (minero.CercaDeBajada)
        {
            Vector2 escalera = GaleriaInicial.Escalera - origen;
            int siguiente = piso + 1;
            int potencia = PotenciaParaEntrar(siguiente);
            bool habilitado = mineria.Inventario.PotenciaPico >= potencia;
            Rect boton = new(escalera.x - 140f, escalera.y + 44f, 280f, 34f);
            string texto = habilitado ? $"Bajar al piso {siguiente} [E]" : $"Piso {siguiente} · Requiere potencia {potencia}";
            if (DibujarBotonMapa(boton, texto, cerca: true))
                CambiarPiso(siguiente);
        }
    }

    private void MostrarRequisitoDeBajada(int pisoDestino)
    {
        int potencia = PotenciaParaEntrar(pisoDestino);
        mineria.MostrarAviso($"Piso {pisoDestino} · Compra un pico de potencia {potencia} al herrero.", 4f);
    }

    private void DibujarComerciante(InventarioMinero inventario)
    {
        Rect panel = new(210f, 95f, 540f, 333f);
        DibujarMarco(panel, Fondo, Borde);
        GUI.Label(new Rect(234f, 114f, 492f, 28f), "Comerciante de minerales", titulo);
        GUI.Label(new Rect(238f, 152f, 126f, 24f), "Mineral", etiqueta);
        GUI.Label(new Rect(365f, 152f, 106f, 24f), "Mochila", etiqueta);
        GUI.Label(new Rect(475f, 152f, 107f, 24f), "Monedas/u.", etiqueta);

        bool controlesActivos = GUI.enabled;
        for (int i = 0; i < InventarioMinero.Tipos; i++)
        {
            float y = 176f + 26f * i;
            int cantidad = inventario.Cantidad(i);
            GUI.Label(new Rect(238f, y, 126f, 29f), InventarioMinero.Nombre(i), etiqueta);
            GUI.Label(new Rect(365f, y, 106f, 29f), cantidad.ToString(), etiqueta);
            GUI.Label(new Rect(475f, y, 107f, 29f), InventarioMinero.Precio(i).ToString(), etiqueta);
            GUI.enabled = controlesActivos && cantidad > 0;
            if (DibujarBoton(new Rect(595f, y, 120f, 24f), "Vender 1", false))
            {
                int importe = inventario.VenderUno(i);
                mensajeVenta = $"Vendiste 1 de {InventarioMinero.Nombre(i).ToLowerInvariant()}. +{importe} monedas.";
            }
            GUI.enabled = controlesActivos;
        }

        int total = inventario.ValorTotal();
        GUI.enabled = controlesActivos && total > 0;
        if (DibujarBoton(new Rect(238f, 367f, 280f, 34f), $"Vender todo · {total} monedas", false))
        {
            int importe = inventario.VenderTodo();
            mensajeVenta = $"Vendiste toda la carga. +{importe} monedas.";
        }
        GUI.enabled = controlesActivos;
        if (DibujarBoton(new Rect(595f, 367f, 120f, 34f), "Cerrar", false))
            seleccion = -1;

        string estado = mensajeVenta ?? (total > 0 ? "Elige cuánto vender." : "Tu mochila está vacía.");
        GUI.Label(new Rect(230f, 399f, 500f, 22f), estado, etiqueta);
    }

    private void DibujarHerrero(InventarioMinero inventario)
    {
        Rect panel = new(185f, 93f, 590f, 330f);
        DibujarMarco(panel, Fondo, Borde);
        GUI.Label(new Rect(205f, 104f, 550f, 28f), "Picos del herrero", titulo);

        Rect escaparate = new(276f, 140f, 408f, 137f);
        DibujarMarco(escaparate, new Color(0.16f, 0.111f, 0.074f), Borde);
        if (imagenesPicos != null)
        {
            GUI.BeginGroup(escaparate);
            for (int i = 0; i < InventarioMinero.TotalPicos; i++)
            {
                float centro = escaparate.width / 2f + (i - posicionCarrusel) * escaparate.width;
                GUI.DrawTextureWithTexCoords(new Rect(centro - 66f, 2f, 132f, 132f),
                    imagenesPicos, new Rect((float)i / InventarioMinero.TotalPicos, 0f, 1f / InventarioMinero.TotalPicos, 1f));
            }
            GUI.EndGroup();
        }

        bool controlesActivos = GUI.enabled;
        GUI.enabled = controlesActivos && picoMostrado > 0;
        if (DibujarBoton(new Rect(214f, 187f, 48f, 40f), "<", false))
            picoMostrado--;
        GUI.enabled = controlesActivos && picoMostrado + 1 < InventarioMinero.TotalPicos;
        if (DibujarBoton(new Rect(698f, 187f, 48f, 40f), ">", false))
            picoMostrado++;
        GUI.enabled = controlesActivos;

        InventarioMinero.Pico pico = InventarioMinero.ObtenerPico(picoMostrado);
        GUI.Label(new Rect(214f, 281f, 532f, 24f), pico.Nombre, titulo);
        string vetas = pico.Potencia == 1 ? "Piedra y carbón" : "Incluye vetas de cobre";
        GUI.Label(new Rect(214f, 305f, 532f, 23f), $"{pico.Dano} de daño · Potencia {pico.Potencia} · {vetas}", etiqueta);

        bool equipado = picoMostrado == inventario.NivelPico;
        bool adquirido = picoMostrado < inventario.NivelPico;
        bool requiereAnterior = picoMostrado > inventario.NivelPico + 1;
        int faltan = Mathf.Max(0, pico.Precio - inventario.Monedas);
        GUI.enabled = controlesActivos && !equipado && !adquirido && !requiereAnterior && faltan == 0
            && Mathf.Abs(posicionCarrusel - picoMostrado) < 0.01f;
        string accion = equipado ? "Equipado" : adquirido ? "Ya adquirido" : $"Comprar · {pico.Precio} monedas";
        if (DibujarBoton(new Rect(218f, 339f, 285f, 35f), accion, false))
            inventario.ComprarPico(picoMostrado);
        GUI.enabled = controlesActivos;

        if (DibujarBoton(new Rect(623f, 339f, 120f, 35f), "Cerrar", false))
            seleccion = -1;

        if (!equipado && !adquirido)
        {
            string estado;
            if (requiereAnterior)
                estado = $"Primero compra el {InventarioMinero.ObtenerPico(picoMostrado - 1).Nombre.ToLowerInvariant()}.";
            else
                estado = faltan > 0 ? $"Te faltan {faltan} monedas." : "El pico se equipa al comprarlo.";
            GUI.Label(new Rect(214f, 384f, 532f, 23f), estado, etiqueta);
        }
    }

    private void DibujarTextoMapa(Rect rect, string texto, bool resaltado = false)
    {
        Rect sombra = new(rect.x + 1f, rect.y + 1f, rect.width, rect.height);
        GUI.Label(sombra, texto, sombraMapa);
        textoMapa.normal.textColor = resaltado ? Oro : Marfil;
        GUI.Label(rect, texto, textoMapa);
    }

    private bool DibujarBotonMapa(Rect rect, string texto, bool principal = false, bool comercio = false, bool cerca = false)
    {
        bool cursorEncima = GUI.enabled && rect.Contains(Event.current.mousePosition);
        if (cursorEncima || cerca)
        {
            float opacidad = cursorEncima ? 0.88f : principal || comercio ? 0.76f : 0.58f;
            DibujarMarco(rect, new Color(0.10f, 0.06f, 0.035f, opacidad), BordeIndicador);
        }
        else if (principal)
            DibujarMarco(rect, FondoIndicador, BordeIndicador);
        else if (comercio)
            DibujarMarco(rect, FondoComercio, BordeComercio);

        DibujarTextoMapa(rect, texto, cursorEncima || cerca);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    private bool DibujarBoton(Rect rect, string texto, bool activo)
    {
        bool resaltado = activo || rect.Contains(Event.current.mousePosition);
        DibujarMarco(rect, resaltado ? new Color(0.28f, 0.17f, 0.085f) : Fondo, resaltado ? Oro : Borde);
        return GUI.Button(rect, texto, etiqueta);
    }

    private static void DibujarMarco(Rect rect, Color interior, Color borde)
    {
        Color anterior = GUI.color;
        GUI.color = borde;
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 1f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x, rect.y + 1f, 1f, rect.height - 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.xMax - 1f, rect.y + 1f, 1f, rect.height - 2f), Texture2D.whiteTexture);
        GUI.color = interior;
        GUI.DrawTexture(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f), Texture2D.whiteTexture);
        GUI.color = anterior;
    }

    private void PrepararEstilos()
    {
        if (etiqueta != null)
            return;

        etiqueta = new GUIStyle(GUIStyle.none) { alignment = TextAnchor.MiddleCenter, fontSize = 17, fontStyle = FontStyle.Bold };
        etiqueta.normal.textColor = Marfil;
        etiqueta.hover.textColor = Oro;
        etiqueta.active.textColor = Oro;
        etiqueta.focused.textColor = Oro;
        titulo = new GUIStyle(etiqueta) { fontSize = 21 };
        titulo.normal.textColor = Oro;
        textoMapa = new GUIStyle(etiqueta) { fontSize = 16, fontStyle = FontStyle.Normal };
        sombraMapa = new GUIStyle(textoMapa);
        sombraMapa.normal.textColor = new Color(0.11f, 0.07f, 0.04f, 0.9f);
    }
}
