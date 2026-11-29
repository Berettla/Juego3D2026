using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Menú "Juego > 5. Crear GameManager y HUD".
// Crea (o reutiliza) el GameManager y construye toda la interfaz con TextMeshPro:
// menú de inicio, instrucciones, cuenta regresiva, HUD (monedas, tiempo, vidas),
// destello de daño, pausa y panel de victoria/derrota con estrellas y récord.
// Si ya existe un HUD lo reemplaza, sin perder la configuración del GameManager.
public static class ConfigurarJuego
{
    private const string TituloJuego = "ESFERA AVENTURA";
    private const string RutaEstrella = "Assets/Sprites/Estrella.png";

    private static readonly Color ColorFondo = new Color(0.05f, 0.07f, 0.12f, 0.65f);
    private static readonly Color ColorCaja = new Color(0.10f, 0.12f, 0.19f, 0.97f);
    private static readonly Color ColorVerde = new Color(0.20f, 0.65f, 0.32f);
    private static readonly Color ColorAzul = new Color(0.22f, 0.45f, 0.85f);
    private static readonly Color ColorRojo = new Color(0.75f, 0.22f, 0.22f);
    private static readonly Color ColorGris = new Color(0.35f, 0.37f, 0.45f);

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

        Sprite spriteEstrella = ObtenerSpriteEstrella();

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

        // El checkpoint de entrada al Volcán activa el cambio de ambiente y música.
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
        // incluyan la niebla que aparece al entrar al Volcán.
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

        // Reemplaza el HUD anterior, si existe.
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

        // ===== HUD de juego (se oculta en el menú de inicio) =====
        GameObject grupoJuego = Rect(raiz, "Juego");
        Estirar(grupoJuego.GetComponent<RectTransform>());
        Transform juego = grupoJuego.transform;
        gm.grupoHUD = grupoJuego;

        // Monedas (arriba a la izquierda)
        RectTransform panelMonedas = Panel(juego, "PanelMonedas", ColorFondo,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(640, 120));
        gm.textoMonedas = TextoRelleno(panelMonedas, "TextoMonedas", "Monedas: 0 / 0", 42,
            TextAlignmentOptions.MidlineLeft, new Vector2(26, 10), new Vector2(0f, 0.5f));

