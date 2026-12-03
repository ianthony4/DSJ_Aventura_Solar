using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menú  Solar Adventure > Menú > Aplicar estilo a la pausa y el HUD
/// Cambia el prefab Assets/Prefabs/Logica.prefab (lo usan los 8 planetas, así que el cambio llega a todos):
///   * Pausa (PanelOpciones): fondo oscuro, tarjeta como la del menú, título PAUSA con un resumen (monedas y tiempo)
///     y los botones Continuar (nuevo) · Reintentar · Menú principal · Salir del juego con el estilo del menú.
///   * Victoria / derrota: el mismo panel, con título "¡MISIÓN CUMPLIDA!" / "MISIÓN FALLIDA" y el puntaje o el motivo.
///     Los textos grandes antiguos (GANASTEEEE, ¡OH NO!…) se ocultan.
///   * Monedas y tiempo: placas abajo a la izquierda y a la derecha con icono (arriba está el HUD táctico).
/// No recrea los botones existentes: conservan sus OnClick. Se puede usar varias veces.
/// </summary>
public static class MontajePausaHUD
{
    private const string RutaLogica = "Assets/Prefabs/Logica.prefab";
    private const string RutaIconos = "Assets/Assets_CL/assets_future/UI/";

    [MenuItem("Solar Adventure/Menú/Aplicar estilo a la pausa y el HUD", false, 2)]
    public static void Aplicar()
    {
        if (!MontajeSeleccionPlanetas.CargarSprites())
        {
            EditorUtility.DisplayDialog("Pausa y HUD", "Faltan los sprites de Assets/Assets_CL/UI_Menu.", "OK");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RutaLogica) == null)
        {
            EditorUtility.DisplayDialog("Pausa y HUD", "No encuentro " + RutaLogica + ".", "OK");
            return;
        }
        Sprite iconoMoneda = Icono("Icono_Moneda.png");
        Sprite iconoTiempo = Icono("Icono_Tiempo.png");

        GameObject raiz = PrefabUtility.LoadPrefabContents(RutaLogica);
        string resultado;
        try
        {
            resultado = Montar(raiz, iconoMoneda, iconoTiempo);
            if (resultado == null) PrefabUtility.SaveAsPrefabAsset(raiz, RutaLogica);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(raiz);
        }

