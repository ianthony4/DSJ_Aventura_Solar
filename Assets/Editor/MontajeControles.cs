using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menú  Solar Adventure > Menú > Agregar pantalla de Controles
/// Abre la escena MainMenu y le añade:
///   * un botón "Controles" en el menú principal, debajo de "Jugar", copiado del botón "Creditos" para que se vea igual;
///   * un panel "Panel_Controles" con la lista de teclas y ratón y un botón "Volver".
/// Lo conecta al MainMenuController (fundido, foco de teclado y ESC para volver funcionan como en los demás paneles).
/// Se puede usar varias veces: borra la versión anterior y la vuelve a crear. Se deshace con Ctrl+Z.
/// Si cambian los controles del juego, edita el texto de <see cref="TextoControles"/> y vuelve a usar el menú.
/// </summary>
public static class MontajeControles
{
    private const string RutaEscena = "Assets/Scenes/MainMenu.unity";
    private const string NombreBoton = "Btn_Controles";
    private const string NombrePanel = "Panel_Controles";

    private static readonly Color ColorFondo = new Color(0.01f, 0.02f, 0.06f, 0.88f);
    private static readonly Color ColorTarjeta = new Color(0.05f, 0.09f, 0.18f, 0.96f);
    private static readonly Color ColorBorde = new Color(0.5f, 0.89f, 1f, 0.55f);

    [MenuItem("Solar Adventure/Menú/Agregar pantalla de Controles", false, 0)]
    public static void Crear()
    {
        if (SceneManager.GetActiveScene().path != RutaEscena)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(RutaEscena);
        }

        MainMenuController[] controladores = Object.FindObjectsByType<MainMenuController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        MainMenuController principal = controladores.FirstOrDefault(c => c.panelMenuPrincipal != null && c.panelMenuPrincipal == c.gameObject)
                                    ?? controladores.FirstOrDefault(c => c.panelMenuPrincipal != null);
        if (principal == null)
        {
            EditorUtility.DisplayDialog("Controles", "No encontré un MainMenuController con el 'Panel Menu Principal' asignado en la escena MainMenu.", "OK");
            return;
        }

        Transform menu = principal.panelMenuPrincipal.transform;
        Transform canvas = menu.parent;

        Button plantillaBoton = Buscar<Button>(menu, "Btn_Creditos") ?? menu.GetComponentsInChildren<Button>(true).FirstOrDefault();
        if (plantillaBoton == null)
        {
            EditorUtility.DisplayDialog("Controles", "El menú principal no tiene ningún botón que copiar.", "OK");
            return;
        }
        Button plantillaVolver = (principal.panelCreditos != null ? principal.panelCreditos.GetComponentsInChildren<Button>(true).FirstOrDefault() : null)
                              ?? plantillaBoton;
        TMP_Text textoPlantilla = plantillaBoton.GetComponentInChildren<TMP_Text>(true);
        TMP_FontAsset fuente = textoPlantilla != null ? textoPlantilla.font : TMP_Settings.defaultFontAsset;

        Undo.SetCurrentGroupName("Agregar pantalla de Controles");
        int grupoUndo = Undo.GetCurrentGroup();

        BorrarAnterior(menu, NombreBoton);
        BorrarAnterior(canvas, NombrePanel);

        // ---------------- Botón del menú principal ----------------
        Button boton = Clonar(plantillaBoton, menu, NombreBoton, "Controles");
        RectTransform rtBoton = (RectTransform)boton.transform;
        RectTransform jugar = Buscar<RectTransform>(menu, "Btn_Jugar");
        if (jugar != null)
        {
            // Centrado debajo de "Jugar", en la fila de "Creditos" y "Salir".
            rtBoton.anchorMin = jugar.anchorMin;
            rtBoton.anchorMax = jugar.anchorMax;
            rtBoton.pivot = jugar.pivot;
            float y = jugar.anchoredPosition.y - jugar.sizeDelta.y * 0.5f - 34f - rtBoton.sizeDelta.y * 0.5f;
            rtBoton.anchoredPosition = new Vector2(jugar.anchoredPosition.x, y);
        }
        UnityEventTools.AddPersistentListener(boton.onClick, principal.MostrarControles);

        // ---------------- Panel ----------------
        GameObject panel = NuevoUI(NombrePanel, canvas);
        Estirar((RectTransform)panel.transform, Vector2.zero, Vector2.one);
        panel.AddComponent<Image>().color = ColorFondo;
        panel.AddComponent<CanvasGroup>();
        if (principal.panelCreditos != null) panel.transform.SetSiblingIndex(principal.panelCreditos.transform.GetSiblingIndex() + 1);

        GameObject tarjeta = NuevoUI("Tarjeta", panel.transform);
        RectTransform rtTarjeta = (RectTransform)tarjeta.transform;
        rtTarjeta.anchorMin = rtTarjeta.anchorMax = rtTarjeta.pivot = new Vector2(0.5f, 0.5f);
        rtTarjeta.sizeDelta = new Vector2(1240f, 900f);
        tarjeta.AddComponent<Image>().color = ColorTarjeta;
        Outline borde = tarjeta.AddComponent<Outline>();
        borde.effectColor = ColorBorde;
        borde.effectDistance = new Vector2(3f, -3f);

