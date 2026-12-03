using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Menú  Solar Adventure > Arreglar materiales morados (moneda, visor y nave)
///
/// En URP, los materiales con el shader "Standard" (del render antiguo) se ven MORADOS. Este menú:
///   * Crea Assets/Materiales/Moneda_Dorada.mat (URP Lit, oro metálico con emisión: brilla por sí misma y se ve
///     de lejos aunque esté en sombra) y se lo pone a las monedas del prefab Logica (los 8 planetas).
///   * Pasa "New Material 8" (que ahora solo usa el visor del astronauta) a URP Lit como cristal dorado reflectante.
///   * Convierte cualquier otro material con shader Standard de la carpeta Assets a URP Lit conservando color y
///     texturas (p. ej. AlienFighter, la nave del dron).
/// Se puede usar varias veces.
/// </summary>
public static class ArreglarMateriales
{
    private const string RutaLogica = "Assets/Prefabs/Logica.prefab";
    private const string RutaMoneda = "Assets/Materiales/Moneda_Dorada.mat";
    private const string RutaVisor = "Assets/Materiales/New Material 8.mat";

    [MenuItem("Solar Adventure/Arreglar materiales morados (moneda, visor y nave)", false, 100)]
    public static void Arreglar()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null)
        {
            EditorUtility.DisplayDialog("Materiales", "No encuentro el shader 'Universal Render Pipeline/Lit'. ¿Está URP instalado?", "OK");
            return;
        }

        List<string> hecho = new List<string>();

        // ---------------- Moneda ----------------
        Material oro = AssetDatabase.LoadAssetAtPath<Material>(RutaMoneda);
        if (oro == null)
        {
            oro = new Material(lit);
            AssetDatabase.CreateAsset(oro, RutaMoneda);
        }
        oro.shader = lit;
        Color dorado = new Color(1f, 0.76f, 0.16f, 1f);
        oro.SetColor("_BaseColor", dorado);
        oro.SetFloat("_Metallic", 1f);
        oro.SetFloat("_Smoothness", 0.85f);
        Emision(oro, new Color(1f, 0.62f, 0.08f) * 2.2f);   // HDR: brilla aunque no le dé la luz
        EditorUtility.SetDirty(oro);

        int monedas = PonerMaterialEnMonedas(oro);
        hecho.Add("• Moneda_Dorada.mat creado y puesto en " + monedas + " moneda(s) del prefab Logica.");

        // ---------------- Visor ----------------
        Material visor = AssetDatabase.LoadAssetAtPath<Material>(RutaVisor);
        if (visor != null)
        {
            visor.shader = lit;
            visor.SetColor("_BaseColor", new Color(0.95f, 0.7f, 0.22f, 1f));
            visor.SetFloat("_Metallic", 0.9f);
            visor.SetFloat("_Smoothness", 0.93f);
            visor.SetColor("_EmissionColor", Color.black);
            visor.DisableKeyword("_EMISSION");
            visor.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(visor);
            hecho.Add("• Visor del astronauta (New Material 8): cristal dorado en URP.");
        }

        // ---------------- Resto de materiales Standard ----------------
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (ruta.StartsWith("Packages/")) continue;
            Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null || m.shader == null) continue;
            string s = m.shader.name;
            if (s != "Standard" && s != "Standard (Specular setup)") continue;
            ConvertirStandard(m, lit);
            hecho.Add("• " + System.IO.Path.GetFileName(ruta) + " convertido a URP Lit.");
        }

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Materiales", string.Join("\n", hecho), "OK");
    }

    private static int PonerMaterialEnMonedas(Material oro)
    {
        GameObject raiz = PrefabUtility.LoadPrefabContents(RutaLogica);
        int n = 0;
        try
        {
            foreach (Moneda moneda in raiz.GetComponentsInChildren<Moneda>(true))
            {
                foreach (Renderer r in moneda.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer) continue;
                    Material[] mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = oro;
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = ShadowCastingMode.Off;   // una moneda brillante no necesita sombra
                }
                n++;
            }
            PrefabUtility.SaveAsPrefabAsset(raiz, RutaLogica);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(raiz);
        }
        return n;
    }

    // Standard -> URP Lit conservando color, texturas, metal, suavidad y emisión.
    private static void ConvertirStandard(Material m, Shader lit)
    {
        Color color = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
        Texture principal = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
        Vector2 escala = m.HasProperty("_MainTex") ? m.GetTextureScale("_MainTex") : Vector2.one;
        Vector2 desfase = m.HasProperty("_MainTex") ? m.GetTextureOffset("_MainTex") : Vector2.zero;
        Texture normal = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
        Texture metal = m.HasProperty("_MetallicGlossMap") ? m.GetTexture("_MetallicGlossMap") : null;
        Texture oclusion = m.HasProperty("_OcclusionMap") ? m.GetTexture("_OcclusionMap") : null;
        Texture emisionTex = m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null;
        Color emision = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
        float metalico = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
        float suavidad = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.5f;
        bool emite = m.IsKeywordEnabled("_EMISSION");

        m.shader = lit;
        m.SetColor("_BaseColor", color);
        if (principal != null)
        {
            m.SetTexture("_BaseMap", principal);
            m.SetTextureScale("_BaseMap", escala);
            m.SetTextureOffset("_BaseMap", desfase);
        }
        if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
        if (metal != null) { m.SetTexture("_MetallicGlossMap", metal); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
        if (oclusion != null) { m.SetTexture("_OcclusionMap", oclusion); m.EnableKeyword("_OCCLUSIONMAP"); }
        m.SetFloat("_Metallic", metalico);
        m.SetFloat("_Smoothness", suavidad);
        if (emite || emisionTex != null)
        {
            if (emisionTex != null) m.SetTexture("_EmissionMap", emisionTex);
            Emision(m, emision);
        }
        EditorUtility.SetDirty(m);
    }

    private static void Emision(Material m, Color color)
    {
        m.SetColor("_EmissionColor", color);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
    }
}
