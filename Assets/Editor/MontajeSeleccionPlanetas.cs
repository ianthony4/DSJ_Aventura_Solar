using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menú  Solar Adventure > Menú > Aplicar estilo a todo el menú
/// Da el mismo estilo a todos los paneles de la escena MainMenu, sin recrear los botones (sus OnClick se conservan):
///   * Menú principal : JUGAR grande y centrado; debajo, en una fila, Creditos · Controles · Salir.
///   * Selección de planeta: tarjeta con "PLANETA 3 / 8", nombre y descripción; planeta con halo, flechas y puntos;
///     debajo de la tarjeta, Volver y JUGAR (con el mismo estilo que el JUGAR del menú principal).
///   * Controles y Créditos: tarjeta y botón Volver/Regresar con el mismo estilo.
/// Colores por función: verde = jugar, ámbar = secundarios, cian = navegación, rojo = salir/volver.
/// Todo queda dentro de ±840 x ±470 unidades, para que no se corte en pantallas algo más estrechas que 16:9.
/// Los sprites están en Assets/Assets_CL/UI_Menu (docs/generadores_texturas/ui_menu.py).
/// Se puede usar varias veces (recoloca todo cada vez). Se deshace con Ctrl+Z.
/// </summary>
public static class MontajeSeleccionPlanetas
{
    private const string RutaEscena = "Assets/Scenes/MainMenu.unity";
    private const string CarpetaSprites = "Assets/Assets_CL/UI_Menu/";
    private const string Accion = "Aplicar estilo al menú";

    internal static readonly Color Cian = new Color(0.5f, 0.9f, 1f, 1f);
    internal static readonly Color Verde = new Color(0.45f, 1f, 0.55f, 1f);
    internal static readonly Color Rojo = new Color(1f, 0.55f, 0.5f, 1f);
    internal static readonly Color Ambar = new Color(1f, 0.78f, 0.35f, 1f);

    private static readonly string[] Creados = { "Tarjeta_Info", "Halo_Planeta", "Txt_Indice", "Indicador_Planetas", "Icono_Flecha" };

    internal static Sprite sBoton, sPanel, sFlecha, sHalo, sPunto;
    internal static TMP_FontAsset fuente;

    /// <summary>Carga los sprites de UI_Menu (los reimporta como Sprite si hace falta). Lo usa también MontajePausaHUD.</summary>
    internal static bool CargarSprites()
    {
        sBoton = PrepararSprite("Menu_Boton.png", 32);
        sPanel = PrepararSprite("Menu_Panel.png", 48);
        sFlecha = PrepararSprite("Menu_Flecha.png", 0);
        sHalo = PrepararSprite("Menu_Halo.png", 0);
        sPunto = PrepararSprite("Menu_Punto.png", 0);
        return sBoton != null && sPanel != null;
    }

    [MenuItem("Solar Adventure/Menú/Aplicar estilo a todo el menú", false, 1)]
    public static void Aplicar()
    {
        if (SceneManager.GetActiveScene().path != RutaEscena)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(RutaEscena);
        }

        MainMenuController[] controladores = Object.FindObjectsByType<MainMenuController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        MainMenuController c0 = controladores.FirstOrDefault(c => c.panelMenuPrincipal != null);
        if (c0 == null)
        {
            EditorUtility.DisplayDialog("Menú", "No encontré el MainMenuController con sus paneles en la escena MainMenu.", "OK");
            return;
        }

        if (!CargarSprites())
        {
            EditorUtility.DisplayDialog("Menú", "Faltan los sprites en " + CarpetaSprites + ".\nGenéralos con docs/generadores_texturas/ui_menu.py.", "OK");
            return;
        }

        TMP_Text tituloPrincipal = c0.panelMenuPrincipal.GetComponentInChildren<TMP_Text>(true);
        fuente = tituloPrincipal != null ? tituloPrincipal.font : null;

        Undo.SetCurrentGroupName(Accion);
        int grupoUndo = Undo.GetCurrentGroup();

        Button jugarPrincipal = MenuPrincipal(c0.panelMenuPrincipal.transform);
        Button jugarNivel = SeleccionPlaneta(controladores);
        if (c0.panelControles != null) PanelSimple(c0.panelControles.transform, "Tarjeta", new Vector2(0f, 0f), new Vector2(1240f, 900f));
        if (c0.panelCreditos != null) PanelSimple(c0.panelCreditos.transform, null, Vector2.zero, Vector2.zero);

        foreach (MainMenuController c in controladores)
        {
            Undo.RecordObject(c, Accion);
            if (jugarPrincipal != null) c.focoMenuPrincipal = jugarPrincipal;
            if (jugarNivel != null) c.focoSeleccionNivel = jugarNivel;   // teclado o mando: el foco empieza en Jugar
            EditorUtility.SetDirty(c);
        }