        // Tiempo (arriba al centro)
        RectTransform panelTiempo = Panel(juego, "PanelTiempo", ColorFondo,
            new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(280, 120));
        TextMeshProUGUI etiqueta = Texto(panelTiempo, "Etiqueta", "TIEMPO", 24, TextAlignmentOptions.Top,
            new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(260, 32));
        etiqueta.color = new Color(1f, 1f, 1f, 0.7f);
        gm.textoTiempo = Texto(panelTiempo, "TextoTiempo", "02:30", 64, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -14), new Vector2(260, 80));
        gm.textoTiempo.fontStyle = FontStyles.Bold;

        // Vidas (arriba a la derecha)
        RectTransform panelVidas = Panel(juego, "PanelVidas", ColorFondo,
            new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30), new Vector2(380, 120));
        gm.textoVidas = TextoRelleno(panelVidas, "TextoVidas", "Vidas ♥♥♥", 52,
            TextAlignmentOptions.Center, new Vector2(16, 10), new Vector2(0.5f, 0.5f));

        // Aviso central
        gm.textoAviso = Texto(juego, "TextoAviso", "", 48, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 200));
        gm.textoAviso.color = new Color(1f, 0.9f, 0.3f);
        gm.textoAviso.fontStyle = FontStyles.Bold;

        // Ayuda de controles (abajo a la izquierda)
        TextMeshProUGUI ayuda = Texto(juego, "TextoAyuda", "WASD / Flechas: mover   Espacio: saltar   Esc: pausa", 26,
            TextAlignmentOptions.BottomLeft, new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 24), new Vector2(1000, 40));
        ayuda.color = new Color(1f, 1f, 1f, 0.6f);

        // Cuenta regresiva "3, 2, 1, ¡YA!"
        gm.textoCuenta = Texto(juego, "TextoCuenta", "", 220, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(900, 300));
        gm.textoCuenta.fontStyle = FontStyles.Bold;

        // ===== Destello de daño (pantalla completa) =====
        GameObject destello = Rect(raiz, "DestelloDanio");
        Estirar(destello.GetComponent<RectTransform>());
        Image imgDestello = destello.AddComponent<Image>();
        imgDestello.color = new Color(1f, 0f, 0f, 0f);
        imgDestello.raycastTarget = false;
        gm.destelloDanio = imgDestello;

        // ===== Panel de pausa =====
        GameObject pausa = Fondo(raiz, "PanelPausa", 0.7f);
        RectTransform cajaPausa = Panel(pausa.transform, "Caja", ColorCaja,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 680));
        TextMeshProUGUI tituloPausa = Texto(cajaPausa, "Titulo", "PAUSA", 96, TextAlignmentOptions.Center,
            new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(650, 130));
        tituloPausa.fontStyle = FontStyles.Bold;
        Boton(cajaPausa, "BotonContinuar", "CONTINUAR", ColorVerde, new Vector2(0, 80), gm.Continuar);
        Boton(cajaPausa, "BotonReiniciarPausa", "REINICIAR", ColorAzul, new Vector2(0, -40), gm.Reiniciar);
        Boton(cajaPausa, "BotonMenuPausa", "MENÚ PRINCIPAL", ColorGris, new Vector2(0, -160), gm.IrAlMenu);
        TextMeshProUGUI ayudaPausa = Texto(cajaPausa, "Ayuda", "Presiona Esc para continuar", 28, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(650, 40));
        ayudaPausa.color = new Color(1f, 1f, 1f, 0.6f);
        gm.panelPausa = pausa;
        pausa.SetActive(false);

        // ===== Panel de fin de partida =====
        GameObject fin = Fondo(raiz, "PanelFin", 0.7f);
        RectTransform cajaFin = Panel(fin.transform, "Caja", ColorCaja,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 880));
        gm.textoTituloFin = Texto(cajaFin, "Titulo", "¡VICTORIA!", 100, TextAlignmentOptions.Center,
            new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(900, 130));
        gm.textoTituloFin.fontStyle = FontStyles.Bold;

        // Fila de 3 estrellas
        GameObject filaEstrellas = Rect(cajaFin, "Estrellas");
        RectTransform rtFila = filaEstrellas.GetComponent<RectTransform>();
        rtFila.anchorMin = rtFila.anchorMax = new Vector2(0.5f, 1);
        rtFila.pivot = new Vector2(0.5f, 1);
        rtFila.anchoredPosition = new Vector2(0, -165);
        rtFila.sizeDelta = new Vector2(480, 130);
        gm.estrellas = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject estrella = Rect(filaEstrellas.transform, "Estrella" + (i + 1));
            RectTransform rtE = estrella.GetComponent<RectTransform>();
            rtE.anchorMin = rtE.anchorMax = rtE.pivot = new Vector2(0.5f, 0.5f);
            rtE.anchoredPosition = new Vector2((i - 1) * 150, i == 1 ? 8 : -8);
            rtE.sizeDelta = Vector2.one * (i == 1 ? 130 : 110);
            Image img = estrella.AddComponent<Image>();
            img.sprite = spriteEstrella;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = new Color(0.28f, 0.28f, 0.34f);
            gm.estrellas[i] = img;
        }

        gm.textoResumenFin = Texto(cajaFin, "Resumen", "Resumen", 34, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(920, 300));
        gm.textoRecordFin = Texto(cajaFin, "TextoRecord", "", 36, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 170), new Vector2(900, 50));
        gm.textoRecordFin.fontStyle = FontStyles.Bold;

        RectTransform botonReiniciar = Boton(cajaFin, "BotonReiniciar", "REINICIAR", ColorVerde,
            Vector2.zero, gm.Reiniciar, 380);
        AnclarAbajo(botonReiniciar, new Vector2(-200, 50));
        RectTransform botonMenuFin = Boton(cajaFin, "BotonMenu", "MENÚ", ColorGris,
            Vector2.zero, gm.IrAlMenu, 380);
        AnclarAbajo(botonMenuFin, new Vector2(200, 50));
        gm.panelFin = fin;
        fin.SetActive(false);

        // ===== Menú de inicio =====
        GameObject inicio = Fondo(raiz, "PanelInicio", 0.55f);
        TextMeshProUGUI titulo = Texto(inicio.transform, "Titulo", TituloJuego, 140, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.76f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1700, 200));
        titulo.fontStyle = FontStyles.Bold;
        titulo.color = new Color(1f, 0.85f, 0.25f);
        TextMeshProUGUI subtitulo = Texto(inicio.transform, "Subtitulo",
            "Recolecta todas las monedas de los dos escenarios antes de que se acabe el tiempo", 36,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1700, 60));
        subtitulo.color = new Color(1f, 1f, 1f, 0.85f);
        Boton(inicio.transform, "BotonJugar", "JUGAR", ColorVerde, new Vector2(0, -20), gm.Jugar, 460);
        Boton(inicio.transform, "BotonInstrucciones", "INSTRUCCIONES", ColorAzul, new Vector2(0, -140), gm.MostrarInstrucciones, 460);
        Boton(inicio.transform, "BotonSalir", "SALIR", ColorRojo, new Vector2(0, -260), gm.Salir, 460);
        gm.textoRecordInicio = Texto(inicio.transform, "TextoRecord", "Mejor tiempo: --:--", 34,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 50));
        gm.textoRecordInicio.color = new Color(1f, 0.9f, 0.5f);
        gm.panelInicio = inicio;

        // ===== Panel de instrucciones =====
        GameObject instrucciones = Fondo(raiz, "PanelInstrucciones", 0.6f);
        RectTransform cajaInstr = Panel(instrucciones.transform, "Caja", ColorCaja,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 880));
        TextMeshProUGUI tituloInstr = Texto(cajaInstr, "Titulo", "INSTRUCCIONES", 80, TextAlignmentOptions.Center,
            new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1100, 110));
        tituloInstr.fontStyle = FontStyles.Bold;
        TextMeshProUGUI cuerpo = Texto(cajaInstr, "Texto",
            "<color=#FFD54A><b>OBJETIVO</b></color>\n" +
            "Recolecta todas las monedas del escenario 1 para abrir la compuerta.\n" +
            "Luego cruza al Volcán y recolecta todas sus monedas antes de que se acabe el tiempo.\n\n" +
            "<color=#FFD54A><b>CONTROLES</b></color>\n" +
            "WASD / Flechas: mover      Espacio: saltar      Esc o P: pausa\n\n" +
            "<color=#FFD54A><b>CUIDADO</b></color>\n" +
            "<color=#FF5A5A>Obstáculos rojos</color>, <color=#FF8A3D>lava</color> y caídas al vacío te quitan 1 vida (tienes 3).\n" +
            "Reapareces en el último checkpoint (el disco se vuelve verde).\n\n" +
            "<color=#FFD54A><b>BONUS</b></color>\n" +
            "<color=#5FE8FF>Esferas celestes</color>: +15 segundos.\n" +
            "Gana hasta 3 estrellas terminando con vidas y tiempo de sobra.",
            32, TextAlignmentOptions.TopLeft, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0, 10), new Vector2(1080, 560));
        cuerpo.textWrappingMode = TextWrappingModes.Normal;
        RectTransform botonVolver = Boton(cajaInstr, "BotonVolver", "VOLVER", ColorAzul, Vector2.zero, gm.OcultarInstrucciones);
        AnclarAbajo(botonVolver, new Vector2(0, 40));
        gm.panelInstrucciones = instrucciones;
        instrucciones.SetActive(false);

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
        if (!entradaMarcada) aviso += "\n• No se encontró 'CP_Escenario2': marca 'Entrada Escenario 2' en el checkpoint de entrada al Volcán.";
        Debug.Log("Etapa 5: " + (gmNuevo ? "GameManager y HUD creados." : "HUD actualizado."));
        EditorUtility.DisplayDialog("Juego", aviso, "OK");
    }

    // ---------- Sprite de estrella (se genera una vez como PNG) ----------

    private static Sprite ObtenerSpriteEstrella()
    {
        Sprite existente = AssetDatabase.LoadAssetAtPath<Sprite>(RutaEstrella);
        if (existente != null)
        {
            return existente;
        }

        const int tamano = 128;
        const int sub = 4; // supermuestreo para bordes suaves
        Vector2[] puntos = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float angulo = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float radio = i % 2 == 0 ? 0.48f : 0.2f;
            puntos[i] = new Vector2(0.5f + Mathf.Cos(angulo) * radio, 0.47f + Mathf.Sin(angulo) * radio);
        }

        Texture2D textura = new Texture2D(tamano, tamano, TextureFormat.RGBA32, false);
        for (int y = 0; y < tamano; y++)
        {
            for (int x = 0; x < tamano; x++)
            {
                int dentro = 0;
                for (int sy = 0; sy < sub; sy++)
                {
                    for (int sx = 0; sx < sub; sx++)
                    {
                        Vector2 p = new Vector2((x + (sx + 0.5f) / sub) / tamano, (y + (sy + 0.5f) / sub) / tamano);
                        if (DentroDePoligono(p, puntos)) dentro++;
                    }
                }
                textura.SetPixel(x, y, new Color(1f, 1f, 1f, dentro / (float)(sub * sub)));
            }
        }
        textura.Apply();

        Directory.CreateDirectory(Path.GetDirectoryName(RutaEstrella));
        File.WriteAllBytes(RutaEstrella, textura.EncodeToPNG());
        Object.DestroyImmediate(textura);
        AssetDatabase.ImportAsset(RutaEstrella);

        TextureImporter importador = (TextureImporter)AssetImporter.GetAtPath(RutaEstrella);
        importador.textureType = TextureImporterType.Sprite;
        importador.spriteImportMode = SpriteImportMode.Single;
        importador.alphaIsTransparency = true;
        importador.mipmapEnabled = false;
        importador.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(RutaEstrella);
    }

    private static bool DentroDePoligono(Vector2 p, Vector2[] poligono)
    {
        bool dentro = false;
        for (int i = 0, j = poligono.Length - 1; i < poligono.Length; j = i++)
        {
            if ((poligono[i].y > p.y) != (poligono[j].y > p.y) &&
                p.x < (poligono[j].x - poligono[i].x) * (p.y - poligono[i].y) / (poligono[j].y - poligono[i].y) + poligono[i].x)
            {
                dentro = !dentro;
            }
        }
        return dentro;
    }

    // ---------- Utilidades de interfaz ----------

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

    private static void AnclarAbajo(RectTransform rt, Vector2 posicion)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = posicion;
    }

    // Fondo oscuro a pantalla completa (bloquea los clics al juego).
    private static GameObject Fondo(Transform padre, string nombre, float opacidad)
    {
        GameObject obj = Rect(padre, nombre);
        Estirar(obj.GetComponent<RectTransform>());
        obj.AddComponent<Image>().color = new Color(0f, 0f, 0f, opacidad);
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
        Vector2 posicion, UnityAction accion, float ancho = 400f)
    {
        GameObject obj = Rect(padre, nombre);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = posicion;
        rt.sizeDelta = new Vector2(ancho, 100);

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
