using UnityEngine;

/// <summary>
/// Propulsor del astronauta: mientras se mantiene Shift izquierdo (y el jugador se mueve) multiplica su velocidad
/// durante un tiempo limitado. La carga se gasta al usarlo y se recarga sola al soltarlo. Si se agota del todo,
/// no se puede volver a usar hasta recuperar un mínimo (así no "tartamudea" con la barra casi vacía).
///
/// Va en el astronauta, junto a AstronautPlayer. La barra del HUD (BarraPropulsor) lee Carga01 / Activo / Agotado.
/// Lo añade el menú  Solar Adventure > Jugador > Agregar propulsor (Shift).
/// </summary>
[DisallowMultipleComponent]
public class PropulsorJugador : MonoBehaviour
{
    [Header("Propulsión")]
    public KeyCode tecla = KeyCode.LeftShift;
    [Tooltip("Multiplica la velocidad del astronauta mientras el propulsor está encendido (2 = doble).")]
    public float multiplicador = 2f;
    [Tooltip("Segundos de propulsión con la barra llena.")]
    public float duracion = 3f;
    [Tooltip("Segundos para recargar la barra de vacía a llena.")]
    public float tiempoRecarga = 5f;
    [Tooltip("Segundos de espera tras soltar Shift antes de empezar a recargar.")]
    public float esperaRecarga = 0.6f;
    [Tooltip("Si la barra se vacía del todo, hay que recargar hasta esta fracción para volver a usarlo.")]
    [Range(0f, 1f)] public float minimoTrasAgotar = 0.3f;
    [Tooltip("Las animaciones de caminar van más rápido mientras propulsa (1 = igual).")]
    public float velocidadAnimacion = 1.5f;

    [Header("Sonido")]
    [Tooltip("Sonido de propulsión. Se repite en bucle mientras está encendido.")]
    public AudioClip sonidoPropulsion;
    [Tooltip("Sonido opcional al agotarse la barra.")]
    public AudioClip sonidoAgotado;
    [Range(0f, 1f)] public float volumen = 0.7f;
    [Tooltip("Segundos de fundido del sonido al encender / apagar.")]
    public float fundido = 0.12f;

    [Header("Efecto visual (opcional)")]
    [Tooltip("Partículas (p. ej. llamas en la mochila) que se encienden al propulsar.")]
    public ParticleSystem efecto;

    /// <summary>Carga de 0 (vacía) a 1 (llena).</summary>
    public float Carga01 { get; private set; } = 1f;
    /// <summary>True mientras el propulsor está empujando.</summary>
    public bool Activo { get; private set; }
    /// <summary>True si se vació y aún no recuperó el mínimo para volver a usarlo.</summary>
    public bool Agotado { get; private set; }

    private AstronautPlayer.AstronautPlayer jugador;
    private Animator anim;
    private AudioSource fuente;
    private float esperaRestante;

    private void Awake()
    {
        jugador = GetComponent<AstronautPlayer.AstronautPlayer>();
        anim = GetComponentInChildren<Animator>();

        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.loop = true;
        fuente.spatialBlend = 0f;   // es el propio jugador: se oye igual por los dos lados
        fuente.volume = 0f;

        // Sin sonido propio: se usa el de los ajustes de sonido (5 · Propulsor del jugador).
        SonidosJuego sonidos = SonidosJuego.Actual;
        if (sonidoPropulsion == null && sonidos != null && sonidos.propulsorJugador.HasClip)
        {
            sonidoPropulsion = sonidos.propulsorJugador.Elegir();
            volumen = sonidos.propulsorJugador.volume;
        }
    }

    private void OnDisable()
    {
        Aplicar(false);
        if (fuente != null) fuente.Stop();
    }

    private void Update()
    {
        // En pausa (timeScale 0) no se gasta ni recarga, y el sonido se calla.
        if (Time.timeScale <= 0f)
        {
            if (fuente.isPlaying) fuente.Pause();
            return;
        }

        bool moviendo = Mathf.Abs(Input.GetAxisRaw("Horizontal")) + Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.1f;
        bool quiere = Input.GetKey(tecla) && moviendo && !Agotado && Carga01 > 0f;
        float dt = Time.deltaTime;

        if (quiere)
        {
            Carga01 = Mathf.Max(0f, Carga01 - dt / Mathf.Max(0.1f, duracion));
            esperaRestante = esperaRecarga;
            if (Carga01 <= 0f)
            {
                Agotado = true;
                quiere = false;
                if (sonidoAgotado != null) fuente.PlayOneShot(sonidoAgotado, volumen);
            }
        }
        else if (esperaRestante > 0f)
        {
            esperaRestante -= dt;
        }
        else
        {
            Carga01 = Mathf.Min(1f, Carga01 + dt / Mathf.Max(0.1f, tiempoRecarga));
            if (Agotado && Carga01 >= minimoTrasAgotar) Agotado = false;
        }

        Aplicar(quiere);
        Sonido(quiere, dt);
    }

    private void Aplicar(bool encendido)
    {
        if (Activo == encendido) return;
        Activo = encendido;
        if (jugador != null) jugador.multiplicadorVelocidad = encendido ? multiplicador : 1f;
        if (anim != null) anim.speed = encendido ? velocidadAnimacion : 1f;
        if (efecto != null)
        {
            if (encendido) efecto.Play();
            else efecto.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void Sonido(bool encendido, float dt)
    {
        if (sonidoPropulsion == null) return;
        if (fuente.clip != sonidoPropulsion) fuente.clip = sonidoPropulsion;

        float paso = fundido > 0f ? dt / fundido : 1f;
        float objetivo = encendido ? volumen : 0f;
        fuente.volume = Mathf.MoveTowards(fuente.volume, objetivo, paso * volumen);

        if (encendido && !fuente.isPlaying) fuente.Play();
        else if (!encendido && fuente.isPlaying && fuente.volume <= 0.001f) fuente.Stop();
    }
}
