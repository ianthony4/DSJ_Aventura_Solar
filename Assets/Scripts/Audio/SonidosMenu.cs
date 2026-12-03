using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Sonidos de los menús (no hay que poner nada en las escenas; los sonidos se eligen en
/// Solar Adventure > Sonido > Abrir ajustes de sonido, apartado "6 · Menús"):
///   * MÚSICA: en las escenas sin GameManager (menú principal y selección de planetas) suena en bucle,
///     con una entrada suave. Al entrar a un planeta se apaga.
///   * CLIC: cada botón y casilla de cualquier escena (menú, selección, pausa, victoria, derrota) suena al pulsarlo.
///     El clic sobrevive al cambio de escena: al pulsar JUGAR se oye entero aunque se cargue el planeta.
/// </summary>
public class SonidosMenu : MonoBehaviour
{
    private const float SegundosDeEntrada = 1.5f;

    private static SonidosMenu instancia;
    private static bool suscrito;
    private static readonly HashSet<int> conectados = new HashSet<int>();

    private AudioSource musica;
    private AudioSource clic;
    private float volumenMusica;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Arrancar()
    {
        if (!suscrito)
        {
            suscrito = true;
            SceneManager.sceneLoaded += (escena, modo) => Preparar();
        }
        Preparar();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        instancia = null;
        suscrito = false;
        conectados.Clear();
    }

    private static void Preparar()
    {
        SonidosJuego sonidos = SonidosJuego.Actual;
        if (sonidos == null) return;

        if (instancia == null)
        {
            GameObject go = new GameObject("SonidosMenu");
            DontDestroyOnLoad(go);
            instancia = go.AddComponent<SonidosMenu>();
        }
        instancia.ActualizarMusica(sonidos, GameManager.instancia == null);
        instancia.ConectarBotones(sonidos);
    }

    private void Awake()
    {
        musica = gameObject.AddComponent<AudioSource>();
        musica.playOnAwake = false;
        clic = gameObject.AddComponent<AudioSource>();
        clic.playOnAwake = false;
    }

    // ------------------------------------------------------------------ música

    private void ActualizarMusica(SonidosJuego sonidos, bool esMenu)
    {
        if (!esMenu || !sonidos.musicaMenu.HasClip)
        {
            musica.Stop();
            return;
        }
        if (musica.isPlaying) return;   // del menú a la selección (o vuelta al menú): sigue sin cortarse

        sonidos.musicaMenu.Aplicar(musica, true);
        musica.spatialBlend = 0f;
        musica.ignoreListenerPause = true;
        volumenMusica = musica.volume;
        musica.volume = 0f;
        musica.Play();
    }

    private void Update()
    {
        if (musica.isPlaying && musica.volume < volumenMusica)
            musica.volume = Mathf.MoveTowards(musica.volume, volumenMusica, volumenMusica * Time.unscaledDeltaTime / SegundosDeEntrada);
    }

    // ------------------------------------------------------------------ clic

    private void ConectarBotones(SonidosJuego sonidos)
    {
        if (!sonidos.clicMenu.HasClip) return;

        foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (conectados.Add(b.GetInstanceID())) b.onClick.AddListener(SonarClic);
        }
        foreach (Toggle t in FindObjectsByType<Toggle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (conectados.Add(t.GetInstanceID())) t.onValueChanged.AddListener(_ => SonarClic());
        }
    }

    /// <summary>Suena el clic de los menús (también se puede llamar desde un OnClick).</summary>
    public static void SonarClic()
    {
        SonidosJuego sonidos = SonidosJuego.Actual;
        if (instancia == null || sonidos == null || !sonidos.clicMenu.HasClip) return;

        AudioCue cue = sonidos.clicMenu;
        AudioSource s = instancia.clic;
        s.spatialBlend = 0f;
        s.ignoreListenerPause = true;   // se oye también con el juego en pausa
        s.pitch = Random.Range(Mathf.Min(cue.pitchRange.x, cue.pitchRange.y), Mathf.Max(cue.pitchRange.x, cue.pitchRange.y));
        s.PlayOneShot(cue.Elegir(), cue.volume);
    }
}
