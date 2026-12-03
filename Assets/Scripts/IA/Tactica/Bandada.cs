using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Registro de los enjambres (flocking). Cada arácnido en modo ENJAMBRE se apunta al grupo de su número
/// (<see cref="AIMob.grupoEnjambre"/>) y ahí encuentra a sus vecinos y comparte la alarma:
///   * Vecinos: cada miembro recorre la lista de su grupo (con 8-15 miembros es más barato que Physics.OverlapSphere).
///   * Alarma : en cuanto UNO ve al jugador, todo el grupo lo sabe (contagio, como en una manada real).
/// Es estática: no hay que ponerla en la escena. Se reinicia sola al cargar cada escena.
/// </summary>
public static class Bandada
{
    public class Grupo
    {
        public readonly int id;
        public readonly List<AIMob> miembros = new List<AIMob>();

        public Vector3 UltimaPosicion { get; private set; }
        public Vector3 UltimaVelocidad { get; private set; }
        public float TiempoAlarma { get; private set; }

        /// <summary>Segundos desde que algún miembro vio al jugador por última vez.</summary>
        public float EdadAlarma { get { return Time.time - TiempoAlarma; } }

        public Grupo(int id)
        {
            this.id = id;
            TiempoAlarma = -1000f;
        }

        public void Alarmar(Vector3 posicion, Vector3 velocidad)
        {
            UltimaPosicion = posicion;
            UltimaVelocidad = velocidad;
            TiempoAlarma = Time.time;
        }

        /// <summary>Centro de masa de los miembros vivos (lo usa el Gizmo y el menú de montaje).</summary>
        public Vector3 Centro()
        {
            Vector3 suma = Vector3.zero;
            int n = 0;
            for (int i = 0; i < miembros.Count; i++)
            {
                if (miembros[i] == null) continue;
                suma += miembros[i].transform.position;
                n++;
            }
            return n > 0 ? suma / n : Vector3.zero;
        }
    }

    private static readonly Dictionary<int, Grupo> grupos = new Dictionary<int, Grupo>();

    public static Grupo Unir(int id, AIMob mob)
    {
        Grupo g;
        if (!grupos.TryGetValue(id, out g))
        {
            g = new Grupo(id);
            grupos[id] = g;
        }
        if (!g.miembros.Contains(mob)) g.miembros.Add(mob);
        return g;
    }

    public static void Salir(Grupo g, AIMob mob)
    {
        if (g != null) g.miembros.Remove(mob);
    }

    // ---------------- Reinicio ----------------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Inicializar()
    {
        grupos.Clear();
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (modo == LoadSceneMode.Single) grupos.Clear();
    }
}
