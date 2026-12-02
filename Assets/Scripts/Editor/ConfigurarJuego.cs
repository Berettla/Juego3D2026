using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Menú "Juego > 5. Crear GameManager y HUD".
// Crea (o reutiliza) el GameManager y construye la interfaz con TextMeshPro:
// HUD (monedas, tiempo y vidas), avisos, destello de daño, panel de pausa
// y panel de victoria/derrota con botón de reinicio, dejando todo conectado.
// Si ya existe un HUD lo reemplaza, sin perder la configuración del GameManager.
public static class ConfigurarJuego
{
    private static readonly Color ColorFondo = new Color(0.05f, 0.07f, 0.12f, 0.65f);
    private static readonly Color ColorCaja = new Color(0.10f, 0.12f, 0.19f, 0.97f);
    private static readonly Color ColorVerde = new Color(0.20f, 0.65f, 0.32f);
    private static readonly Color ColorAzul = new Color(0.22f, 0.45f, 0.85f);

    private static Sprite spriteRedondeado;
    private static Material materialContorno;

    [MenuItem("Juego/5. Crear GameManager y HUD", false, 5)]
    public static void Crear()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Juego", "Sal del modo Play antes de ejecutar esta opción.", "OK");
            return;
        }

        Undo.SetCurrentGroupName("Crear GameManager y HUD");
        int grupo = Undo.GetCurrentGroup();

        spriteRedondeado = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        materialContorno = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Outline.mat");

        // ----- GameManager (se reutiliza si ya existe) -----
        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        bool gmNuevo = gm == null;
        if (gmNuevo)
        {
            GameObject gmObj = new GameObject("GameManager");
            Undo.RegisterCreatedObjectUndo(gmObj, "Crear GameManager");
            gm = gmObj.AddComponent<GameManager>();
            gm.tiempoInicial = 150f;
        }
        else
        {
            Undo.RecordObject(gm, "Actualizar GameManager");
        }

        if (gm.jugador == null) gm.jugador = Object.FindFirstObjectByType<movimiento>();
        if (gm.compuerta == null) gm.compuerta = Object.FindFirstObjectByType<Compuerta>(FindObjectsInactive.Include);
        if (gm.monedasEscenario2 == null)
        {
            GameObject monedas2 = GameObject.Find("MonedasEscenario2");
            if (monedas2 != null) gm.monedasEscenario2 = monedas2.transform;
        }

        // El checkpoint de entrada al escenario 2 activa el cambio de ambiente.
        bool entradaMarcada = false;
        foreach (Checkpoint cp in Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None))
        {
            if (cp.name == "CP_Escenario2")
            {
                Undo.RecordObject(cp, "Marcar entrada escenario 2");
                cp.entradaEscenario2 = true;
                EditorUtility.SetDirty(cp);
                entradaMarcada = true;
            }
        }

        // Niebla activada con densidad 0: no se ve, pero asegura que los shaders
        // incluyan la niebla que aparece en el escenario 2.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0f;

        // Oculta el Canvas antiguo de la Eva 3 (textos con UnityEngine.UI.Text).
        foreach (Text antiguo in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
        {
            Canvas canvasAntiguo = antiguo.GetComponentInParent<Canvas>();
            if (canvasAntiguo != null && canvasAntiguo.gameObject.activeSelf)
            {
                Undo.RecordObject(canvasAntiguo.gameObject, "Ocultar Canvas antiguo");
                canvasAntiguo.gameObject.SetActive(false);
                Debug.Log("Canvas antiguo ocultado: " + canvasAntiguo.name);
            }
        }

        // Reemplaza el HUD anterior, si existe (incluye menús que ya no se usan).
        GameObject hudAnterior = GameObject.Find("HUD");
        if (hudAnterior != null && hudAnterior.GetComponent<Canvas>() != null)
        {
            Undo.DestroyObjectImmediate(hudAnterior);
        }

        // ----- Canvas -----
        GameObject canvasObj = new GameObject("HUD", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(canvasObj, "Crear HUD");
        canvasObj.layer = LayerMask.NameToLayer("UI");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();
        Transform raiz = canvasObj.transform;

        // ----- Monedas (arriba a la izquierda) -----
        RectTransform panelMonedas = Panel(raiz, "PanelMonedas", ColorFondo,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(640, 120));
        gm.textoMonedas = TextoRelleno(panelMonedas, "TextoMonedas", "Monedas: 0 / 0", 42,
            TextAlignmentOptions.MidlineLeft, new Vector2(26, 10), new Vector2(0f, 0.5f));

        // ----- Tiempo (arriba al centro) -----
        RectTransform panelTiempo = Panel(raiz, "PanelTiempo", ColorFondo,
            new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(280, 120));
        TextMeshProUGUI etiqueta = Texto(panelTiempo, "Etiqueta", "TIEMPO", 24, TextAlignmentOptions.Top,
            new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(260, 32));
        etiqueta.color = new Color(1f, 1f, 1f, 0.7f);
        gm.textoTiempo = Texto(panelTiempo, "TextoTiempo", "02:30", 64, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -14), new Vector2(260, 80));
        gm.textoTiempo.fontStyle = FontStyles.Bold;

        // ----- Vidas (arriba a la derecha) -----
        RectTransform panelVidas = Panel(raiz, "PanelVidas", ColorFondo,
            new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30), new Vector2(380, 120));
        gm.textoVidas = TextoRelleno(panelVidas, "TextoVidas", "Vidas ♥♥♥", 52,
            TextAlignmentOptions.Center, new Vector2(16, 10), new Vector2(0.5f, 0.5f));

        // ----- Aviso central -----
        gm.textoAviso = Texto(raiz, "TextoAviso", "", 48, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 200));
        gm.textoAviso.color = new Color(1f, 0.9f, 0.3f);
        gm.textoAviso.fontStyle = FontStyles.Bold;

        // ----- Ayuda de controles (abajo a la izquierda) -----
        TextMeshProUGUI ayuda = Texto(raiz, "TextoAyuda", "WASD / Flechas: mover   Espacio: saltar   Esc: pausa", 26,
            TextAlignmentOptions.BottomLeft, new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 24), new Vector2(1000, 40));
        ayuda.color = new Color(1f, 1f, 1f, 0.6f);

        // ----- Destello de daño (pantalla completa) -----
        GameObject destello = Rect(raiz, "DestelloDanio");
        Estirar(destello.GetComponent<RectTransform>());
        Image imgDestello = destello.AddComponent<Image>();
        imgDestello.color = new Color(1f, 0f, 0f, 0f);
        imgDestello.raycastTarget = false;
        gm.destelloDanio = imgDestello;

        // ----- Panel de pausa -----
        GameObject pausa = Fondo(raiz, "PanelPausa");
        RectTransform cajaPausa = Panel(pausa.transform, "Caja", ColorCaja,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 560));
        TextMeshProUGUI tituloPausa = Texto(cajaPausa, "Titulo", "PAUSA", 96, TextAlignmentOptions.Center,
            new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(650, 130));
        tituloPausa.fontStyle = FontStyles.Bold;
        Boton(cajaPausa, "BotonContinuar", "CONTINUAR", ColorVerde, new Vector2(0, 30), gm.Continuar);
        Boton(cajaPausa, "BotonReiniciarPausa", "REINICIAR", ColorAzul, new Vector2(0, -100), gm.Reiniciar);
        TextMeshProUGUI ayudaPausa = Texto(cajaPausa, "Ayuda", "Presiona Esc para continuar", 28, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(650, 40));
        ayudaPausa.color = new Color(1f, 1f, 1f, 0.6f);
        gm.panelPausa = pausa;
        pausa.SetActive(false);

        // ----- Panel de fin de partida (victoria / derrota) -----
        GameObject fin = Fondo(raiz, "PanelFin");
        RectTransform cajaFin = Panel(fin.transform, "Caja", ColorCaja,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940, 700));
        gm.textoTituloFin = Texto(cajaFin, "Titulo", "¡VICTORIA!", 100, TextAlignmentOptions.Center,
            new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(880, 130));
        gm.textoTituloFin.fontStyle = FontStyles.Bold;
        gm.textoResumenFin = Texto(cajaFin, "Resumen", "Resumen", 36, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(880, 300));
        RectTransform botonFin = Boton(cajaFin, "BotonReiniciar", "REINICIAR", ColorVerde, Vector2.zero, gm.Reiniciar);
        botonFin.anchorMin = botonFin.anchorMax = new Vector2(0.5f, 0f);
        botonFin.pivot = new Vector2(0.5f, 0f);
        botonFin.anchoredPosition = new Vector2(0, 50);
        gm.panelFin = fin;
        fin.SetActive(false);

        // ----- EventSystem (necesario para hacer clic en los botones) -----
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            Undo.RegisterCreatedObjectUndo(es, "Crear EventSystem");
        }

        EditorUtility.SetDirty(gm);
        Undo.CollapseUndoOperations(grupo);
        EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
        Selection.activeGameObject = gm.gameObject;

        string aviso = (gmNuevo ? "GameManager y HUD creados." : "HUD actualizado (se conservó el GameManager existente).") +
                       "\n\nNo olvides guardar la escena con Ctrl+S.";
        if (gm.monedasEscenario2 == null) aviso += "\n\n• Falta asignar 'Monedas Escenario 2' en el GameManager.";
        if (gm.compuerta == null) aviso += "\n• Falta asignar 'Compuerta' en el GameManager.";
        if (gm.jugador == null) aviso += "\n• Falta asignar 'Jugador' en el GameManager.";
        if (!entradaMarcada) aviso += "\n• No se encontró 'CP_Escenario2': marca 'Entrada Escenario 2' en el checkpoint de entrada.";
        Debug.Log("Etapa 5: " + (gmNuevo ? "GameManager y HUD creados." : "HUD actualizado."));
        EditorUtility.DisplayDialog("Juego", aviso, "OK");
    }

    // ---------- Utilidades ----------

    private static GameObject Rect(Transform padre, string nombre)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform));
        obj.layer = padre.gameObject.layer;
        obj.transform.SetParent(padre, false);
        return obj;
    }

    private static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Fondo oscuro a pantalla completa (bloquea los clics al juego).
    private static GameObject Fondo(Transform padre, string nombre)
    {
        GameObject obj = Rect(padre, nombre);
        Estirar(obj.GetComponent<RectTransform>());
        obj.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
        return obj;
    }

    private static RectTransform Panel(Transform padre, string nombre, Color color,
        Vector2 ancla, Vector2 pivote, Vector2 posicion, Vector2 tamano)
    {
        GameObject obj = Rect(padre, nombre);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = ancla;
        rt.pivot = pivote;
        rt.anchoredPosition = posicion;
        rt.sizeDelta = tamano;

        Image img = obj.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        Redondear(img);
        return rt;
    }

    private static void Redondear(Image img)
    {
        if (spriteRedondeado != null)
        {
            img.sprite = spriteRedondeado;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.35f; // bordes más redondeados
        }
    }

    private static TextMeshProUGUI Texto(Transform padre, string nombre, string texto, float tamano,
        TextAlignmentOptions alineacion, Vector2 ancla, Vector2 pivote, Vector2 posicion, Vector2 tamanoCaja)
    {
        GameObject obj = Rect(padre, nombre);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = ancla;
        rt.pivot = pivote;
        rt.anchoredPosition = posicion;
        rt.sizeDelta = tamanoCaja;
        return ConfigurarTexto(obj, texto, tamano, alineacion);
    }

    // Texto que ocupa todo su panel, con márgenes.
    private static TextMeshProUGUI TextoRelleno(Transform padre, string nombre, string texto, float tamano,
        TextAlignmentOptions alineacion, Vector2 margen, Vector2 pivote)
    {
        GameObject obj = Rect(padre, nombre);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = pivote;
        rt.offsetMin = margen;
        rt.offsetMax = -margen;
        return ConfigurarTexto(obj, texto, tamano, alineacion);
    }

    private static TextMeshProUGUI ConfigurarTexto(GameObject obj, string texto, float tamano,
        TextAlignmentOptions alineacion)
    {
        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = texto;
        tmp.fontSize = tamano;
        tmp.alignment = alineacion;
        tmp.color = Color.white;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        tmp.richText = true;
        if (materialContorno != null)
        {
            tmp.fontSharedMaterial = materialContorno;
        }
        return tmp;
    }

    private static RectTransform Boton(Transform padre, string nombre, string texto, Color color,
        Vector2 posicion, UnityAction accion)
    {
        GameObject obj = Rect(padre, nombre);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = posicion;
        rt.sizeDelta = new Vector2(400, 100);

        Image img = obj.AddComponent<Image>();
        img.color = color;
        Redondear(img);

        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock colores = btn.colors;
        colores.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
        colores.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        colores.colorMultiplier = 1.2f;
        btn.colors = colores;
        UnityEventTools.AddPersistentListener(btn.onClick, accion);

        TextMeshProUGUI tmp = TextoRelleno(obj.transform, "Texto", texto, 44,
            TextAlignmentOptions.Center, Vector2.zero, new Vector2(0.5f, 0.5f));
        tmp.fontStyle = FontStyles.Bold;
        return rt;
    }
}
