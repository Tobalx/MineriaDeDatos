using UnityEngine;
using UnityEngine.InputSystem;

public sealed class MineroSuperficie
{
    private const float Velocidad = 205f;
    private readonly Texture2D atlas = Resources.Load<Texture2D>("EnanoCaminata");
    private readonly Texture2D atlasDescanso = Resources.Load<Texture2D>("EnanoDescanso");
    private readonly Texture2D atlasGolpe = Resources.Load<Texture2D>("EnanoGolpe");
    private readonly System.Func<Vector2, bool> bloqueaMina;
    private float golpeRestante;

    public MineroSuperficie(System.Func<Vector2, bool> bloqueaMina)
    {
        this.bloqueaMina = bloqueaMina;
    }

    public bool Golpeando => golpeRestante > 0f;

    public void IniciarGolpe(Vector2 objetivo)
    {
        golpeRestante = MineriaPrimerPiso.DuracionGolpe;
        destinoMina = null;
        caminando = false;
        tiempoDescanso = 0f;
        Mirar(objetivo - posicion);
    }
    private readonly Vector2[] destinos = {
        new(480f, 184f), new(192f, 426f), new(768f, 426f)
    };
    private Vector2 posicion = new(480f, 358f);
    private int destino = -1;
    private Vector2? destinoMina;
    private int direccion;
    private float tiempoCaminata;
    private float tiempoDescanso;
    private bool caminando;

    public bool EnMina { get; private set; }
    public Vector2 Posicion => posicion;
    public bool CercaDeEntrada => !EnMina && CercaDeLugar(0);

    public bool CercaDeLugar(int lugar) => (posicion - destinos[lugar]).sqrMagnitude <= 65f * 65f;
    public bool CercaDeSalida => (posicion - GaleriaInicial.Salida).sqrMagnitude <= 65f * 65f;

    public bool CercaDeBajada => GaleriaInicial.TieneBajada && (posicion - GaleriaInicial.Escalera).sqrMagnitude <= 72f * 72f;

    public void CambiarMapa(int piso, bool vieneDeAbajo)
    {
        EnMina = piso > 0;
        golpeRestante = 0f;
        destinoMina = null;
        posicion = !EnMina ? new Vector2(470f, 302f)
            : vieneDeAbajo ? GaleriaInicial.Escalera + new Vector2(0f, 52f)
            : GaleriaInicial.Entrada;
        destino = -1;
        direccion = 0;
        caminando = false;
        tiempoCaminata = 0f;
        tiempoDescanso = 0f;
    }

    public void IrAPunto(Vector2 punto)
    {
        if (EnMina && EnCamino(punto))
            destinoMina = punto;
    }

    public void IrA(int lugar)
    {
        destino = lugar;
    }

