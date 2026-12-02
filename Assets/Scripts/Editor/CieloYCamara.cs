using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Menú "Juego > 6. Cielo y cámara".
// - Cielo HDRI soleado para el escenario 1 (Poly Haven, en Assets/Descargas/Cielo).
// - Cielo de atardecer rojizo para el escenario 2 (el GameManager lo cambia al entrar).
// - Luz ambiental y reflejos acordes al cielo.
// - Cámara más baja (24°) para que el cielo se vea de fondo.
public static class CieloYCamara
{
    private const string CarpetaCielos = "Assets/Descargas/Cielo";
    private const string CarpetaMateriales = "Assets/Materiales/Cielos";

    [MenuItem("Juego/6. Cielo y cámara", false, 6)]
    public static void Ejecutar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Juego", "Sal del modo Play antes de ejecutar esta opción.", "OK");
            return;
        }

        Undo.SetCurrentGroupName("Cielo y cámara");
        int grupo = Undo.GetCurrentGroup();
        string informe = "";

        Cubemap cubo1 = ImportarCielo("kloofendal_48d_partly_cloudy_puresky_2k.hdr");
        Cubemap cubo2 = ImportarCielo("the_sky_is_on_fire_2k.hdr");
        Material cielo1 = cubo1 != null ? MaterialCielo("Cielo_Escenario1", cubo1, 1.1f) : null;
        Material cielo2 = cubo2 != null ? MaterialCielo("Cielo_Escenario2", cubo2, 1f) : null;

        if (cielo1 != null)
        {
            RenderSettings.skybox = cielo1;
            // Luz ambiental de tres colores (no depende de hornear la iluminación).
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.8f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.58f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.27f, 0.22f);
            // Reflejos del cielo en los materiales.
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = cubo1;
            informe += "• Cielo HDRI soleado en el escenario 1.\n";
        }
        else
        {
            informe += "• No se encontró el cielo del escenario 1 en " + CarpetaCielos + ".\n";
        }

        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm != null && cielo2 != null)
        {
            Undo.RecordObject(gm, "Cielo del escenario 2");
            gm.cieloEscenario2 = cielo2;
            gm.reflejoEscenario2 = cubo2;
            EditorUtility.SetDirty(gm);
            informe += "• Cielo de atardecer en el escenario 2 (cambia al entrar).\n";
        }
        else if (gm == null)
        {
            informe += "• No hay GameManager: ejecuta primero Juego > 5.\n";
        }

        // Cámara más baja: el borde superior de la imagen queda sobre el horizonte.
        Camera cam = Camera.main;
        movimiento jugador = Object.FindFirstObjectByType<movimiento>();
        if (cam != null && jugador != null)
        {
            Undo.RecordObject(cam.transform, "Ángulo de cámara");
            cam.transform.position = jugador.transform.position + new Vector3(0f, 5.6f, -9.8f);
            cam.transform.rotation = Quaternion.Euler(24f, 0f, 0f);
            Undo.RecordObject(cam, "Cámara");
            cam.fieldOfView = 58f;
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 1000f);
            informe += "• Cámara a 24° (antes 45°): ahora se ve el cielo.\n";
        }

        Undo.CollapseUndoOperations(grupo);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Etapa 6: cielo y cámara.\n" + informe);
        EditorUtility.DisplayDialog("Juego", "Listo:\n\n" + informe + "\nNo olvides guardar la escena con Ctrl+S.", "OK");
    }

    private static Cubemap ImportarCielo(string archivo)
    {
        string ruta = CarpetaCielos + "/" + archivo;
        TextureImporter imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp == null) return null;

        if (imp.textureShape != TextureImporterShape.TextureCube)
        {
            imp.textureShape = TextureImporterShape.TextureCube;
            imp.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
            imp.maxTextureSize = 2048;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Cubemap>(ruta);
    }

    private static Material MaterialCielo(string nombre, Cubemap cubo, float exposicion)
    {
        CrearCarpeta(CarpetaMateriales);
        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat == null)
        {
            Shader shader = Shader.Find("Skybox/Cubemap");
            if (shader == null) return null;
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, ruta);
        }
        mat.SetTexture("_Tex", cubo);
        mat.SetFloat("_Exposure", exposicion);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void CrearCarpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
        CrearCarpeta(padre);
        AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
    }
}
