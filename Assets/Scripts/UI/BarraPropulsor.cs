using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Barra del propulsor en el HUD (placa abajo al centro). Lee el PropulsorJugador del astronauta:
///   * el relleno muestra la carga; cian cuando hay de sobra, ámbar a medias, rojo casi vacía;
///   * parpadea en blanco mientras propulsa y en rojo si se agotó;
///   * se atenúa cuando está llena y sin usar, para no estorbar.
/// La crea el menú  Solar Adventure > Jugador > Agregar propulsor (Shift).
/// </summary>
public class BarraPropulsor : MonoBehaviour
{
    public PropulsorJugador propulsor;
    public Image relleno;
    public Image placa;
    public TMP_Text etiqueta;

    public Color colorLleno = new Color(0.35f, 0.9f, 1f, 1f);
    public Color colorMedio = new Color(1f, 0.72f, 0.25f, 1f);
    public Color colorBajo = new Color(1f, 0.3f, 0.25f, 1f);
    [Range(0f, 1f)] public float opacidadEnReposo = 0.55f;

    private CanvasGroup grupo;
    private Color colorPlaca;

    private void Awake()
    {
        grupo = GetComponent<CanvasGroup>();
        if (grupo == null) grupo = gameObject.AddComponent<CanvasGroup>();
        if (placa != null) colorPlaca = placa.color;
    }

    private void Update()
    {
        if (propulsor == null)
        {
            propulsor = FindFirstObjectByType<PropulsorJugador>();
            if (propulsor == null) { grupo.alpha = 0f; return; }
        }

        float c = propulsor.Carga01;
        float t = Time.unscaledTime;

        Color color = c > 0.5f ? Color.Lerp(colorMedio, colorLleno, (c - 0.5f) * 2f)
                               : Color.Lerp(colorBajo, colorMedio, c * 2f);
        if (propulsor.Activo) color = Color.Lerp(color, Color.white, 0.25f + 0.25f * Mathf.Sin(t * 20f));
        if (propulsor.Agotado) color = Color.Lerp(colorBajo, colorBajo * 0.5f, 0.5f + 0.5f * Mathf.Sin(t * 10f));

        if (relleno != null)
        {
            relleno.fillAmount = c;
            relleno.color = color;
        }
        if (placa != null) placa.color = propulsor.Agotado ? Color.Lerp(colorPlaca, colorBajo, 0.6f) : colorPlaca;
        if (etiqueta != null) etiqueta.color = propulsor.Activo ? Color.white : new Color(1f, 1f, 1f, 0.7f);

        float objetivo = (c >= 0.999f && !propulsor.Activo) ? opacidadEnReposo : 1f;
        grupo.alpha = Mathf.MoveTowards(grupo.alpha, objetivo, Time.unscaledDeltaTime * 3f);
    }
}