        Undo.CollapseUndoOperations(grupoUndo);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Menú",
            "Estilo aplicado al menú principal, la selección de planeta, Controles y Créditos.\n\n" +
            "Los botones conservan sus OnClick. Dale a Play para verlo y guarda la escena con Ctrl+S.", "OK");
    }

    // ================================================================ Paneles

    private static Button MenuPrincipal(Transform panel)
    {
        Button jugar = Buscar<Button>(panel, "Btn_Jugar");
        if (jugar != null)
        {
            Estilo(jugar, Verde, "JUGAR", 60f);
            Colocar(jugar.transform, new Vector2(0f, -170f), new Vector2(500f, 130f));
        }
        Fila(panel, -340f, ("Btn_Creditos", Ambar), ("Btn_Controles", Ambar), ("Btn_Salir", Rojo));
        return jugar;
    }

    // Botones de la fila inferior, repartidos y centrados con los que existan.
    private static void Fila(Transform panel, float y, params (string nombre, Color color)[] botones)
    {
        Button[] existentes = botones.Select(b => Buscar<Button>(panel, b.nombre)).ToArray();
        int n = existentes.Count(b => b != null);
        const float ancho = 330f, separacion = 50f;
        float x = -(n * ancho + (n - 1) * separacion) * 0.5f + ancho * 0.5f;
        for (int i = 0; i < botones.Length; i++)
        {
            if (existentes[i] == null) continue;
            Estilo(existentes[i], botones[i].color, null, 44f);
            Colocar(existentes[i].transform, new Vector2(x, y), new Vector2(ancho, 100f));
            x += ancho + separacion;
        }
    }

    private static Button SeleccionPlaneta(MainMenuController[] controladores)
    {
        GameObject panelSel = controladores.Select(c => c.panelSeleccionNivel).FirstOrDefault(p => p != null);
        if (panelSel == null) return null;
        Transform panel = panelSel.transform;

        SelectorNiveles selector = panel.GetComponentInChildren<SelectorNiveles>(true)
                                ?? Object.FindObjectsByType<SelectorNiveles>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        if (selector == null || selector.textoNombre == null) return null;

        Transform datos = selector.textoNombre.transform.parent;   // Contenedor_Datos
        foreach (string creado in Creados) BorrarTodos(panel, creado);

        Image fondo = panel.GetComponent<Image>();
        if (fondo != null)
        {
            Undo.RecordObject(fondo, Accion);
            fondo.color = new Color(0.01f, 0.02f, 0.07f, 0.55f);
        }

        // ---- Título ----
        TMP_Text titulo = panel.Cast<Transform>().Select(t => t.GetComponent<TMP_Text>()).FirstOrDefault(t => t != null);
        if (titulo != null)
        {
            Texto(titulo, "ELIGE TU DESTINO", 62f, Cian, TextAlignmentOptions.Left);
            titulo.characterSpacing = 6f;
            Colocar(titulo.transform, new Vector2(-440f, 420f), new Vector2(800f, 90f));
        }

        // ---- Tarjeta de información (x -840..-40, y -250..330) ----
        Image tarjeta = NuevaImagen("Tarjeta_Info", datos, sPanel, new Color(Cian.r, Cian.g, Cian.b, 0.95f), true);
        tarjeta.transform.SetAsFirstSibling();
        Colocar(tarjeta.transform, new Vector2(-440f, 40f), new Vector2(800f, 580f));

        TMP_Text indice = NuevoTexto("Txt_Indice", datos);
        Texto(indice, "PLANETA 1 / 8", 26f, Ambar, TextAlignmentOptions.Left);
        indice.characterSpacing = 8f;
        Colocar(indice.transform, new Vector2(-440f, 280f), new Vector2(700f, 40f));

        TMP_Text nombre = selector.textoNombre;
        Texto(nombre, null, 72f, Color.white, TextAlignmentOptions.Left);
        nombre.fontStyle = FontStyles.Bold;
        nombre.enableAutoSizing = true;
        nombre.fontSizeMin = 40f;
        nombre.fontSizeMax = 72f;
        Colocar(nombre.transform, new Vector2(-440f, 215f), new Vector2(700f, 85f));

        if (selector.textoInfo != null)
        {
            TMP_Text info = selector.textoInfo;
            Texto(info, null, 32f, new Color(0.88f, 0.94f, 1f, 1f), TextAlignmentOptions.TopLeft);
            info.enableAutoSizing = true;
            info.fontSizeMin = 20f;
            info.fontSizeMax = 32f;
            info.lineSpacing = 8f;
            Colocar(info.transform, new Vector2(-440f, -45f), new Vector2(700f, 400f));
        }

        // ---- Planeta (centro x 400) ----
        const float xPlaneta = 400f, yPlaneta = 40f;
        if (selector.imagenDisplay != null)
        {
            Image planeta = selector.imagenDisplay;
            Undo.RecordObject(planeta, Accion);
            planeta.preserveAspect = true;
            planeta.raycastTarget = false;
            Colocar(planeta.transform, new Vector2(xPlaneta, yPlaneta), new Vector2(540f, 540f));

            if (sHalo != null)
            {
                Image halo = NuevaImagen("Halo_Planeta", planeta.transform.parent, sHalo, new Color(0.45f, 0.8f, 1f, 0.5f), false);
                halo.transform.SetSiblingIndex(planeta.transform.GetSiblingIndex());
                Colocar(halo.transform, new Vector2(xPlaneta, yPlaneta), new Vector2(680f, 680f));
            }
        }

        // ---- Botones (solo los de ESTE panel) ----
        Button jugar = Buscar<Button>(panel, "Btn_JugarNivel");
        Button volver = Buscar<Button>(panel, "Btn_VolverAlMenu");
        Button anterior = Buscar<Button>(panel, "Btn_Atras");
        Button siguiente = Buscar<Button>(panel, "Btn_Siguiente");

        if (jugar != null)
        {
            Estilo(jugar, Verde, "JUGAR", 60f);   // igual que el JUGAR del menú principal
            Colocar(jugar.transform, new Vector2(-260f, -370f), new Vector2(440f, 120f));
        }
        if (volver != null)
        {
            Estilo(volver, Rojo, "Volver", 44f);
            Colocar(volver.transform, new Vector2(-670f, -370f), new Vector2(330f, 100f));
        }
        if (anterior != null) Flecha(anterior, new Vector2(xPlaneta - 345f, yPlaneta), true);
        if (siguiente != null) Flecha(siguiente, new Vector2(xPlaneta + 345f, yPlaneta), false);

        // ---- Puntos indicadores ----
        int n = selector.listaDePlanetas != null ? selector.listaDePlanetas.Length : 0;
        Image[] puntos = new Image[n];
        if (n > 0 && sPunto != null)
        {
            GameObject fila = NuevoUI("Indicador_Planetas", datos);
            Colocar(fila.transform, new Vector2(xPlaneta, -290f), new Vector2(n * 40f, 30f));
            HorizontalLayoutGroup hl = fila.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 18f;
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            for (int i = 0; i < n; i++)
            {
                puntos[i] = NuevaImagen("Punto_" + (i + 1), fila.transform, sPunto, new Color(1f, 1f, 1f, 0.25f), false);
                LayoutElement le = puntos[i].gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = le.preferredHeight = 16f;
            }
            puntos[0].color = Cian;
        }

        Undo.RecordObject(selector, Accion);
        selector.textoIndice = indice as TextMeshProUGUI;
        selector.indicadores = puntos;
        selector.colorIndicadorActivo = Cian;
        EditorUtility.SetDirty(selector);
        return jugar;
    }

    // Controles y Créditos: la tarjeta (si hay) con el sprite del panel y los botones en rojo abajo al centro.
    private static void PanelSimple(Transform panel, string nombreTarjeta, Vector2 posTarjeta, Vector2 tamTarjeta)
    {
        Transform t = nombreTarjeta != null ? panel.Find(nombreTarjeta) : null;
        if (t != null)
        {
            Image img = t.GetComponent<Image>();
            if (img != null)
            {
                Undo.RecordObject(img, Accion);
                img.sprite = sPanel;
                img.type = Image.Type.Sliced;
                img.color = new Color(Cian.r, Cian.g, Cian.b, 0.97f);
            }
            Outline borde = t.GetComponent<Outline>();
            if (borde != null) Undo.DestroyObjectImmediate(borde);
            Colocar(t, posTarjeta, tamTarjeta);
        }

        foreach (Button b in panel.GetComponentsInChildren<Button>(true))
        {
            Estilo(b, Rojo, null, 40f);
            if (t == null)
            {
                Colocar(b.transform, new Vector2(0f, -380f), new Vector2(320f, 95f));   // Créditos: abajo al centro
            }
            else
            {
                RectTransform rt = (RectTransform)b.transform;   // Controles: conserva su anclaje al pie de la tarjeta
                Undo.RecordObject(rt, Accion);
                rt.sizeDelta = new Vector2(320f, 95f);
            }
        }
    }

    // ================================================================ Estilo

    internal static void Estilo(Button b, Color color, string texto, float tam)
    {
        Image img = b.GetComponent<Image>();
        if (img != null)
        {
            Undo.RecordObject(img, Accion);
            img.sprite = sBoton;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.3f;
            img.color = color;
        }

        Undo.RecordObject(b, Accion);
        ColorBlock cb = b.colors;
        cb.normalColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        cb.highlightedColor = Color.white;
        cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.62f, 0.62f, 0.62f, 1f);
        cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        b.transition = Selectable.Transition.ColorTint;
        b.targetGraphic = img;
        EditorUtility.SetDirty(b);

        TMP_Text label = b.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault();
        if (label != null)
        {
            Texto(label, texto, tam, Color.white, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            label.characterSpacing = 3f;
            label.enableAutoSizing = false;
            RectTransform rl = label.rectTransform;   // el texto ocupa todo el botón
            rl.anchorMin = Vector2.zero;
            rl.anchorMax = Vector2.one;
            rl.offsetMin = rl.offsetMax = Vector2.zero;
            rl.localScale = Vector3.one;
            label.margin = Vector4.zero;   // algunos textos originales traen márgenes que los descentran
        }

        SciFiButton sci = b.GetComponent<SciFiButton>();
        if (sci == null) sci = Undo.AddComponent<SciFiButton>(b.gameObject);
        SerializedObject so = new SerializedObject(sci);
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("labelNormalColor").colorValue = Color.white;
        so.FindProperty("labelHighlightColor").colorValue = Color.Lerp(color, Color.white, 0.55f);
        so.FindProperty("hoverScale").floatValue = 1.06f;
        so.ApplyModifiedProperties();
    }

    private static void Flecha(Button b, Vector2 pos, bool izquierda)
    {
        Estilo(b, Cian, null, 0f);
        Colocar(b.transform, pos, new Vector2(110f, 110f));

        TMP_Text label = b.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault();
        if (sFlecha == null)
        {
            if (label != null) Texto(label, izquierda ? "<" : ">", 70f, Color.white, TextAlignmentOptions.Center);
            return;
        }
        if (label != null)
        {
            Undo.RecordObject(label.gameObject, Accion);
            label.gameObject.SetActive(false);
        }
        Image icono = NuevaImagen("Icono_Flecha", b.transform, sFlecha, Color.white, false);
        Colocar(icono.transform, Vector2.zero, new Vector2(60f, 60f));
        icono.rectTransform.localScale = new Vector3(izquierda ? -1f : 1f, 1f, 1f);
    }

    internal static void Texto(TMP_Text t, string texto, float tam, Color color, TextAlignmentOptions alineacion)
    {
        Undo.RecordObject(t, Accion);
        Undo.RecordObject(t.rectTransform, Accion);
        if (fuente != null) t.font = fuente;
        if (texto != null) t.text = texto;
        if (tam > 0f) t.fontSize = tam;
        t.color = color;
        t.alignment = alineacion;
        t.raycastTarget = false;
        EditorUtility.SetDirty(t);
    }

    // ================================================================ Utilidades

    private static Sprite PrepararSprite(string archivo, int borde)
    {
        string ruta = CarpetaSprites + archivo;
        TextureImporter imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp == null) return null;
        Vector4 b = new Vector4(borde, borde, borde, borde);
        if (imp.textureType != TextureImporterType.Sprite || imp.spriteBorder != b || imp.mipmapEnabled)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spriteBorder = b;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    private static void Colocar(Transform t, Vector2 pos, Vector2 tam)
    {
        RectTransform rt = (RectTransform)t;
        Undo.RecordObject(rt, Accion);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
    }

    private static GameObject NuevoUI(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, Accion);
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(padre, false);
        return go;
    }

    private static Image NuevaImagen(string nombre, Transform padre, Sprite sprite, Color color, bool sliced)
    {
        Image img = NuevoUI(nombre, padre).AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.preserveAspect = !sliced;
        img.raycastTarget = false;
        return img;
    }

    private static TMP_Text NuevoTexto(string nombre, Transform padre)
    {
        TextMeshProUGUI t = NuevoUI(nombre, padre).AddComponent<TextMeshProUGUI>();
        if (fuente != null) t.font = fuente;
        t.richText = true;
        t.raycastTarget = false;
        return t;
    }

    private static T Buscar<T>(Transform raiz, string nombre) where T : Component
    {
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != nombre) continue;
            T c = t.GetComponent<T>();
            if (c != null) return c;
        }
        return null;
    }

    private static void BorrarTodos(Transform raiz, string nombre)
    {
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true).Where(t => t.name == nombre).ToArray())
        {
            if (t != null) Undo.DestroyObjectImmediate(t.gameObject);
        }
    }
}
