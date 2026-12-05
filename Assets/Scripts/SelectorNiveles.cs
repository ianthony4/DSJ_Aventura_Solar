using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// Selección de planeta del menú principal. Los botones Anterior / Siguiente / Jugar llaman a los métodos públicos.
/// Los "Extras visuales" son opcionales (los rellena  Solar Adventure > Menú > Rediseñar selección de planetas):
/// contador "PLANETA 3 / 8", puntos indicadores y una transición suave de la imagen al cambiar de planeta.
/// </summary>
public class SelectorNiveles : MonoBehaviour
{
 
    [System.Serializable]
    public class DatosPlaneta
    {
        public string nombre;
        [TextArea(3, 10)] 
        public string informacionEducativa;
        public Sprite imagenDelPlaneta;
        public string nombreDeLaEscena; 
        [Tooltip("Marcado = el planeta aún no se puede jugar: el botón Jugar muestra PRÓXIMAMENTE...")]
        public bool proximamente;
    }

    
    public DatosPlaneta[] listaDePlanetas; 

    public Image imagenDisplay;
    public TextMeshProUGUI textoNombre;
    public TextMeshProUGUI textoInfo;
    public Button botonJugar;

    [Header("Extras visuales (opcional)")]
    public TextMeshProUGUI textoIndice;
    public Image[] indicadores;
    public Color colorIndicadorActivo = new Color(0.5f, 0.9f, 1f, 1f);
    public Color colorIndicadorInactivo = new Color(1f, 1f, 1f, 0.25f);
    [Tooltip("Segundos de la transición de la imagen al cambiar de planeta (0 = sin transición).")]
    public float duracionTransicion = 0.25f;

    [Header("Planetas en preparación")]
    [Tooltip("Escenas que aún no se pueden jugar (además de las marcadas con 'proximamente'). Los gaseosos necesitan la jugabilidad con la nave.")]
    public string[] escenasProximamente = { "Jupiter", "Saturno", "Uranus", "Neptuno" };
    [Tooltip("Botón Jugar de la pantalla de selección. Si está vacío se busca por el nombre 'Btn_JugarNivel'.")]
    public Button botonJugarNivel;
    public string textoProximamente = "PRÓXIMAMENTE...";
    [Tooltip("Tamaño del texto PRÓXIMAMENTE respecto al de JUGAR (0,5 = la mitad), para que quepa en el botón.")]
    [Range(0.3f, 1f)] public float escalaTextoProximamente = 0.5f;
    [Tooltip("Tamaño del aviso respecto a la descripción del planeta.")]
    [Range(0.5f, 1f)] public float escalaAviso = 0.8f;
    public Color colorBotonProximamente = new Color(0.45f, 0.45f, 0.5f, 1f);
    [TextArea(2, 4)]
    public string avisoProximamente = "<color=#FFC85A><b>MISIÓN EN PREPARACIÓN:</b> en los planetas gaseosos no hay suelo firme; aquí pilotarás la nave.</color>";

    private int indiceActual = 0; 
    private TMP_Text etiquetaJugar;
    private string textoJugarOriginal;
    private Image fondoJugar;
    private Color colorJugarOriginal;
    private Coroutine sacudida;
    private Coroutine transicion;

    void Start()
    {
        PrepararBotonJugar();
        ActualizarVisuales();
    }

    private void PrepararBotonJugar()
    {
        if (botonJugarNivel == null)
        {
            foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (b.name == "Btn_JugarNivel") { botonJugarNivel = b; break; }
        }
        if (botonJugarNivel == null) return;
        etiquetaJugar = botonJugarNivel.GetComponentInChildren<TMP_Text>(true);
        if (etiquetaJugar != null) textoJugarOriginal = etiquetaJugar.text;
        fondoJugar = botonJugarNivel.targetGraphic as Image;
        if (fondoJugar != null) colorJugarOriginal = fondoJugar.color;
    }

