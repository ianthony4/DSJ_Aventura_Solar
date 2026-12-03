using UnityEngine;
using UnityEngine.AI;

// Enjambre de arácnidos (mode = ENJAMBRE): flocking de Reynolds (Boids, 1987) sobre el steering de AIMob.
//
//   Cada frame suma cinco fuerzas con su peso:
//     Separación : se aparta de los vecinos demasiado cercanos (no se amontonan; al atacar rodean al jugador).
//     Alineación : copia el rumbo medio de sus vecinos (el grupo se mueve como una manada).
//     Cohesión   : va hacia el centro de sus vecinos (el grupo no se dispersa).
//     Objetivo   : la meta del estado actual (abajo).
//     Contención : un NavMesh.Raycast hacia delante lo aparta de bordes y obstáculos.
//
//   FSM del enjambre (el estado lo comparten todos gracias a Bandada):
//     PATROL : deambulan juntos sin alejarse de su zona.
//     SEEK   : en cuanto UNO ve al jugador avisa a todo el grupo (contagio de alarma) y lo persiguen juntos;
//              lejos siguen la ruta del NavMesh, cerca se lanzan directo y la separación hace que lo rodeen.
//     SEARCH : van juntos a la última posición conocida (también acuden a alertas de la RedTactica).
//     HUIR   : una explosión cerca los dispersa; al pasar el pánico la cohesión los vuelve a reunir.
public partial class AIMob
{
    [Header("Enjambre - Grupo")]
    [Tooltip("Los arácnidos con el mismo número forman un enjambre: se ven entre sí y comparten la alarma.")]
    public int grupoEnjambre = 0;
    [Tooltip("Distancia (m) a la que un compañero cuenta como vecino para alineación y cohesión.")]
    public float radioVecindad = 6f;
    [Tooltip("Distancia (m) por debajo de la cual se aparta de un compañero.")]
    public float radioSeparacion = 1.8f;
    [Tooltip("Ángulo TOTAL (grados) en el que percibe vecinos. 360 = todo alrededor; menos = no ve a los de atrás (más natural).")]
    [Range(90f, 360f)] public float anguloVecindad = 270f;

    [Header("Enjambre - Pesos del flocking")]
    public float pesoSeparacion = 2.2f;
    public float pesoAlineacion = 1.0f;
    public float pesoCohesion = 0.9f;
    [Tooltip("Peso de la meta del estado (deambular, perseguir, buscar, huir).")]
    public float pesoObjetivo = 1.2f;
    [Tooltip("Peso de la fuerza que lo aparta de bordes del NavMesh y obstáculos.")]
    public float pesoContencion = 2.5f;
    [Tooltip("Metros por delante en los que busca bordes u obstáculos.")]
    public float distanciaContencion = 3f;

    [Header("Enjambre - Comportamiento")]
    [Range(0.1f, 1f)] public float factorVelocidadEnjambre = 0.4f;
    [Tooltip("En patrulla no se aleja más de esto (m) de donde empezó.")]
    public float radioZonaEnjambre = 25f;
    [Tooltip("Cerca del jugador (m) deja la ruta del NavMesh y se lanza directo.")]
    public float radioRodeo = 6f;
    [Tooltip("A esta distancia (m) del jugador lo muerde.")]
    public float distanciaMordisco = 1.5f;
    [Tooltip("Daño de cada mordisco (si el jugador tiene SaludJugador; si no, el mordisco es Game Over).")]
    public float danoMordisco = 8f;
    public float enfriamientoMordisco = 1.2f;
    [Tooltip("Una explosión a menos de esta distancia (m, más su radio) lo hace huir.")]
    public float radioPanico = 8f;
    public float tiempoPanico = 1.6f;
    [Tooltip("Segundos que siguen viendo al jugador 'por el grupo' tras el último avistamiento.")]
    public float memoriaAlarma = 0.75f;
    [Tooltip("Segundos que buscan en grupo antes de volver a patrullar.")]
    public float duracionBusquedaEnjambre = 10f;

    private const float IntervaloContencion = 0.1f;

    private readonly NavPathFollower rutaEnjambre = new NavPathFollower();
    private Bandada.Grupo grupo;
    private float finPanico;
    private Vector3 origenPanico;
    private Vector3 metaEnjambre;
    private float tiempoBusquedaEnjambre;
    private float proximoMordisco;
    private float proximaContencion;
    private Vector3 contencionCache;