        EditorUtility.DisplayDialog("Pausa y HUD", resultado ??
            "Listo: pausa, victoria/derrota, monedas y tiempo con el estilo del menú en los 8 planetas.\n\n" +
            "Dale a Play en un planeta y pulsa Esc para ver la pausa.", "OK");
    }

    private static string Montar(GameObject raiz, Sprite iconoMoneda, Sprite iconoTiempo)
    {
        GameManager gm = raiz.GetComponentInChildren<GameManager>(true);
        if (gm == null || gm.panelOpciones == null) return "El prefab Logica no tiene GameManager con su Panel Opciones.";
        Transform canvas = gm.panelOpciones.transform.parent;

        TMP_Text tituloMenu = gm.textoTiempo != null ? (TMP_Text)gm.textoTiempo : canvas.GetComponentInChildren<TMP_Text>(true);
        MontajeSeleccionPlanetas.fuente = tituloMenu != null ? tituloMenu.font : null;

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        // ================= Panel de pausa / fin =================
        RectTransform panel = (RectTransform)gm.panelOpciones.transform;
        Estirar(panel);
        Image fondo = Obtener<Image>(panel.gameObject);
        fondo.sprite = null;
        fondo.color = new Color(0.01f, 0.02f, 0.07f, 0.72f);
        fondo.raycastTarget = true;

        Image tarjeta = Hijo<Image>(panel, "Tarjeta_Pausa");
        tarjeta.sprite = MontajeSeleccionPlanetas.sPanel;
        tarjeta.type = Image.Type.Sliced;
        tarjeta.color = new Color(0.5f, 0.9f, 1f, 0.97f);
        tarjeta.raycastTarget = false;
        tarjeta.transform.SetAsFirstSibling();
        Colocar(tarjeta.rectTransform, new Vector2(0f, 370f), new Vector2(720f, 700f));
        tarjeta.rectTransform.localScale = Vector3.one;
        tarjeta.rectTransform.pivot = new Vector2(0.5f, 1f);   // crece hacia abajo: con 3 botones se acorta por abajo

        TMP_Text titulo = Hijo<TextMeshProUGUI>(panel, "Txt_TituloPanel");
        MontajeSeleccionPlanetas.Texto(titulo, "PAUSA", 66f, MontajeSeleccionPlanetas.Cian, TextAlignmentOptions.Center);
        titulo.fontStyle = FontStyles.Bold;
        titulo.characterSpacing = 6f;
        titulo.enableAutoSizing = true;
        titulo.fontSizeMin = 36f;
        titulo.fontSizeMax = 66f;
        Colocar(titulo.rectTransform, new Vector2(0f, 290f), new Vector2(640f, 90f));
        titulo.margin = Vector4.zero;

        TMP_Text info = Hijo<TextMeshProUGUI>(panel, "Txt_InfoPanel");
        MontajeSeleccionPlanetas.Texto(info, "Monedas 0 / 10     ·     Tiempo 07:00", 30f, new Color(0.88f, 0.94f, 1f), TextAlignmentOptions.Center);
        info.enableAutoSizing = true;
        info.fontSizeMin = 18f;
        info.fontSizeMax = 30f;
        Colocar(info.rectTransform, new Vector2(0f, 210f), new Vector2(640f, 70f));
        info.margin = Vector4.zero;

        // Columna de botones (al ocultar Continuar, el resto sube solo).
        RectTransform columna = Hijo<RectTransform>(panel, "Botones_Pausa");
        Colocar(columna, new Vector2(0f, -60f), new Vector2(440f, 440f));
        columna.pivot = new Vector2(0.5f, 1f);
        columna.anchoredPosition = new Vector2(0f, 160f);
        VerticalLayoutGroup vl = Obtener<VerticalLayoutGroup>(columna.gameObject);
        vl.spacing = 20f;
        vl.childAlignment = TextAnchor.UpperCenter;
        vl.childControlWidth = vl.childControlHeight = true;
        vl.childForceExpandWidth = vl.childForceExpandHeight = false;

        Button repetir = Buscar(raiz.transform, "Btn_Repetir");
        Button menu = Buscar(raiz.transform, "Btn_Menu");
        Button salir = Buscar(raiz.transform, "Btn_Salir");
        Button continuar = Buscar(raiz.transform, "Btn_Continuar");
        if (continuar == null && repetir != null)
        {
            GameObject copia = Object.Instantiate(repetir.gameObject, columna);
            copia.name = "Btn_Continuar";
            continuar = copia.GetComponent<Button>();
            continuar.onClick = new Button.ButtonClickedEvent();   // sin el OnClick de Reintentar
            UnityEventTools.AddPersistentListener(continuar.onClick, gm.AlternarPausa);
        }

        Boton(continuar, columna, 0, MontajeSeleccionPlanetas.Verde, "Continuar");
        Boton(repetir, columna, 1, MontajeSeleccionPlanetas.Ambar, "Reintentar");
        Boton(menu, columna, 2, MontajeSeleccionPlanetas.Cian, "Menú principal");
        Boton(salir, columna, 3, MontajeSeleccionPlanetas.Rojo, "Salir del juego");

        // Victoria / derrota: quedan como un tinte de fondo; el texto lo pone ahora el título del panel.
        Tinte(gm.panelGanaste, new Color(0.2f, 0.9f, 0.45f, 0.22f));
        Tinte(gm.panelPerdiste, new Color(1f, 0.25f, 0.2f, 0.22f));
        Ocultar(raiz.transform, "Txt_win");
        Ocultar(raiz.transform, "Txt_lose");
        Ocultar(raiz.transform, "Txt_point");

        gm.textoTituloPanel = (TextMeshProUGUI)titulo;
        gm.textoInfoPanel = (TextMeshProUGUI)info;
        gm.botonContinuar = continuar != null ? continuar.gameObject : null;
        gm.tarjetaPanel = tarjeta.rectTransform;

        // ================= Monedas y tiempo =================
        if (gm.textoMonedas != null)
        {
            Placa(canvas, "Placa_Monedas", gm.textoMonedas, iconoMoneda, Color.white, MontajeSeleccionPlanetas.Ambar,
                  new Vector2(0f, 0f), new Vector2(40f, 36f), new Vector2(270f, 84f));
            gm.monedasCompactas = true;
            gm.textoMonedas.text = "0<size=70%><color=#FFFFFFAA> / 10</color></size>";
        }
        if (gm.textoTiempo != null)
        {
            Image placa = Placa(canvas, "Placa_Tiempo", gm.textoTiempo, iconoTiempo, new Color(0.75f, 0.95f, 1f), MontajeSeleccionPlanetas.Cian,
                                new Vector2(1f, 0f), new Vector2(-40f, 36f), new Vector2(250f, 84f));
            gm.fondoTiempo = placa;
            gm.textoTiempo.text = "07:00";
        }

        // Las placas van debajo de los paneles de pausa y fin, para que el oscurecido las cubra.
        foreach (string n in new[] { "Placa_Tiempo", "Placa_Monedas" })
        {
            Transform t = canvas.Find(n);
            if (t != null) t.SetAsFirstSibling();
        }

        EditorUtility.SetDirty(gm);
        return null;
    }

    // ---------------------------------------------------------------- piezas

    private static void Boton(Button b, Transform columna, int orden, Color color, string texto)
    {
        if (b == null) return;
        b.transform.SetParent(columna, false);
        b.transform.SetSiblingIndex(Mathf.Min(orden, columna.childCount - 1));
        b.transform.localScale = Vector3.one;
        MontajeSeleccionPlanetas.Estilo(b, color, texto, 40f);
        LayoutElement le = Obtener<LayoutElement>(b.gameObject);
        le.preferredWidth = 440f;
        le.preferredHeight = 92f;
    }

    private static Image Placa(Transform canvas, string nombre, TMP_Text texto, Sprite icono, Color colorIcono, Color color,
                               Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        Image placa = Hijo<Image>(canvas, nombre);
        RectTransform rt = placa.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = ancla;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        rt.localScale = Vector3.one;
        placa.sprite = MontajeSeleccionPlanetas.sBoton;
        placa.type = Image.Type.Sliced;
        placa.pixelsPerUnitMultiplier = 1.3f;
        placa.color = color;
        placa.raycastTarget = false;

        Image ico = Hijo<Image>(rt, "Icono");
        ico.sprite = icono;
        ico.color = colorIcono;
        ico.preserveAspect = true;
        ico.raycastTarget = false;
        ico.enabled = icono != null;
        RectTransform ri = ico.rectTransform;
        ri.anchorMin = ri.anchorMax = ri.pivot = new Vector2(0f, 0.5f);
        ri.anchoredPosition = new Vector2(20f, 0f);
        ri.sizeDelta = new Vector2(54f, 54f);

        texto.transform.SetParent(rt, false);
        RectTransform rtx = texto.rectTransform;
        rtx.anchorMin = Vector2.zero;
        rtx.anchorMax = Vector2.one;
        rtx.pivot = new Vector2(0.5f, 0.5f);
        rtx.offsetMin = new Vector2(icono != null ? 86f : 20f, 0f);
        rtx.offsetMax = new Vector2(-18f, 0f);
        rtx.localScale = Vector3.one;
        MontajeSeleccionPlanetas.Texto(texto, null, 44f, Color.white, TextAlignmentOptions.MidlineLeft);
        texto.fontStyle = FontStyles.Bold;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = 24f;
        texto.fontSizeMax = 44f;
        texto.richText = true;
        texto.margin = Vector4.zero;   // los textos originales traían márgenes negativos que los sacaban de la placa
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        return placa;
    }

    private static void Tinte(GameObject panel, Color color)
    {
        if (panel == null) return;
        Estirar((RectTransform)panel.transform);
        Image img = panel.GetComponent<Image>();
        if (img != null)
        {
            img.color = color;
            img.raycastTarget = false;
        }
    }

    // ---------------------------------------------------------------- utilidades

    private static Sprite Icono(string archivo)
    {
        string ruta = RutaIconos + archivo;
        TextureImporter imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp == null) return null;
        if (imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    // GetComponent devuelve un "null falso" en el editor, así que no sirve con ??.
    private static T Obtener<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    // Busca un hijo directo por nombre; si no existe lo crea con el componente pedido.
    private static T Hijo<T>(Transform padre, string nombre) where T : Component
    {
        Transform t = padre.Find(nombre);
        GameObject go;
        if (t == null)
        {
            go = new GameObject(nombre, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(padre, false);
        }
        else go = t.gameObject;
        go.SetActive(true);
        if (typeof(T) == typeof(RectTransform)) return go.GetComponent<T>();
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    private static Button Buscar(Transform raiz, string nombre)
    {
        return raiz.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == nombre);
    }

    private static void Ocultar(Transform raiz, string nombre)
    {
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true).Where(t => t.name == nombre)) t.gameObject.SetActive(false);
    }

    private static void Colocar(RectTransform rt, Vector2 pos, Vector2 tam)
    {
        rt.localScale = Vector3.one;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
    }

    private static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;   // el PanelOpciones original venía con escala 0,4 x 0,2
    }
}
