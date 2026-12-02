using UnityEditor;
using UnityEngine;

// Menú "Juego > 9. Monedas con forma de moneda".
// Modifica los prefabs Coleccionable y ColeccionableEspecial (cambian todas las monedas):
// - Normal: disco dorado con borde, cara en relieve y emblema central.
// - Especial: moneda más grande con borde dorado y cara roja.
// Ambas giran mostrando cara y canto y flotan. Se mantiene el trigger original,
// así que la recolección y el conteo no cambian.
public static class MejorarMonedas
{
    private const string Carpeta = "Assets/Materiales/Monedas";

    [MenuItem("Juego/9. Monedas con forma de moneda", false, 9)]
    public static void Ejecutar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Juego", "Sal del modo Play antes de ejecutar esta opción.", "OK");
            return;
        }

        Material oro = Mat("Oro", new Color(1f, 0.78f, 0.18f), new Color(0.45f, 0.3f, 0.04f), 0.85f, 1f);
        Material oroOscuro = Mat("OroOscuro", new Color(0.8f, 0.52f, 0.1f), new Color(0.2f, 0.12f, 0.01f), 0.75f, 1f);
        Material rojo = Mat("Rojo", new Color(0.85f, 0.08f, 0.12f), new Color(0.6f, 0.03f, 0.05f), 0.9f, 0.3f);

        string informe = "";
        informe += Convertir("Assets/Prefabs/Coleccionable.prefab", 0.7f, 0.1f, oroOscuro, oro, oroOscuro, 140f)
            ? "• Monedas normales: disco dorado con borde y emblema.\n" : "";
        informe += Convertir("Assets/Prefabs/ColeccionableEspecial.prefab", 0.95f, 0.12f, oro, rojo, oro, 100f)
            ? "• Monedas especiales: moneda grande con cara roja.\n" : "";

        AssetDatabase.SaveAssets();
        if (informe == "") informe = "Las monedas ya tenían forma de moneda (no se cambió nada).\n";
        Debug.Log("Etapa 9: monedas.\n" + informe);
        EditorUtility.DisplayDialog("Juego", informe + "\nPrueba en Play para verlas girar.", "OK");
    }

    // diametro y grosor en metros.
    private static bool Convertir(string ruta, float diametro, float grosor, Material borde, Material cara,
        Material emblema, float giro)
    {
        GameObject raiz = PrefabUtility.LoadPrefabContents(ruta);
        if (raiz == null) return false;
        try
        {
            if (raiz.transform.Find("Moneda") != null) return false;

            // Oculta el cubo original y quita su giro en 3 ejes; el trigger se mantiene.
            MeshRenderer cubo = raiz.GetComponent<MeshRenderer>();
            if (cubo != null) cubo.enabled = false;
            // Quita el script Rotador de la Eva 3 si todavía está (se busca por nombre).
            Component rotador = raiz.GetComponent("Rotador");
            if (rotador != null) Object.DestroyImmediate(rotador, true);
            raiz.transform.localRotation = Quaternion.identity;

            MonedaAnimada anim = raiz.GetComponent<MonedaAnimada>();
            if (anim == null) anim = raiz.AddComponent<MonedaAnimada>();
            anim.velocidadGiro = giro;

            // Las piezas se compensan con la escala del prefab para medir en metros.
            float k = 1f / Mathf.Max(0.001f, raiz.transform.localScale.x);
            Transform moneda = new GameObject("Moneda").transform;
            moneda.SetParent(raiz.transform, false);
            moneda.localRotation = Quaternion.Euler(90f, 0f, 0f); // de canto: la cara mira hacia adelante

            // Un cilindro de Unity mide 1 de diámetro y 2 de alto: altura = grosor / 2.
            Pieza(moneda, "Borde", diametro, grosor, k, borde);
            Pieza(moneda, "Cara", diametro * 0.78f, grosor * 1.25f, k, cara);
            Pieza(moneda, "Emblema", diametro * 0.32f, grosor * 1.5f, k, emblema);

            PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(raiz);
        }
    }

    private static void Pieza(Transform padre, string nombre, float diametro, float grosor, float k, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = nombre;
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        obj.transform.SetParent(padre, false);
        obj.transform.localScale = new Vector3(diametro, grosor / 2f, diametro) * k;
        obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static Material Mat(string nombre, Color color, Color emision, float suavidad, float metal)
    {
        if (!AssetDatabase.IsValidFolder(Carpeta))
        {
            AssetDatabase.CreateFolder("Assets/Materiales", "Monedas");
        }

        string ruta = Carpeta + "/" + nombre + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        mat = new Material(shader != null ? shader : Shader.Find("Standard"));
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", suavidad);
        mat.SetFloat("_Metallic", metal);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emision); // brillo suave para que se vean desde lejos
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }
}