    // Para los Gizmos: lo que pesó cada fuerza en el último frame.
    private int vecinosActuales;
    private Vector3 fuerzaSeparacion, fuerzaAlineacion, fuerzaCohesion, fuerzaObjetivo, fuerzaContencion;

    private void InitEnjambre()
    {
        currentState = State.PATROL;
        homePosition = transform.position;
        alertaProcesada = RedTactica.ContadorAlertas;
        if (predictor == null) predictor = PredictorJugador.Instancia;

        grupo = Bandada.Unir(grupoEnjambre, this);
        MortarProjectile.AnyExploded += AlExplotarCerca;
    }

    private void SalirDelEnjambre()
    {
        if (grupo == null) return;
        Bandada.Salir(grupo, this);
        grupo = null;
        MortarProjectile.AnyExploded -= AlExplotarCerca;
    }

    private Vector3 UpdateEnjambre(float dt)
    {
        if (grupo == null) return Brake();
        if (Time.time < aturdidoHasta) return Brake();

        // Percibir: lo que ve uno lo sabe todo el enjambre (y el resto de la IA por la RedTactica).
        veJugador = VeAlJugador();
        if (veJugador)
        {
            Vector3 v = predictor != null ? predictor.Velocidad : Vector3.zero;
            grupo.Alarmar(player.position, v);
            RedTactica.ReportarAvistamiento(player.position, v, this);
            alertaProcesada = RedTactica.ContadorAlertas;
        }

        DecidirEstadoEnjambre(dt);

        float velocidadDeseada = maxSpeed;
        if (currentState == State.PATROL) velocidadDeseada = maxSpeed * factorVelocidadEnjambre;
        else if (currentState == State.SEARCH) velocidadDeseada = maxSpeed * factorVelocidadBusqueda;

        // Cuánto pesa cada regla según el estado: al huir se dispersan, al atacar se abren para rodear.
        float kCohesion = 1f, kAlineacion = 1f;
        if (currentState == State.HUIR) { kCohesion = 0f; kAlineacion = 0.3f; }
        else if (currentState == State.SEEK) { kCohesion = 0.35f; kAlineacion = 0.6f; }

        CalcularFlocking(velocidadDeseada);
        fuerzaObjetivo = ObjetivoEnjambre(velocidadDeseada, dt);
        fuerzaContencion = Contencion(velocidadDeseada);

        if (currentState == State.SEEK) IntentarMorder();

        Vector3 total = fuerzaSeparacion * pesoSeparacion
                      + fuerzaAlineacion * (pesoAlineacion * kAlineacion)
                      + fuerzaCohesion * (pesoCohesion * kCohesion)
                      + fuerzaObjetivo * pesoObjetivo
                      + fuerzaContencion * pesoContencion;
        return Vector3.ClampMagnitude(total, maxForce);
    }

    // ---------------- Decidir ----------------

    private void DecidirEstadoEnjambre(float dt)
    {
        State anterior = currentState;

        if (Time.time < finPanico)
        {
            currentState = State.HUIR;
        }
        else if (grupo.EdadAlarma <= memoriaAlarma)
        {
            currentState = State.SEEK;
        }
        else if (currentState == State.SEEK || currentState == State.HUIR)
        {
            // Lo perdieron (o pasó el susto): si la pista es reciente, buscan donde iba el jugador.
            if (grupo.EdadAlarma < duracionBusquedaEnjambre)
            {
                Vector3 extra = Vector3.ClampMagnitude(new Vector3(grupo.UltimaVelocidad.x, 0f, grupo.UltimaVelocidad.z) * 1.5f, 8f);
                EntrarBusquedaEnjambre(grupo.UltimaPosicion + extra);
            }
            else
            {
                currentState = State.PATROL;
            }
        }
        else if (currentState == State.SEARCH)
        {
            tiempoBusquedaEnjambre += dt;
            if (tiempoBusquedaEnjambre > duracionBusquedaEnjambre) currentState = State.PATROL;
        }
        else
        {
            currentState = State.PATROL;
            // Una alerta nueva de otro aliado (dron, mortero, duende) cerca: van a investigar.
            if (RedTactica.ContadorAlertas != alertaProcesada)
            {
                alertaProcesada = RedTactica.ContadorAlertas;
                if (PlanarDistance(transform.position, RedTactica.UltimaPosicion) <= radioRespuestaAlerta)
                {
                    EntrarBusquedaEnjambre(RedTactica.UltimaPosicion);
                }
            }
        }

        if (currentState != anterior) rutaEnjambre.Reset();
    }

