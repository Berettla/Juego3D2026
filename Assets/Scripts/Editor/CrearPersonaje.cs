using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú "Juego > 7. Crear personaje humanoide" y "Juego > 8. Volver a la pelota".
// Arma un robot explorador con piezas (cápsulas, esferas y cubos) como hijo del Jugador,
// con articulaciones para la animación por código (AnimacionPersonaje).
// La esfera física se mantiene como cuerpo invisible: colisiones, checkpoints y saltos no cambian.
public static class CrearPersonaje
{
    private const string CarpetaMateriales = "Assets/Materiales/Personaje";

    [MenuItem("Juego/7. Crear personaje humanoide", false, 7)]
    public static void Crear()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Juego", "Sal del modo Play antes de ejecutar esta opción.", "OK");
            return;
        }

        movimiento jugador = Object.FindFirstObjectByType<movimiento>();
        if (jugador == null)
        {
            EditorUtility.DisplayDialog("Juego", "No se encontró el Jugador (script movimiento).", "OK");
            return;
        }

        Transform anterior = jugador.transform.Find("Personaje");
        if (anterior != null)
        {
            if (!EditorUtility.DisplayDialog("Juego", "El jugador ya tiene un personaje. ¿Reemplazarlo por uno nuevo?", "Reemplazar", "Cancelar"))
            {
                return;
            }
        }

        Undo.SetCurrentGroupName("Crear personaje");
        int grupo = Undo.GetCurrentGroup();
        if (anterior != null) Undo.DestroyObjectImmediate(anterior.gameObject);

        Material traje = Mat("Traje", new Color(0.13f, 0.38f, 0.85f), Color.black, 0.55f, 0.2f);
        Material blanco = Mat("Blanco", new Color(0.92f, 0.93f, 0.95f), Color.black, 0.7f, 0f);
        Material gris = Mat("Gris", new Color(0.2f, 0.21f, 0.25f), Color.black, 0.45f, 0.6f);
        Material visor = Mat("Visor", new Color(0.1f, 0.8f, 1f), new Color(0.3f, 1.8f, 2.4f), 0.9f, 0f);
        Material luzRoja = Mat("LuzAntena", new Color(1f, 0.2f, 0.15f), new Color(2.5f, 0.3f, 0.2f), 0.8f, 0f);

        // Raíz con los pies en el suelo (la esfera tiene radio 0,5).
        GameObject raiz = Vacio("Personaje", jugador.transform, new Vector3(0f, -0.5f, 0f));
        Undo.RegisterCreatedObjectUndo(raiz, "Crear personaje");

        // ----- Piernas (bajo la raíz: no rebotan con el cuerpo) -----
        Transform piernaIzq = Pierna("PiernaIzquierda", raiz.transform, -0.11f, traje, gris);
        Transform piernaDer = Pierna("PiernaDerecha", raiz.transform, 0.11f, traje, gris);

        // ----- Cuerpo (cadera hacia arriba) -----
        Transform cuerpo = Vacio("Cuerpo", raiz.transform, new Vector3(0f, 0.62f, 0f)).transform;
        Pieza(PrimitiveType.Cube, "Cinturon", cuerpo, new Vector3(0f, 0.04f, 0f), new Vector3(0.4f, 0.1f, 0.27f), gris);

        Transform torso = Vacio("Torso", cuerpo, new Vector3(0f, 0.3f, 0f)).transform;
        Pieza(PrimitiveType.Capsule, "TorsoMalla", torso, Vector3.zero, new Vector3(0.42f, 0.3f, 0.3f), traje);
        Pieza(PrimitiveType.Cube, "Pecho", torso, new Vector3(0f, 0.08f, 0.13f), new Vector3(0.26f, 0.2f, 0.06f), blanco);
        Pieza(PrimitiveType.Cube, "Emblema", torso, new Vector3(0f, 0.09f, 0.165f), new Vector3(0.08f, 0.08f, 0.02f), visor);
        Pieza(PrimitiveType.Cube, "Mochila", torso, new Vector3(0f, 0.04f, -0.19f), new Vector3(0.3f, 0.34f, 0.14f), gris);
        Pieza(PrimitiveType.Cube, "LuzMochila", torso, new Vector3(0f, 0.04f, -0.265f), new Vector3(0.18f, 0.04f, 0.02f), visor);

        Transform cabeza = Vacio("Cabeza", cuerpo, new Vector3(0f, 0.82f, 0f)).transform;
        Pieza(PrimitiveType.Cylinder, "Cuello", cabeza, new Vector3(0f, -0.2f, 0f), new Vector3(0.12f, 0.05f, 0.12f), gris);
        Pieza(PrimitiveType.Sphere, "Casco", cabeza, Vector3.zero, new Vector3(0.36f, 0.34f, 0.34f), blanco);
        Pieza(PrimitiveType.Cube, "Visor", cabeza, new Vector3(0f, 0.02f, 0.14f), new Vector3(0.27f, 0.1f, 0.07f), visor);
        Pieza(PrimitiveType.Cylinder, "Antena", cabeza, new Vector3(0.1f, 0.24f, 0f), new Vector3(0.025f, 0.08f, 0.025f), gris);
        Pieza(PrimitiveType.Sphere, "LuzAntena", cabeza, new Vector3(0.1f, 0.33f, 0f), Vector3.one * 0.06f, luzRoja);

        Transform brazoIzq = Brazo("BrazoIzquierdo", cuerpo, -0.28f, traje, blanco);
        Transform brazoDer = Brazo("BrazoDerecho", cuerpo, 0.28f, traje, blanco);

        // ----- Animación -----
        AnimacionPersonaje anim = raiz.AddComponent<AnimacionPersonaje>();
        anim.jugador = jugador;
        anim.cuerpo = cuerpo;
        anim.torso = torso;
        anim.cabeza = cabeza;
        anim.brazoIzquierdo = brazoIzq;
        anim.brazoDerecho = brazoDer;
        anim.piernaIzquierda = piernaIzq;
        anim.piernaDerecha = piernaDer;

        // ----- Activar el modo personaje -----
        Undo.RecordObject(jugador, "Modo personaje");
        jugador.modoPersonaje = true;
        EditorUtility.SetDirty(jugador);

        MeshRenderer esfera = jugador.GetComponent<MeshRenderer>();
        if (esfera != null)
        {
            Undo.RecordObject(esfera, "Ocultar esfera");
            esfera.enabled = false;
        }

        Undo.CollapseUndoOperations(grupo);
        EditorSceneManager.MarkSceneDirty(jugador.gameObject.scene);
        Selection.activeGameObject = raiz;
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();

        Debug.Log("Etapa 7: personaje humanoide creado (robot explorador).");
        EditorUtility.DisplayDialog("Juego",
            "Personaje creado.\n\nSe mueve como personaje (acelera y frena), resbala en el hielo y se anima solo." +
            "\n\nPara volver a la pelota: Juego > 8. Volver a la pelota.\n\nNo olvides guardar con Ctrl+S.", "OK");
    }

    [MenuItem("Juego/8. Volver a la pelota", false, 8)]
    public static void VolverPelota()
    {
        if (EditorApplication.isPlaying) return;
        movimiento jugador = Object.FindFirstObjectByType<movimiento>();
        if (jugador == null) return;

        Undo.SetCurrentGroupName("Volver a la pelota");
        Undo.RecordObject(jugador, "Modo pelota");
        jugador.modoPersonaje = false;
        EditorUtility.SetDirty(jugador);

        MeshRenderer esfera = jugador.GetComponent<MeshRenderer>();
        if (esfera != null)
        {
            Undo.RecordObject(esfera, "Mostrar esfera");
            esfera.enabled = true;
        }

        Transform personaje = jugador.transform.Find("Personaje");
        if (personaje != null)
        {
            Undo.RecordObject(personaje.gameObject, "Ocultar personaje");
            personaje.gameObject.SetActive(false);
        }

        EditorSceneManager.MarkSceneDirty(jugador.gameObject.scene);
        Debug.Log("Modo pelota activado (el personaje queda oculto; usa la opción 7 para volver a él).");
    }

    // ---------- Piezas ----------

    private static Transform Pierna(string nombre, Transform padre, float x, Material traje, Material gris)
    {
        Transform cadera = Vacio(nombre, padre, new Vector3(x, 0.62f, 0f)).transform;
        Pieza(PrimitiveType.Capsule, "Pierna", cadera, new Vector3(0f, -0.29f, 0f), new Vector3(0.17f, 0.29f, 0.17f), traje);
        Pieza(PrimitiveType.Cube, "Bota", cadera, new Vector3(0f, -0.56f, 0.04f), new Vector3(0.17f, 0.12f, 0.27f), gris);
        return cadera;
    }

    private static Transform Brazo(string nombre, Transform cuerpo, float x, Material traje, Material blanco)
    {
        Transform hombro = Vacio(nombre, cuerpo, new Vector3(x, 0.52f, 0f)).transform;
        Pieza(PrimitiveType.Sphere, "Hombro", hombro, Vector3.zero, Vector3.one * 0.15f, blanco);
        Pieza(PrimitiveType.Capsule, "Brazo", hombro, new Vector3(0f, -0.22f, 0f), new Vector3(0.11f, 0.22f, 0.11f), traje);
        Pieza(PrimitiveType.Sphere, "Mano", hombro, new Vector3(0f, -0.46f, 0f), Vector3.one * 0.12f, blanco);
        return hombro;
    }

    private static GameObject Vacio(string nombre, Transform padre, Vector3 posicionLocal)
    {
        GameObject obj = new GameObject(nombre);
        obj.transform.SetParent(padre, false);
        obj.transform.localPosition = posicionLocal;
        return obj;
    }

    private static void Pieza(PrimitiveType tipo, string nombre, Transform padre, Vector3 posicionLocal,
        Vector3 escala, Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(tipo);
        obj.name = nombre;
        Object.DestroyImmediate(obj.GetComponent<Collider>()); // solo visual
        obj.transform.SetParent(padre, false);
        obj.transform.localPosition = posicionLocal;
        obj.transform.localScale = escala;
        obj.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static Material Mat(string nombre, Color color, Color emision, float suavidad, float metal)
    {
        if (!AssetDatabase.IsValidFolder(CarpetaMateriales))
        {
            AssetDatabase.CreateFolder("Assets/Materiales", "Personaje");
        }

        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(shader != null ? shader : Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, ruta);
        }

        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", suavidad);
        mat.SetFloat("_Metallic", metal);
        if (emision != Color.black)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emision);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
