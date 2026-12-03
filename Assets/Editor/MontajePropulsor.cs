using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menú  Solar Adventure > Jugador > Agregar propulsor (Shift)
///
///   1. Añade PropulsorJugador al prefab base del astronauta (Stylized Astronaut.prefab): llega a los 8 planetas.
///   2. Crea la placa "Placa_Propulsor" (abajo al centro) con su barra en el HUD del prefab Logica.
///   3. Añade la fila "Shift izquierdo" al panel de Controles del menú principal.
/// Se puede usar varias veces: no duplica nada.
/// </summary>
public static class MontajePropulsor
{
    private const string RutaAstronauta = "Assets/Stylized_Astronaut/Stylized Astronaut.prefab";
    private const string RutaLogica = "Assets/Prefabs/Logica.prefab";
    private const string RutaUI = "Assets/Assets_CL/assets_future/UI/";
    private const string RutaMenu = "Assets/Scenes/MainMenu.unity";

    [MenuItem("Solar Adventure/Jugador/Agregar propulsor (Shift)", false, 30)]
    public static void Agregar()
    {
        if (!MontajeSeleccionPlanetas.CargarSprites())
        {
            EditorUtility.DisplayDialog("Propulsor", "Faltan los sprites de Assets/Assets_CL/UI_Menu.", "OK");
            return;
        }
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Propulsor", "Detén el juego antes de usar este menú.", "OK");
            return;
        }

        string astronauta = AgregarAlAstronauta();
        string hud = CrearBarra();
        string controles = ActualizarControles();

