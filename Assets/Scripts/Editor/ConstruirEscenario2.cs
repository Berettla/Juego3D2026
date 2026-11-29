using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Construye por etapas el escenario 2 ("Volcán") y los elementos de la Eva 4.
// Cada etapa se ejecuta desde el menú "Juego" y se puede deshacer con Ctrl+Z.
//
// Recorrido del escenario 2 (parte al norte de PlataformaMeta, x=45 z=83):
//   Puente de entrada (compuerta) -> Plataforma de entrada (checkpoint)
//   -> Pasarela estrecha con 2 bloques que patrullan
//   -> Plataforma con cruz giratoria
//   -> Piedras de salto hacia el este
//   -> Plataforma de descanso (checkpoint + bonus)
//   -> Corredor con 2 pistones
//   -> Plataforma final con estrechamiento.
// Todo sobre un lago de lava que quita 1 vida al tocarlo.
public static class ConstruirEscenario2
{
    private const string CarpetaMateriales = "Assets/Materiales/Escenario2";

    // =====================================================================
    // ETAPA 1: geometría y ambientación del escenario 2
    // =====================================================================
    [MenuItem("Juego/1. Crear Escenario 2", false, 1)]
    public static void Etapa1()
    {
        if (!PuedeCrear("Escenario2")) return;
        Undo.SetCurrentGroupName("Etapa 1: Escenario 2");
        int grupo = Undo.GetCurrentGroup();

        Material basalto = Mat("Basalto", new Color(0.20f, 0.17f, 0.17f), Color.black, 0.15f);
        Material roca = Mat("RocaVolcanica", new Color(0.32f, 0.22f, 0.20f), Color.black, 0.1f);
        Material lava = Mat("Lava", new Color(1f, 0.35f, 0.05f), new Color(2.5f, 0.6f, 0.05f), 0.6f);
        Material muro = Mat("MuroObsidiana", new Color(0.08f, 0.06f, 0.10f), Color.black, 0.8f);

        GameObject raiz = Raiz("Escenario2");
        Transform plataformas = Hijo(raiz.transform, "Plataformas");
        Transform muros = Hijo(raiz.transform, "Muros");
        Transform luces = Hijo(raiz.transform, "Luces");

        // Plataformas (posición = centro; superficie = y + 0.25).
        Cubo("PuenteEntrada", plataformas, new Vector3(45f, 3.75f, 92f), new Vector3(3f, 0.5f, 8f), basalto);
        Cubo("PlataformaEntrada", plataformas, new Vector3(45f, 3.75f, 100f), new Vector3(8f, 0.5f, 8f), basalto);
        Cubo("PasarelaEstrecha", plataformas, new Vector3(45f, 3.75f, 112f), new Vector3(2.5f, 0.5f, 16f), roca);
        Cubo("PlataformaCruz", plataformas, new Vector3(45f, 3.75f, 126f), new Vector3(10f, 0.5f, 12f), basalto);
        Cubo("PiedraSalto1", plataformas, new Vector3(52.75f, 3.95f, 126f), new Vector3(2.5f, 0.5f, 2.5f), roca);
        Cubo("PiedraSalto2", plataformas, new Vector3(56.75f, 4.15f, 126.5f), new Vector3(2.5f, 0.5f, 2.5f), roca);
        Cubo("PiedraSalto3", plataformas, new Vector3(60.75f, 4.35f, 126f), new Vector3(2.5f, 0.5f, 2.5f), roca);
        Cubo("PlataformaDescanso", plataformas, new Vector3(67f, 4.35f, 126f), new Vector3(8f, 0.5f, 8f), basalto);
        Cubo("CorredorPistones", plataformas, new Vector3(67f, 4.35f, 138f), new Vector3(4f, 0.5f, 16f), roca);
        Cubo("PlataformaFinal2", plataformas, new Vector3(67f, 4.35f, 152f), new Vector3(12f, 0.5f, 12f), basalto);

        // Barreras estáticas: muros laterales de la plataforma de entrada
        // y un estrechamiento en la plataforma final.
        Cubo("MuroEntradaO", muros, new Vector3(41.25f, 4.6f, 100f), new Vector3(0.5f, 1.2f, 8f), muro);
        Cubo("MuroEntradaE", muros, new Vector3(48.75f, 4.6f, 100f), new Vector3(0.5f, 1.2f, 8f), muro);
        Cubo("EstrechamientoO", muros, new Vector3(63.5f, 5.2f, 150f), new Vector3(5f, 1.2f, 0.5f), muro);
        Cubo("EstrechamientoE", muros, new Vector3(70.5f, 5.2f, 150f), new Vector3(5f, 1.2f, 0.5f), muro);
        Cubo("MuroFinalN", muros, new Vector3(67f, 5.2f, 157.75f), new Vector3(12f, 1.2f, 0.5f), muro);

        // Lago de lava bajo todo el escenario 2 (superficie en y = 1).
        GameObject lago = Cubo("LagoLava", raiz.transform, new Vector3(57.5f, 0.75f, 127f), new Vector3(60f, 0.5f, 76f), lava);
        Peligro peligroLava = lago.AddComponent<Peligro>();
        peligroLava.esLava = true;

        // Luces anaranjadas para la ambientación volcánica.
        Luz("LuzLava1", luces, new Vector3(45f, 7f, 108f));
        Luz("LuzLava2", luces, new Vector3(45f, 7f, 126f));
        Luz("LuzLava3", luces, new Vector3(58f, 7f, 126f));
        Luz("LuzLava4", luces, new Vector3(67f, 7f, 140f));
        Luz("LuzLava5", luces, new Vector3(67f, 7f, 154f));

        Undo.CollapseUndoOperations(grupo);
        Terminar(raiz, "Etapa 1: creado Escenario2 (10 plataformas, 5 muros, lago de lava y 5 luces).");
    }