    private void EntrarBusquedaEnjambre(Vector3 punto)
    {
        NavMeshHit hit;
        if (NavMesh.SamplePosition(punto, out hit, 5f, NavMesh.AllAreas)) punto = hit.position;
        metaEnjambre = punto;
        tiempoBusquedaEnjambre = 0f;
        currentState = State.SEARCH;
    }

    // ---------------- Las tres reglas de Reynolds ----------------

    private void CalcularFlocking(float velocidadDeseada)
    {
        Vector3 posicion = transform.position;
        Vector3 rumbo = new Vector3(velocity.x, 0f, velocity.z);
        bool tieneRumbo = rumbo.sqrMagnitude > 0.25f;
        if (tieneRumbo) rumbo.Normalize();
        float cosVision = Mathf.Cos(anguloVecindad * 0.5f * Mathf.Deg2Rad);

        Vector3 empuje = Vector3.zero;
        Vector3 sumaVelocidad = Vector3.zero;
        Vector3 sumaPosicion = Vector3.zero;
        int vecinos = 0;
        float r2Vecindad = radioVecindad * radioVecindad;

        for (int i = 0; i < grupo.miembros.Count; i++)
        {
            AIMob otro = grupo.miembros[i];
            if (otro == null || otro == this || otro.muerto) continue;

            Vector3 d = otro.transform.position - posicion;
            d.y = 0f;
            float d2 = d.sqrMagnitude;
            if (d2 > r2Vecindad) continue;

            float distancia = Mathf.Sqrt(d2);

            // Separación: se mira alrededor (360°), cuanto más cerca más empuja.
            if (distancia < radioSeparacion)
            {
                Vector3 lejos = distancia > 0.001f ? -d / distancia : Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                empuje += lejos * (1f - distancia / radioSeparacion);
            }

            // Alineación y cohesión: solo los vecinos que "ve" (no los que tiene justo detrás).
            if (tieneRumbo && distancia > 0.001f && Vector3.Dot(rumbo, d / distancia) < cosVision) continue;
            sumaVelocidad += new Vector3(otro.velocity.x, 0f, otro.velocity.z);
            sumaPosicion += otro.transform.position;
            vecinos++;
        }

        vecinosActuales = vecinos;
        fuerzaSeparacion = empuje.sqrMagnitude > 0.0001f ? Steer(empuje.normalized * velocidadDeseada) : Vector3.zero;

        if (vecinos > 0)
        {
            Vector3 media = sumaVelocidad / vecinos;
            fuerzaAlineacion = media.sqrMagnitude > 0.01f ? Steer(media.normalized * velocidadDeseada) : Vector3.zero;
            fuerzaCohesion = Seek(sumaPosicion / vecinos, velocidadDeseada);
        }
        else
        {
            fuerzaAlineacion = Vector3.zero;
            fuerzaCohesion = Vector3.zero;
        }
    }

    // Steering clásico: velocidad deseada menos la actual, limitado a la fuerza máxima.
    private Vector3 Steer(Vector3 velocidadDeseadaVector)
    {
        Vector3 s = velocidadDeseadaVector - new Vector3(velocity.x, 0f, velocity.z);
        return Vector3.ClampMagnitude(s, maxForce);
    }

    // ---------------- Meta de cada estado ----------------

