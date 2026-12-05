using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menú  Solar Adventure > IA Táctica > 8 · Crear enjambre de arácnidos
/// Coloca un enjambre de arácnidos pequeños (prefab Aracnido en modo ENJAMBRE) en el objeto seleccionado
/// o, si no hay selección, en el centro de la vista Scene. Cada vez que se usa crea un grupo nuevo.
/// Se puede deshacer con Ctrl+Z.
/// </summary>
public static class MontajeEnjambre
{
    private const string Menu = "Solar Adventure/IA Táctica/";

    private const int Cantidad = 8;
    private const float Escala = 0.45f;          // el arácnido normal mide 2,5 m: estos ~1,1 m
    private const float RadioColocacion = 3.5f;

    [MenuItem(Menu + "8 · Crear enjambre de arácnidos", false, 27)]
    public static void CrearEnjambre()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ReemplazoEnemigos.RutaPrefabAracnido);
        if (prefab == null || prefab.GetComponent<AIMob>() == null)
        {
            EditorUtility.DisplayDialog("Enjambre",
                "Falta el prefab del arácnido (" + ReemplazoEnemigos.RutaPrefabAracnido + ").\n\n" +
                "Créalo primero con  Solar Adventure > Enemigos > 1 · Crear prefabs de los enemigos nuevos.", "OK");
            return;
        }

        Vector3 centro = Selection.activeTransform != null ? Selection.activeTransform.position
                       : (SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero);
        centro = AlSuelo(centro);

        int grupo = SiguienteGrupo();
        GameObject contenedor = new GameObject("Enjambre_" + grupo);
        Undo.RegisterCreatedObjectUndo(contenedor, "Crear enjambre");
        contenedor.transform.position = centro;

        List<GameObject> creados = new List<GameObject>();
        float anguloDorado = 137.5f * Mathf.Deg2Rad;  // reparto en girasol: separados sin quedar en fila
        for (int i = 0; i < Cantidad; i++)
        {
            float r = RadioColocacion * Mathf.Sqrt((i + 0.5f) / Cantidad);
            Vector3 pos = centro + new Vector3(Mathf.Cos(i * anguloDorado), 0f, Mathf.Sin(i * anguloDorado)) * r;

            GameObject a = (GameObject)PrefabUtility.InstantiatePrefab(prefab, contenedor.transform);
            Undo.RegisterCreatedObjectUndo(a, "Crear enjambre");
            a.name = "Aracnido_Enjambre" + grupo + "_" + (i + 1);
            a.transform.position = AlSuelo(pos);
            a.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            a.transform.localScale = Vector3.one * Escala;
            Configurar(a, grupo);
            creados.Add(a);
        }

        Selection.objects = creados.ToArray();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Enjambre",
            Cantidad + " arácnidos creados en '" + contenedor.name + "' (grupo " + grupo + ").\n\n" +
            "• Muévelos todos juntos moviendo '" + contenedor.name + "'.\n" +
            "• Para ajustar el flocking, selecciónalos todos y cambia los pesos en AI Mob > Enjambre.\n" +
            "• Si el planeta no tiene NavMesh, hornéalo con '1 · Hornear NavMesh'.\n\nGuarda la escena con Ctrl+S.", "OK");
    }

    private static void Configurar(GameObject a, int grupo)
    {
        AIMob mob = a.GetComponent<AIMob>();
        Undo.RecordObject(mob, "Configurar enjambre");
        mob.mode = AIMob.BehaviorMode.ENJAMBRE;
        mob.currentState = AIMob.State.PATROL;
        mob.grupoEnjambre = grupo;
        mob.maxSpeed = 7f;
        mob.maxForce = 20f;
        mob.saludMaxima = 10f;                   // una granada los mata; la gracia es que son muchos
        mob.alturaOjos = mob.alturaOjos * Escala;
        mob.rangoVision = 18f;
        mob.anguloVision = 140f;
        mob.radioOido = 3f;
        mob.radioRespuestaAlerta = 35f;
        EditorUtility.SetDirty(mob);
        PrefabUtility.RecordPrefabInstancePropertyModifications(mob);

        AnimadorEnemigo anim = a.GetComponent<AnimadorEnemigo>();
        if (anim != null)
        {
            Undo.RecordObject(anim, "Configurar enjambre");
            anim.distanciaAtaque = mob.distanciaMordisco + 0.3f;
            anim.enfriamientoAtaque = mob.enfriamientoMordisco;
            anim.velocidadReferencia = 3f * Escala;   // patas más cortas: el ciclo de caminar va más rápido
            EditorUtility.SetDirty(anim);
            PrefabUtility.RecordPrefabInstancePropertyModifications(anim);
        }
    }

    private static int SiguienteGrupo()
    {
        int mayor = 0;
        foreach (AIMob mob in Object.FindObjectsByType<AIMob>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mob.mode == AIMob.BehaviorMode.ENJAMBRE) mayor = Mathf.Max(mayor, mob.grupoEnjambre);
        }
        return mayor + 1;
    }

    private static Vector3 AlSuelo(Vector3 p)
    {
        RaycastHit hit;
        int suelo = LayerMask.NameToLayer("Suelo");
        int mascara = suelo >= 0 ? (1 << suelo) : Physics.DefaultRaycastLayers;
        if (Physics.Raycast(p + Vector3.up * 200f, Vector3.down, out hit, 500f, mascara, QueryTriggerInteraction.Ignore)) return hit.point + Vector3.up * 0.1f;
        if (suelo >= 0 && Physics.Raycast(p + Vector3.up * 200f, Vector3.down, out hit, 500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return hit.point + Vector3.up * 0.1f;
        return p;
    }
}