    // =====================================================================
    // ETAPA 2: compuerta entre escenarios y checkpoints
    // =====================================================================
    [MenuItem("Juego/2. Crear Compuerta y Checkpoints", false, 2)]
    public static void Etapa2()
    {
        if (!PuedeCrear("Checkpoints")) return;
        Undo.SetCurrentGroupName("Etapa 2: Compuerta y Checkpoints");
        int grupo = Undo.GetCurrentGroup();

        Material matCompuerta = Mat("Compuerta", new Color(0.35f, 0.2f, 0.8f), new Color(0.6f, 0.3f, 1.5f), 0.7f);
        Material matPilar = Mat("MuroObsidiana", new Color(0.08f, 0.06f, 0.10f), Color.black, 0.8f);
        Material matPad = Mat("Checkpoint", new Color(0.6f, 0.6f, 0.6f), Color.black, 0.4f);

        // Compuerta: bloquea el puente de entrada; 5 m de alto para que no se pueda saltar.
        GameObject compuertaRaiz = Raiz("AccesoEscenario2");
        GameObject compuerta = Cubo("Compuerta", compuertaRaiz.transform,
            new Vector3(45f, 6.5f, 89f), new Vector3(8f, 5f, 0.5f), matCompuerta);
        Compuerta c = compuerta.AddComponent<Compuerta>();
        c.tipo = Compuerta.TipoApertura.Bajar;
        c.distanciaBajada = 5.5f;
        c.duracion = 2f;
        Cubo("PilarO", compuertaRaiz.transform, new Vector3(40.6f, 6.5f, 89f), new Vector3(0.8f, 5.5f, 0.8f), matPilar);
        Cubo("PilarE", compuertaRaiz.transform, new Vector3(49.4f, 6.5f, 89f), new Vector3(0.8f, 5.5f, 0.8f), matPilar);

        // Checkpoints (posición = superficie de la plataforma).
        GameObject raiz = Raiz("Checkpoints");
        CrearCheckpoint("CP_PlataformaFinal", raiz.transform, new Vector3(45f, 4.0f, 19f), new Vector3(10f, 3f, 10f), matPad, "Checkpoint alcanzado");
        CrearCheckpoint("CP_ZonaDescanso", raiz.transform, new Vector3(45f, 4.92f, 42.71f), new Vector3(10f, 3f, 6f), matPad, "Checkpoint alcanzado");
        CrearCheckpoint("CP_Meta", raiz.transform, new Vector3(45f, 4.0f, 82f), new Vector3(10f, 3f, 8f), matPad, "Checkpoint alcanzado");
        CrearCheckpoint("CP_Escenario2", raiz.transform, new Vector3(45f, 4.0f, 100f), new Vector3(7f, 3f, 7f), matPad, "¡Bienvenido al Volcán! Checkpoint actualizado");
        CrearCheckpoint("CP_Descanso2", raiz.transform, new Vector3(67f, 4.6f, 126f), new Vector3(8f, 3f, 8f), matPad, "Checkpoint alcanzado");

        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm != null)
        {
            Undo.RecordObject(gm, "Asignar compuerta");
            gm.compuerta = c;
            EditorUtility.SetDirty(gm);
        }