    /// <summary>True si el planeta aún no se puede jugar (marcado o en la lista de escenas en preparación).</summary>
    public bool EsProximamente(int indice)
    {
        if (listaDePlanetas == null || indice < 0 || indice >= listaDePlanetas.Length) return false;
        DatosPlaneta p = listaDePlanetas[indice];
        if (p.proximamente) return true;
        if (escenasProximamente != null)
            foreach (string e in escenasProximamente)
                if (!string.IsNullOrEmpty(e) && e == p.nombreDeLaEscena) return true;
        return false;
    }

   
    public void SiguientePlaneta()
    {
        indiceActual++;

        if (indiceActual >= listaDePlanetas.Length)
        {
            indiceActual = 0;
        }

        ActualizarVisuales();
    }

    public void PlanetaAnterior()
    {
        indiceActual--;

        
        if (indiceActual < 0)
        {
            indiceActual = listaDePlanetas.Length - 1;
        }

        ActualizarVisuales();
    }

    void ActualizarVisuales()
    {
        if (listaDePlanetas == null || listaDePlanetas.Length == 0) return;
        DatosPlaneta planetaActual = listaDePlanetas[indiceActual];

        if (textoNombre != null) textoNombre.text = planetaActual.nombre;
        bool bloqueado = EsProximamente(indiceActual);
        if (textoInfo != null)
            textoInfo.text = bloqueado && !string.IsNullOrEmpty(avisoProximamente)
                ? planetaActual.informacionEducativa + "\n\n<size=" + Mathf.RoundToInt(escalaAviso * 100f) + "%>" + avisoProximamente + "</size>"
                : planetaActual.informacionEducativa;
        if (etiquetaJugar != null) etiquetaJugar.text = bloqueado
            ? "<size=" + Mathf.RoundToInt(escalaTextoProximamente * 100f) + "%>" + textoProximamente + "</size>"
            : textoJugarOriginal;
        if (fondoJugar != null) fondoJugar.color = bloqueado ? colorBotonProximamente : colorJugarOriginal;
        if (imagenDisplay != null) imagenDisplay.sprite = planetaActual.imagenDelPlaneta;
        if (textoIndice != null) textoIndice.text = "PLANETA " + (indiceActual + 1) + " / " + listaDePlanetas.Length;

        if (indicadores != null)
        {
            for (int i = 0; i < indicadores.Length; i++)
            {
                if (indicadores[i] == null) continue;
                bool activo = i == indiceActual;
                indicadores[i].color = activo ? colorIndicadorActivo : colorIndicadorInactivo;
                indicadores[i].rectTransform.localScale = Vector3.one * (activo ? 1.35f : 1f);
            }
        }

        if (imagenDisplay != null && duracionTransicion > 0f && isActiveAndEnabled)
        {
            if (transicion != null) StopCoroutine(transicion);
            transicion = StartCoroutine(Transicion());
        }
    }

    // La imagen del planeta aparece con un fundido y un pequeño "zoom" (tiempo real: no depende de Time.timeScale).
    private IEnumerator Transicion()
    {
        Transform t = imagenDisplay.transform;
        Color c = imagenDisplay.color;
        float tiempo = 0f;
        while (tiempo < duracionTransicion)
        {
            tiempo += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, tiempo / duracionTransicion);
            t.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, k);
            imagenDisplay.color = new Color(c.r, c.g, c.b, k);
            yield return null;
        }
        t.localScale = Vector3.one;
        imagenDisplay.color = new Color(c.r, c.g, c.b, 1f);
        transicion = null;
    }

    public void JugarNivelSeleccionado()
    {
        if (EsProximamente(indiceActual))
        {
            // Aún no disponible: el botón "niega" con una sacudida en vez de cargar la escena.
            if (botonJugarNivel != null && isActiveAndEnabled)
            {
                if (sacudida != null) StopCoroutine(sacudida);
                sacudida = StartCoroutine(Sacudir(botonJugarNivel.transform));
            }
            return;
        }
        string escenaACargar = listaDePlanetas[indiceActual].nombreDeLaEscena;
        SceneManager.LoadScene(escenaACargar);
    }

    private IEnumerator Sacudir(Transform t)
    {
        Vector3 origen = t.localPosition;
        float tiempo = 0f;
        const float duracion = 0.35f;
        while (tiempo < duracion)
        {
            tiempo += Time.unscaledDeltaTime;
            float amortiguado = 1f - tiempo / duracion;
            t.localPosition = origen + Vector3.right * Mathf.Sin(tiempo * 60f) * 12f * amortiguado;
            yield return null;
        }
        t.localPosition = origen;
        sacudida = null;
    }
}