        EditorUtility.DisplayDialog("Propulsor", astronauta + "\n" + hud + "\n" + controles + "\n\n" +
            "Para el sonido: selecciona el prefab 'Stylized Astronaut' y arrastra tu audio al campo " +
            "'Sonido Propulsion' del componente Propulsor Jugador.", "OK");
    }

    // ---------------------------------------------------------------- 1. astronauta

    private static string AgregarAlAstronauta()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RutaAstronauta) == null) return "✗ No encuentro " + RutaAstronauta + ".";
        GameObject raiz = PrefabUtility.LoadPrefabContents(RutaAstronauta);
        try
        {
            if (raiz.GetComponent<AstronautPlayer.AstronautPlayer>() == null)
                return "✗ El prefab del astronauta no tiene AstronautPlayer.";
            bool nuevo = raiz.GetComponent<PropulsorJugador>() == null;
            if (nuevo) raiz.AddComponent<PropulsorJugador>();
            PrefabUtility.SaveAsPrefabAsset(raiz, RutaAstronauta);
            return nuevo ? "✓ Propulsor añadido al astronauta (todos los planetas)." : "✓ El astronauta ya tenía el propulsor.";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(raiz);
        }
    }

    // ---------------------------------------------------------------- 2. barra del HUD

    private static string CrearBarra()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RutaLogica) == null) return "✗ No encuentro " + RutaLogica + ".";
        Sprite icono = CargarSprite("Icono_Combustible.png");
        Sprite barra = CargarSprite("Barra_Relleno.png");

        GameObject raiz = PrefabUtility.LoadPrefabContents(RutaLogica);
        try
        {
            GameManager gm = raiz.GetComponentInChildren<GameManager>(true);
            if (gm == null || gm.panelOpciones == null) return "✗ El prefab Logica no tiene GameManager con su Panel Opciones.";
            Transform canvas = gm.panelOpciones.transform.parent;

            // Placa (mismo estilo que las de monedas y tiempo).
            Image placa = Hijo<Image>(canvas, "Placa_Propulsor");
            RectTransform rt = placa.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 36f);
            rt.sizeDelta = new Vector2(480f, 84f);
            rt.localScale = Vector3.one;
            placa.sprite = MontajeSeleccionPlanetas.sBoton;
            placa.type = Image.Type.Sliced;
            placa.pixelsPerUnitMultiplier = 1.3f;
            placa.color = MontajeSeleccionPlanetas.Cian;
            placa.raycastTarget = false;

            Image ico = Hijo<Image>(rt, "Icono");
            ico.sprite = icono;
            ico.enabled = icono != null;
            ico.color = new Color(0.75f, 0.95f, 1f);
            ico.preserveAspect = true;
            ico.raycastTarget = false;
            Colocar(ico.rectTransform, new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(54f, 54f));

            // Fondo de la barra y relleno (Filled horizontal).
            Image fondo = Hijo<Image>(rt, "Barra_Fondo");
            Estirar(fondo.rectTransform, new Vector2(90f, 30f), new Vector2(-128f, -30f));
            fondo.sprite = barra;
            fondo.type = Image.Type.Simple;
            fondo.color = new Color(0f, 0f, 0f, 0.55f);
            fondo.raycastTarget = false;

            Image relleno = Hijo<Image>(fondo.rectTransform, "Barra_Relleno");
            Estirar(relleno.rectTransform, Vector2.zero, Vector2.zero);
            relleno.sprite = barra;
            relleno.type = Image.Type.Filled;
            relleno.fillMethod = Image.FillMethod.Horizontal;
            relleno.fillOrigin = (int)Image.OriginHorizontal.Left;
            relleno.fillAmount = 1f;
            relleno.color = new Color(0.35f, 0.9f, 1f, 1f);
            relleno.raycastTarget = false;

            // Tecla a la derecha.
            TextMeshProUGUI etiqueta = Hijo<TextMeshProUGUI>(rt, "Txt_Tecla");
            Colocar(etiqueta.rectTransform, new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(100f, 60f));
            MontajeSeleccionPlanetas.Texto(etiqueta, "SHIFT", 30f, Color.white, TextAlignmentOptions.Center);
            etiqueta.fontStyle = FontStyles.Bold;
            etiqueta.margin = Vector4.zero;
            etiqueta.textWrappingMode = TextWrappingModes.NoWrap;
            etiqueta.raycastTarget = false;

            BarraPropulsor bp = placa.GetComponent<BarraPropulsor>();
            if (bp == null) bp = placa.gameObject.AddComponent<BarraPropulsor>();
            bp.relleno = relleno;
            bp.placa = placa;
            bp.etiqueta = etiqueta;
            if (placa.GetComponent<CanvasGroup>() == null) placa.gameObject.AddComponent<CanvasGroup>();

            // Debajo de los paneles de pausa y fin, como las otras placas.
            rt.SetAsFirstSibling();

            PrefabUtility.SaveAsPrefabAsset(raiz, RutaLogica);
            return "✓ Barra del propulsor en el HUD (abajo al centro).";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(raiz);
        }
    }

    // ---------------------------------------------------------------- 3. panel de controles

    [MenuItem("Solar Adventure/Menú/Actualizar texto de Controles", false, 3)]
    public static void MenuActualizarControles()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Controles", "Detén el juego antes de usar este menú.", "OK");
            return;
        }
        EditorUtility.DisplayDialog("Controles", ActualizarControles(), "OK");
    }

    private static string ActualizarControles()
    {
        if (!System.IO.File.Exists(RutaMenu)) return "• No encontré la escena MainMenu (controles sin cambiar).";

        Scene menu = SceneManager.GetSceneByPath(RutaMenu);
        bool yaAbierta = menu.IsValid() && menu.isLoaded;
        if (yaAbierta && menu.isDirty &&
            !EditorUtility.DisplayDialog("Propulsor", "La escena MainMenu tiene cambios sin guardar. ¿Guardarla junto con la fila del propulsor?", "Guardar", "No tocar el menú"))
            return "• Panel de Controles sin cambiar (vuelve a usar este menú cuando guardes MainMenu).";

        if (!yaAbierta) menu = EditorSceneManager.OpenScene(RutaMenu, OpenSceneMode.Additive);
        try
        {
            TMP_Text texto = menu.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<TMP_Text>(true))
                .FirstOrDefault(t => t.name == "Txt_Controles");
            if (texto == null) return "• No encontré Txt_Controles en MainMenu (usa antes Menú > Agregar pantalla de Controles).";

            texto.text = MontajeControles.TextoControles();
            texto.enableAutoSizing = true;          // con una fila más, que encoja si no cabe
            texto.fontSizeMax = Mathf.Max(texto.fontSize, texto.fontSizeMax);
            texto.fontSizeMin = 18f;
            EditorUtility.SetDirty(texto);
            EditorSceneManager.MarkSceneDirty(menu);
            EditorSceneManager.SaveScene(menu);
            return "✓ Texto de la pantalla de Controles actualizado (MainMenu guardada).";
        }
        finally
        {
            if (!yaAbierta) EditorSceneManager.CloseScene(menu, true);
        }
    }

    // ---------------------------------------------------------------- utilidades

    private static Sprite CargarSprite(string archivo)
    {
        string ruta = RutaUI + archivo;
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

    // Busca un hijo directo por nombre; si no existe lo crea. (GetComponent da "null falso": nada de ??.)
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
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    private static void Colocar(RectTransform rt, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = ancla;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        rt.localScale = Vector3.one;
    }

    private static void Estirar(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        rt.localScale = Vector3.one;
    }
}
