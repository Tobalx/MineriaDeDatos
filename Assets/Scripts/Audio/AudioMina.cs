using UnityEngine;

// Mantiene un fondo por zona y un canal separado para los impactos del pico.
public sealed class AudioMina
{
    private readonly AudioSource fondo;
    private readonly AudioSource efectos;
    private readonly AudioClip menu = Resources.Load<AudioClip>("Audio/Menu");
    private readonly AudioClip superficie = Resources.Load<AudioClip>("Audio/Superficie");
    private readonly AudioClip mina = Resources.Load<AudioClip>("Audio/Mina");
    private readonly AudioClip[] golpes = {
        Resources.Load<AudioClip>("Audio/Pico1"),
        Resources.Load<AudioClip>("Audio/Pico2"),
        Resources.Load<AudioClip>("Audio/Pico3")
    };
    private const string ClaveVolumen = "AudioMina.VolumenGeneral";
    private int siguienteGolpe;
    private float volumenFondo;
    public float VolumenGeneral { get; private set; }

    public AudioMina(GameObject objeto)
    {
        fondo = objeto.AddComponent<AudioSource>();
        fondo.playOnAwake = false;
        fondo.loop = true;
        var canalPico = new GameObject("Sonido del pico");
        canalPico.transform.SetParent(objeto.transform, false);
        efectos = canalPico.AddComponent<AudioSource>();
        efectos.playOnAwake = false;

        VolumenGeneral = Mathf.Clamp01(PlayerPrefs.GetFloat(ClaveVolumen, 1f));
        AplicarVolumen();
    }

    public void ReproducirMenu() => CambiarFondo(menu, 0.56f);
    public void ReproducirSuperficie() => CambiarFondo(superficie, 0.75f);
    public void ReproducirMina() => CambiarFondo(mina, 0.67f);

    private void CambiarFondo(AudioClip clip, float volumen)
    {
        if (fondo.clip == clip && fondo.isPlaying)
            return;

        fondo.Stop();
        efectos.Stop();
        fondo.clip = clip;
        volumenFondo = volumen;
        AplicarVolumen();
        if (clip != null)
            fondo.Play();
    }

    public void AjustarVolumen(float volumen)
    {
        VolumenGeneral = Mathf.Clamp01(volumen);
        AplicarVolumen();
        PlayerPrefs.SetFloat(ClaveVolumen, VolumenGeneral);
    }

    public void GuardarVolumen() => PlayerPrefs.Save();

    private void AplicarVolumen()
    {
        fondo.volume = volumenFondo * VolumenGeneral;
        efectos.volume = VolumenGeneral;
    }

    public void GolpearRoca()
    {
        AudioClip clip = golpes[siguienteGolpe];
        siguienteGolpe = (siguienteGolpe + 1) % golpes.Length;
        if (clip != null)
            efectos.PlayOneShot(clip, 0.63f);
    }

    public void Pausar()
    {
        fondo.Pause();
        efectos.Pause();
    }

    public void Reanudar()
    {
        fondo.UnPause();
        efectos.UnPause();
    }

    public void Detener()
    {
        fondo.Stop();
        efectos.Stop();
    }
}