    private Vector3 ObjetivoEnjambre(float velocidadDeseada, float dt)
    {
        switch (currentState)
        {
            case State.HUIR:
            {
                Vector3 lejos = transform.position - origenPanico;
                lejos.y = 0f;
                if (lejos.sqrMagnitude < 0.01f) lejos = transform.forward;
                return Steer(lejos.normalized * velocidadDeseada);
            }

            case State.SEEK:
            {
                if (player == null) return Vector3.zero;
                bool loVeAlguien = grupo.EdadAlarma <= 0.2f;
                Vector3 objetivo = loVeAlguien ? player.position : grupo.UltimaPosicion;
                float distancia = PlanarDistance(transform.position, objetivo);

                if (distancia <= radioRodeo) return Seek(objetivo, velocidadDeseada);

                // Persecución predictiva: va a donde ESTARÁ el jugador; la ruta la da el NavMesh.
                float horizonte = Mathf.Clamp(distancia / Mathf.Max(0.1f, maxSpeed), 0f, 1.5f);
                Vector3 futuro = loVeAlguien && predictor != null && predictor.Jugador != null ? predictor.Predecir(horizonte) : objetivo;
                return SteerAlongPath(rutaEnjambre, futuro, velocidadDeseada, false, dt);
            }

            case State.SEARCH:
            {
                if (PlanarDistance(transform.position, metaEnjambre) > 3f)
                {
                    return SteerAlongPath(rutaEnjambre, metaEnjambre, velocidadDeseada, true, dt);
                }
                return Wander(dt, velocidadDeseada) + Correa(metaEnjambre, 6f, velocidadDeseada);
            }

            default:
                return Wander(dt, velocidadDeseada) + Correa(homePosition, radioZonaEnjambre, velocidadDeseada);
        }
    }

    // Tira hacia el centro cuando se pasa del radio (más fuerte cuanto más se aleja).
    private Vector3 Correa(Vector3 centro, float radio, float velocidadDeseada)
    {
        float exceso = PlanarDistance(transform.position, centro) - radio;
        if (exceso <= 0f) return Vector3.zero;
        return Seek(centro, velocidadDeseada) * Mathf.Clamp01(exceso / Mathf.Max(1f, radio * 0.3f));
    }

    // ---------------- Contención (bordes del NavMesh y obstáculos) ----------------

    private Vector3 Contencion(float velocidadDeseada)
    {
        if (Time.time < proximaContencion) return contencionCache;
        proximaContencion = Time.time + IntervaloContencion;
        contencionCache = Vector3.zero;

        Vector3 rumbo = new Vector3(velocity.x, 0f, velocity.z);
        if (rumbo.sqrMagnitude < 0.25f) return contencionCache;
        rumbo.Normalize();

        NavMeshHit origen;
        if (!NavMesh.SamplePosition(transform.position, out origen, 2f, NavMesh.AllAreas)) return contencionCache; // sin NavMesh: no hay bordes que evitar

        NavMeshHit borde;
        if (NavMesh.Raycast(origen.position, origen.position + rumbo * distanciaContencion, out borde, NavMesh.AllAreas))
        {
            Vector3 normal = borde.normal;
            normal.y = 0f;
            if (normal.sqrMagnitude < 0.0001f) normal = -rumbo;
            normal.Normalize();

            // Se desliza a lo largo del borde y se aparta de él; más fuerte cuanto más cerca está.
            Vector3 deslizar = Vector3.ProjectOnPlane(rumbo, normal);
            Vector3 deseada = (deslizar + normal).normalized * velocidadDeseada;
            float cercania = 1f - Mathf.Clamp01(borde.distance / distanciaContencion);
            contencionCache = Steer(deseada) * cercania;
        }
        return contencionCache;
    }

    // ---------------- Ataque, pánico y daño ----------------

    private void IntentarMorder()
    {
        if (player == null || Time.time < proximoMordisco) return;
        if (PlanarDistance(transform.position, player.position) > distanciaMordisco) return;
        Morder();
    }

    private void Morder()
    {
        if (muerto || currentState != State.SEEK || Time.time < proximoMordisco) return;
        proximoMordisco = Time.time + enfriamientoMordisco;

        SaludJugador salud = player != null ? player.GetComponentInParent<SaludJugador>() : null;
        if (salud != null)
        {
            salud.TakeDamage(danoMordisco, "te devoró el enjambre de arácnidos");
        }
        else if (GameManager.instancia != null)
        {
            GameManager.instancia.GameOver("te devoró el enjambre de arácnidos");
        }
    }

    private void AlExplotarCerca(MortarImpactInfo info)
    {
        if (muerto) return;
        if (PlanarDistance(transform.position, info.position) > radioPanico + info.blastRadius) return;

        origenPanico = info.position;
        finPanico = Time.time + tiempoPanico * Random.Range(0.8f, 1.2f); // cada uno huye un poco distinto
    }

    private void AlRecibirDanioEnjambre()
    {
        aturdidoHasta = Time.time + tiempoAturdido;
        // Les han atacado: el grupo sabe aproximadamente de dónde viene, aunque nadie lo vea.
        if (grupo != null && player != null && currentState != State.SEEK) grupo.Alarmar(player.position, Vector3.zero);
    }
}