        TMP_Text titulo = NuevoTexto("Txt_Titulo", tarjeta.transform, fuente, 64f, TextAlignmentOptions.Center);
        RectTransform rtTitulo = titulo.rectTransform;
        rtTitulo.anchorMin = new Vector2(0f, 1f);
        rtTitulo.anchorMax = new Vector2(1f, 1f);
        rtTitulo.pivot = new Vector2(0.5f, 1f);
        rtTitulo.anchoredPosition = new Vector2(0f, -30f);
        rtTitulo.sizeDelta = new Vector2(0f, 90f);
        titulo.text = "<color=#7FE3FF>CONTROLES</color>";

        TMP_Text cuerpo = NuevoTexto("Txt_Controles", tarjeta.transform, fuente, 32f, TextAlignmentOptions.TopLeft);
        Estirar(cuerpo.rectTransform, Vector2.zero, Vector2.one);
        cuerpo.rectTransform.offsetMin = new Vector2(90f, 140f);
        cuerpo.rectTransform.offsetMax = new Vector2(-90f, -140f);
        cuerpo.lineSpacing = 8f;
        cuerpo.enableAutoSizing = true;
        cuerpo.fontSizeMin = 20f;
        cuerpo.fontSizeMax = 32f;
        cuerpo.text = TextoControles();

        Button volver = Clonar(plantillaVolver, tarjeta.transform, "Btn_VolverControles", "Volver");
        RectTransform rtVolver = (RectTransform)volver.transform;
        rtVolver.anchorMin = rtVolver.anchorMax = new Vector2(0.5f, 0f);
        rtVolver.pivot = new Vector2(0.5f, 0f);
        rtVolver.anchoredPosition = new Vector2(0f, 40f);
        rtVolver.sizeDelta = new Vector2(Mathf.Max(rtVolver.sizeDelta.x, 300f), Mathf.Max(rtVolver.sizeDelta.y, 80f));
        UnityEventTools.AddPersistentListener(volver.onClick, principal.VolverAlMenuPrincipal);

        panel.SetActive(false);

        // ---------------- Conexión con los controladores ----------------
        foreach (MainMenuController c in controladores)
        {
            Undo.RecordObject(c, "Agregar pantalla de Controles");
            c.panelControles = panel;
            c.focoControles = volver;
            EditorUtility.SetDirty(c);
        }

        Undo.CollapseUndoOperations(grupoUndo);
        Selection.activeGameObject = panel;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Controles",
            "Listo: botón 'Controles' en el menú principal y panel '" + NombrePanel + "'.\n\n" +
            "• Mueve el botón si quieres otra posición.\n" +
            "• Para ver el panel en el editor, actívalo un momento (vuelve a desactivarlo antes de guardar).\n\n" +
            "Guarda la escena con Ctrl+S.", "OK");
    }

    /// <summary>Texto del panel. Refleja los controles reales del juego (AstronautPlayer, la cámara y LanzadorGranadas).</summary>
    internal static string TextoControles()
    {
        return
            Fila("W A S D", "Moverse") +
            Fila("Espacio", "Saltar") +
            Fila("Shift izq.", "Propulsor") +
            Fila("Clic der. + ratón", "Girar cámara") +
            Fila("Rueda", "Zoom") +
            Fila("Clic izq. / G", "Mantener y soltar: granada") +
            Fila("Esc", "Pausa") +
            "\n<color=#FFB84D><b>OBJETIVO:</b></color> reúne las monedas y llega a la <color=#7FE3FF>zona de extracción</color>.";
    }

    private static string Fila(string tecla, string accion)
    {
        return "<color=#7FE3FF><b>" + tecla + "</b></color><pos=48%>" + accion + "\n";
    }

    // ---------------- Utilidades ----------------

    private static Button Clonar(Button plantilla, Transform padre, string nombre, string texto)
    {
        GameObject copia = Object.Instantiate(plantilla.gameObject, padre);
        Undo.RegisterCreatedObjectUndo(copia, "Agregar pantalla de Controles");
        copia.name = nombre;
        copia.SetActive(true);

        Button b = copia.GetComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent(); // sin los OnClick heredados de la plantilla
        foreach (TMP_Text t in copia.GetComponentsInChildren<TMP_Text>(true)) t.text = texto;
        foreach (Text t in copia.GetComponentsInChildren<Text>(true)) t.text = texto;
        return b;
    }

    private static GameObject NuevoUI(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Agregar pantalla de Controles");
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(padre, false);
        return go;
    }

    private static TMP_Text NuevoTexto(string nombre, Transform padre, TMP_FontAsset fuente, float tam, TextAlignmentOptions alineacion)
    {
        GameObject go = NuevoUI(nombre, padre);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (fuente != null) t.font = fuente;
        t.fontSize = tam;
        t.alignment = alineacion;
        t.color = Color.white;
        t.richText = true;
        t.raycastTarget = false;
        return t;
    }

    private static void Estirar(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static T Buscar<T>(Transform raiz, string nombre) where T : Component
    {
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == nombre) return t.GetComponent<T>();
        }
        return null;
    }

    private static void BorrarAnterior(Transform raiz, string nombre)
    {
        for (int i = raiz.childCount - 1; i >= 0; i--)
        {
            Transform hijo = raiz.GetChild(i);
            if (hijo.name == nombre) Undo.DestroyObjectImmediate(hijo.gameObject);
        }
    }
}