        Undo.CollapseUndoOperations(grupo);
        Terminar(raiz, "Etapa 2: creada la compuerta (AccesoEscenario2) y 5 checkpoints." +
                       (gm != null ? " Compuerta asignada al GameManager." : ""));
    }

    // =====================================================================
    // ETAPA 3: obstáculos dinámicos peligrosos
    // =====================================================================
    [MenuItem("Juego/3. Crear Obstaculos", false, 3)]
    public static void Etapa3()
    {
        if (!PuedeCrear("Obstaculos")) return;
        Undo.SetCurrentGroupName("Etapa 3: Obstáculos");
        int grupo = Undo.GetCurrentGroup();

        Material matPeligro = Mat("Peligro", new Color(0.85f, 0.1f, 0.1f), new Color(1.2f, 0.1f, 0.05f), 0.5f);

        GameObject raiz = Raiz("Obstaculos");

        // Pasarela estrecha: 2 bloques que cruzan de lado a lado.
        Patrulla("BloquePatrulla1", raiz.transform, new Vector3(42.5f, 5f, 109f), new Vector3(1f, 2f, 1f),
            new Vector3(5f, 0f, 0f), 2.5f, matPeligro);
        Patrulla("BloquePatrulla2", raiz.transform, new Vector3(47.5f, 5f, 115f), new Vector3(1f, 2f, 1f),
            new Vector3(-5f, 0f, 0f), 3.5f, matPeligro);

        // Plataforma con cruz giratoria (se puede saltar por encima).
        GameObject cruz = new GameObject("CruzGiratoria");
        cruz.transform.SetParent(raiz.transform, false);
        cruz.transform.position = new Vector3(45f, 4.4f, 126f);
        Rigidbody rbCruz = cruz.AddComponent<Rigidbody>();
        rbCruz.isKinematic = true;
        rbCruz.useGravity = false;
        rbCruz.interpolation = RigidbodyInterpolation.Interpolate;
        BarraGiratoria giro = cruz.AddComponent<BarraGiratoria>();
        giro.gradosPorSegundo = 75f;
        cruz.AddComponent<Peligro>();
        Cubo("BrazoA", cruz.transform, cruz.transform.position, new Vector3(9f, 0.5f, 0.5f), matPeligro);
        GameObject brazoB = Cubo("BrazoB", cruz.transform, cruz.transform.position, new Vector3(9f, 0.5f, 0.5f), matPeligro);
        brazoB.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        // Corredor: 2 pistones que se mueven de lado a lado.
        Patrulla("Piston1", raiz.transform, new Vector3(66f, 5.6f, 135f), new Vector3(2f, 2f, 1f),
            new Vector3(2f, 0f, 0f), 2.5f, matPeligro);
        Patrulla("Piston2", raiz.transform, new Vector3(68f, 5.6f, 141f), new Vector3(2f, 2f, 1f),
            new Vector3(-2f, 0f, 0f), 3.2f, matPeligro);

        // La barra giratoria del escenario 1 también pasa a ser peligrosa.
        string extra = "";
        BarraGiratoria barra1 = BuscarBarraEscenario1();
        if (barra1 != null && barra1.GetComponent<Peligro>() == null)
        {
            Undo.AddComponent<Peligro>(barra1.gameObject);
            extra = " Se agregó Peligro a la BarraGiratoria del escenario 1.";
        }

        Undo.CollapseUndoOperations(grupo);
        Terminar(raiz, "Etapa 3: creados 4 bloques que patrullan y 1 cruz giratoria." + extra);
    }

    // =====================================================================
    // ETAPA 4: monedas del escenario 2 y bonificadores de tiempo
    // =====================================================================
    [MenuItem("Juego/4. Crear Monedas y Bonus de Tiempo", false, 4)]
    public static void Etapa4()
    {
        if (!PuedeCrear("MonedasEscenario2")) return;

        GameObject prefabMoneda = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Coleccionable.prefab");
        GameObject prefabEspecial = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ColeccionableEspecial.prefab");
        if (prefabMoneda == null || prefabEspecial == null)
        {
            EditorUtility.DisplayDialog("Juego", "No se encontraron los prefabs Coleccionable y ColeccionableEspecial en Assets/Prefabs.", "OK");
            return;
        }

        Undo.SetCurrentGroupName("Etapa 4: Monedas y Bonus");
        int grupo = Undo.GetCurrentGroup();

        // Las monedas del escenario 2 van dentro de este objeto (el GameManager lo usa
        // para saber qué monedas pertenecen al segundo escenario).
        GameObject monedas = Raiz("MonedasEscenario2");
        Vector3[] normales =
        {
            new Vector3(43f, 4.6f, 102f), new Vector3(47f, 4.6f, 102f),    // Plataforma de entrada
            new Vector3(45f, 4.6f, 106f), new Vector3(45f, 4.6f, 118f),    // Pasarela estrecha
            new Vector3(41.5f, 4.6f, 121.5f), new Vector3(48.5f, 4.6f, 130.5f), // Plataforma cruz
            new Vector3(56.75f, 5.0f, 126.5f),                             // Piedra de salto 2
            new Vector3(67f, 5.2f, 138f),                                  // Corredor
            new Vector3(64f, 5.2f, 154f), new Vector3(70f, 5.2f, 154f),    // Plataforma final
        };
        Vector3[] especiales =
        {
            new Vector3(45f, 4.6f, 131f),   // Detrás de la cruz giratoria
            new Vector3(67f, 5.2f, 156f),   // Al fondo de la plataforma final
        };

        for (int i = 0; i < normales.Length; i++)
        {
            Instanciar(prefabMoneda, monedas.transform, normales[i], "Moneda2_" + (i + 1));
        }
        for (int i = 0; i < especiales.Length; i++)
        {
            Instanciar(prefabEspecial, monedas.transform, especiales[i], "MonedaEspecial2_" + (i + 1));
        }

        // Bonificadores de tiempo: 1 en el escenario 1 y 2 en el escenario 2.
        Material matBonus = Mat("BonusTiempo", new Color(0.1f, 0.9f, 1f), new Color(0.2f, 1.5f, 2f), 0.8f);
        GameObject bonus = Raiz("BonusTiempo");
        Bonus("BonusTiempo1", bonus.transform, new Vector3(45f, 5.6f, 43.5f), matBonus);
        Bonus("BonusTiempo2", bonus.transform, new Vector3(67f, 5.3f, 123.5f), matBonus);
        Bonus("BonusTiempo3", bonus.transform, new Vector3(62.5f, 5.3f, 156f), matBonus);

        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm != null)
        {
            Undo.RecordObject(gm, "Asignar monedas escenario 2");
            gm.monedasEscenario2 = monedas.transform;
            EditorUtility.SetDirty(gm);
        }

        Undo.CollapseUndoOperations(grupo);
        Terminar(monedas, "Etapa 4: creadas " + (normales.Length + especiales.Length) +
                          " monedas en el escenario 2 y 3 bonus de tiempo (+15 s)." +
                          (gm != null ? " MonedasEscenario2 asignado al GameManager." : ""));
    }

    // =====================================================================
    // Utilidades
    // =====================================================================

    private static bool PuedeCrear(string nombreRaiz)
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Juego", "Sal del modo Play antes de ejecutar una etapa.", "OK");
            return false;
        }

        if (GameObject.Find(nombreRaiz) != null)
        {
            EditorUtility.DisplayDialog("Juego",
                "Ya existe '" + nombreRaiz + "' en la escena. Bórralo (o usa Ctrl+Z) si quieres volver a crear esta etapa.",
                "OK");
            return false;
        }

        return true;
    }

    private static void Terminar(GameObject seleccionar, string mensaje)
    {
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = seleccionar;
        if (SceneView.lastActiveSceneView != null)
        {
            SceneView.lastActiveSceneView.FrameSelected();
        }
        Debug.Log(mensaje);
    }

    private static GameObject Raiz(string nombre)
    {
        GameObject obj = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(obj, "Crear " + nombre);
        return obj;
    }

    private static Transform Hijo(Transform padre, string nombre)
    {
        GameObject obj = new GameObject(nombre);
        obj.transform.SetParent(padre, false);
        return obj.transform;
    }

    private static GameObject Cubo(string nombre, Transform padre, Vector3 posicion, Vector3 escala, Material material)
    {
        GameObject cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubo.name = nombre;
        cubo.transform.SetParent(padre, true);
        cubo.transform.position = posicion;
        cubo.transform.localScale = escala;
        cubo.GetComponent<MeshRenderer>().sharedMaterial = material;
        return cubo;
    }

    private static void Luz(string nombre, Transform padre, Vector3 posicion)
    {
        GameObject obj = new GameObject(nombre);
        obj.transform.SetParent(padre, false);
        obj.transform.position = posicion;
        Light luz = obj.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(1f, 0.45f, 0.1f);
        luz.range = 18f;
        luz.intensity = 4f;
    }

    private static void Patrulla(string nombre, Transform padre, Vector3 posicion, Vector3 escala,
        Vector3 desplazamiento, float velocidad, Material material)
    {
        GameObject obj = Cubo(nombre, padre, posicion, escala, material);
        Rigidbody rb = obj.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        ObstaculoPatrulla patrulla = obj.AddComponent<ObstaculoPatrulla>();
        patrulla.desplazamiento = desplazamiento;
        patrulla.velocidad = velocidad;
        obj.AddComponent<Peligro>();
    }

    private static Checkpoint CrearCheckpoint(string nombre, Transform padre, Vector3 superficie,
        Vector3 tamanoTrigger, Material matPad, string mensaje)
    {
        GameObject obj = new GameObject(nombre);
        obj.transform.SetParent(padre, false);
        obj.transform.position = superficie;

        BoxCollider zona = obj.AddComponent<BoxCollider>();
        zona.isTrigger = true;
        zona.size = tamanoTrigger;
        zona.center = new Vector3(0f, tamanoTrigger.y / 2f, 0f);

        // Disco visual que cambia a verde al activarse.
        GameObject disco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disco.name = "Indicador";
        Object.DestroyImmediate(disco.GetComponent<Collider>());
        disco.transform.SetParent(obj.transform, false);
        disco.transform.localPosition = new Vector3(0f, 0.03f, 0f);
        disco.transform.localScale = new Vector3(1.6f, 0.03f, 1.6f);
        MeshRenderer render = disco.GetComponent<MeshRenderer>();
        render.sharedMaterial = matPad;

        Checkpoint cp = obj.AddComponent<Checkpoint>();
        cp.indicador = render;
        cp.mensaje = mensaje;
        cp.alturaReaparicion = 1f;
        cp.entradaEscenario2 = nombre == "CP_Escenario2";
        return cp;
    }

    private static void Bonus(string nombre, Transform padre, Vector3 posicion, Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = nombre;
        obj.transform.SetParent(padre, true);
        obj.transform.position = posicion;
        obj.transform.localScale = Vector3.one * 0.7f;
        obj.GetComponent<MeshRenderer>().sharedMaterial = material;
        obj.GetComponent<Collider>().isTrigger = true;
        BonusTiempo b = obj.AddComponent<BonusTiempo>();
        b.segundosExtra = 15f;
    }

    private static void Instanciar(GameObject prefab, Transform padre, Vector3 posicion, string nombre)
    {
        GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        obj.name = nombre;
        obj.transform.position = posicion;
    }

    private static BarraGiratoria BuscarBarraEscenario1()
    {
        foreach (BarraGiratoria b in Object.FindObjectsByType<BarraGiratoria>(FindObjectsSortMode.None))
        {
            if (b.name == "BarraGiratoria")
            {
                return b;
            }
        }
        return null;
    }

    // Crea (o reutiliza) un material URP Lit en Assets/Materiales/Escenario2.
    private static Material Mat(string nombre, Color color, Color emision, float suavidad)
    {
        if (!AssetDatabase.IsValidFolder(CarpetaMateriales))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materiales"))
            {
                AssetDatabase.CreateFolder("Assets", "Materiales");
            }
            AssetDatabase.CreateFolder("Assets/Materiales", "Escenario2");
        }

        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat != null)
        {
            return mat;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", suavidad);

        if (emision != Color.black)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emision);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }
}