    public int Actualizar(float delta)
    {
        if (Golpeando)
        {
            golpeRestante = Mathf.Max(0f, golpeRestante - delta);
            return -1;
        }

        Keyboard teclado = Keyboard.current;
        Vector2 entrada = teclado == null ? Vector2.zero : new Vector2(
            Eje(teclado.dKey.isPressed || teclado.rightArrowKey.isPressed, teclado.aKey.isPressed || teclado.leftArrowKey.isPressed),
            Eje(teclado.sKey.isPressed || teclado.downArrowKey.isPressed, teclado.wKey.isPressed || teclado.upArrowKey.isPressed));

        Vector2 previa = posicion;
        int llegada = -1;
        if (entrada != Vector2.zero)
        {
            destino = -1;
            destinoMina = null;
            DarPaso(entrada.normalized * (Velocidad * delta));
        }
        else if (destinoMina.HasValue)
        {
            Vector2 objetivo = destinoMina.Value;
            DarPaso(Vector2.MoveTowards(posicion, objetivo, Velocidad * delta) - posicion);
            if ((posicion - objetivo).sqrMagnitude < 0.1f || (posicion == previa && delta > 0f))
                destinoMina = null;
        }
        else if (destino >= 0)
        {
            Vector2 objetivo = destinos[destino];
            Vector2 proximo = objetivo;
            if (objetivo.y < 390f && Mathf.Abs(posicion.x - 480f) > 1f && posicion.y >= 390f)
                proximo = new Vector2(480f, posicion.y);
            else if (objetivo.y >= 390f && posicion.y < 390f)
                proximo = new Vector2(480f, 426f);

            posicion = Vector2.MoveTowards(posicion, proximo, Velocidad * delta);
            if (posicion == objetivo)
            {
                llegada = destino;
                destino = -1;
            }
        }

        Vector2 movimiento = posicion - previa;
        caminando = movimiento.sqrMagnitude > 0.0001f;
        if (caminando)
        {
            Mirar(movimiento);
            tiempoCaminata += delta;
            tiempoDescanso = 0f;
        }
        else
        {
            tiempoCaminata = 0f;
            tiempoDescanso = Mathf.Repeat(tiempoDescanso + delta, 2.4f);
        }

        if (teclado != null && teclado.eKey.wasPressedThisFrame)
        {
            if (EnMina)
                return CercaDeSalida ? 0 : CercaDeBajada ? 3 : -1;
            for (int i = 0; i < destinos.Length; i++)
            {
                if (CercaDeLugar(i))
                    return i;
            }
        }

        return llegada;
    }

    public void Dibujar(Vector2 origen)
    {
        if (Golpeando && atlasGolpe != null)
        {
            float transcurrido = MineriaPrimerPiso.DuracionGolpe - golpeRestante;
            int pose = transcurrido < 0.14f ? 0 : transcurrido < 0.28f ? 1 : transcurrido < 0.43f ? 2 : 3;
            Vector2 punto = posicion - origen;
            Rect zona = new(punto.x - 67f, punto.y - 112f, 134f, 114f);
            GUI.DrawTextureWithTexCoords(zona, atlasGolpe, new Rect(pose / 4f, (7 - direccion) / 8f, 1f / 4f, 1f / 8f));
            return;
        }

        Texture2D textura = caminando ? atlas : atlasDescanso;
        if (textura == null)
            return;

        int columnas = caminando ? 6 : 12;
        int fotograma = caminando
            ? Mathf.FloorToInt(tiempoCaminata * 12f) % columnas
            : Mathf.FloorToInt(tiempoDescanso * columnas / 2.4f) % columnas;

        Rect recorte = new((float)fotograma / columnas, (7 - direccion) / 8f, 1f / columnas, 1f / 8f);
        Vector2 pantalla = posicion - origen;
        Rect sprite = new(pantalla.x - 41f, pantalla.y - 86f, 82f, 88f);
        GUI.DrawTextureWithTexCoords(sprite, textura, recorte);
    }

    private void Mirar(Vector2 movimiento)
    {
        int angulo = Mathf.RoundToInt(Mathf.Atan2(movimiento.x, movimiento.y) * Mathf.Rad2Deg / 45f);
        direccion = (angulo + 8) % 8;
    }

    private void DarPaso(Vector2 paso)
    {
        Vector2 horizontal = posicion + new Vector2(paso.x, 0f);
        if (EnCamino(horizontal))
            posicion = horizontal;
        Vector2 vertical = posicion + new Vector2(0f, paso.y);
        if (EnCamino(vertical))
            posicion = vertical;
    }

    private static int Eje(bool positivo, bool negativo) => (positivo ? 1 : 0) - (negativo ? 1 : 0);

    private bool EnCamino(Vector2 punto)
    {
        if (EnMina)
            return GaleriaInicial.SePuedeCaminar(punto) && !bloqueaMina(punto);

        return (punto.x >= 424f && punto.x <= 510f && punto.y >= 177f && punto.y <= 505f)
            || (punto.x >= 126f && punto.x <= 835f && punto.y >= 385f && punto.y <= 435f);
    }
}
