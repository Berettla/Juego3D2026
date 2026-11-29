using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Controla el estado de la partida: vidas, checkpoints, temporizador, monedas de
// ambos escenarios, compuerta, HUD, pausa, sonidos y pantallas de victoria/derrota.
public class GameManager : MonoBehaviour
{
    public enum Estado { Jugando, Pausa, Fin }

    public static GameManager Instancia { get; private set; }

    [Header("Jugador")]
    public movimiento jugador;
    public int vidasIniciales = 3;
    // Segundos sin recibir daño luego de perder una vida.
    public float tiempoInvulnerable = 1f;

    [Header("Tiempo")]
    public float tiempoInicial = 120f;
    public float tiempoAdvertencia = 10f;

    [Header("Monedas")]
    // Objeto padre que agrupa las monedas del escenario 2.
    // Toda moneda que no esté dentro de él cuenta para el escenario 1.
    public Transform monedasEscenario2;
    // Compuerta que conecta ambos escenarios.
    public Compuerta compuerta;

    [Header("HUD (TextMeshPro)")]
    public TextMeshProUGUI textoMonedas;
    public TextMeshProUGUI textoVidas;
    public TextMeshProUGUI textoTiempo;
    public TextMeshProUGUI textoAviso;
    public float duracionAviso = 3f;
    // Imagen roja a pantalla completa que destella al recibir daño.
    public Image destelloDanio;

    [Header("Pausa (Esc o P)")]
    public GameObject panelPausa;

    [Header("Panel de fin de partida")]
    public GameObject panelFin;
    public TextMeshProUGUI textoTituloFin;
    public TextMeshProUGUI textoResumenFin;
    // Espera antes de mostrar la derrota, para ver la explosión.
    public float esperaPanelDerrota = 1.5f;

    [Header("Ambiente del escenario 2")]
    public Color colorNiebla2 = new Color(0.35f, 0.12f, 0.06f);
    public float densidadNiebla2 = 0.018f;
    public Color colorLuz2 = new Color(1f, 0.5f, 0.3f);
    public float factorIntensidadLuz2 = 0.55f;
    public float exposicionCielo2 = 0.35f;
    public float duracionTransicion = 2.5f;
    // Cielo HDRI propio del escenario 2 (opcional). Si está, reemplaza al cielo del escenario 1.
    public Material cieloEscenario2;
    public Cubemap reflejoEscenario2;
    public float exposicionNuevoCielo2 = 1f;
    // Luz ambiental (modo Trilight) del escenario 2.
    public Color ambienteCielo2 = new Color(0.6f, 0.3f, 0.22f);
    public Color ambienteEcuador2 = new Color(0.42f, 0.2f, 0.12f);
    public Color ambienteSuelo2 = new Color(0.3f, 0.1f, 0.04f);

    [Header("Sonidos (si quedan vacíos se generan por código)")]
    public AudioClip sonidoMoneda;
    public AudioClip sonidoMonedaEspecial;
    public AudioClip sonidoDanio;
    public AudioClip sonidoBonus;
    public AudioClip sonidoCompuerta;
    public AudioClip sonidoVictoria;
    public AudioClip sonidoDerrota;
    public AudioClip sonidoClick;
    [Range(0f, 1f)] public float volumen = 0.8f;

    private Estado estado;
    private int vidas;
    private float tiempoRestante;
    private int totalEscenario1;
    private int totalEscenario2;
    private int recogidasEscenario1;
    private int recogidasEscenario2;
    private bool compuertaAbierta;
    private bool enEscenario2;
    private float finInvulnerable;

    private Vector3 puntoReaparicion;
    private Quaternion rotacionReaparicion;
    private Checkpoint checkpointActual;
    private Coroutine rutinaAviso;
    private Coroutine rutinaDestello;
    private AudioSource audioFuente;
    private CamaraController camara;
    private float tamanoAvisoBase = 48f;
    private readonly HashSet<Transform> animando = new HashSet<Transform>();

    public bool JuegoActivo => estado == Estado.Jugando;
    public bool PermiteControl => estado == Estado.Jugando;
    public bool Pausado => estado == Estado.Pausa;
    public int MonedasRecogidas => recogidasEscenario1 + recogidasEscenario2;
    public int MonedasTotales => totalEscenario1 + totalEscenario2;

    private void Awake()
    {
        Instancia = this;
        Time.timeScale = 1f;
        PrepararSonidos();
    }

    private void OnDestroy()
    {
        if (Instancia == this)
        {
            Instancia = null;
        }
    }

    private void Start()
    {
        if (jugador == null)
        {
            jugador = FindFirstObjectByType<movimiento>();
        }
        camara = FindFirstObjectByType<CamaraController>();

        estado = Estado.Jugando;
        vidas = vidasIniciales;
        tiempoRestante = tiempoInicial;

        if (jugador != null)
        {
            puntoReaparicion = jugador.transform.position;
            rotacionReaparicion = jugador.transform.rotation;
        }

        ContarMonedas();

        if (panelFin != null) panelFin.SetActive(false);
        if (panelPausa != null) panelPausa.SetActive(false);
        if (destelloDanio != null) destelloDanio.color = new Color(1f, 0f, 0f, 0f);

        if (textoAviso != null)
        {
            tamanoAvisoBase = textoAviso.fontSize;
            textoAviso.text = "";
        }

        // Si no hay monedas en el escenario 1, la compuerta parte abierta.
        if (totalEscenario1 == 0)
        {
            compuertaAbierta = true;
            if (compuerta != null) compuerta.Abrir();
        }

        ActualizarHUD();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (estado == Estado.Jugando) Pausar();
            else if (estado == Estado.Pausa) Continuar();
        }

        if (estado != Estado.Jugando)
        {
            return;
        }

        tiempoRestante = Mathf.Max(0f, tiempoRestante - Time.deltaTime);
        ActualizarTiempo();

        if (tiempoRestante <= 0f)
        {
            Derrota("¡Se acabó el tiempo!");
        }
    }

    // ---------- Monedas ----------

    private void ContarMonedas()
    {
        totalEscenario1 = 0;
        totalEscenario2 = 0;

        foreach (string etiqueta in new[] { "Coleccionable", "Especial" })
        {
            foreach (GameObject moneda in GameObject.FindGameObjectsWithTag(etiqueta))
            {
                if (EsDelEscenario2(moneda.transform))
                {
                    totalEscenario2++;
                }
                else
                {
                    totalEscenario1++;
                }
            }
        }
    }

    private bool EsDelEscenario2(Transform moneda)
    {
        return monedasEscenario2 != null && moneda.IsChildOf(monedasEscenario2);
    }

    public void RecogerMoneda(GameObject moneda)
    {
        if (!JuegoActivo || !moneda.activeSelf)
        {
            return;
        }

        moneda.SetActive(false);
        Sonar(moneda.CompareTag("Especial") ? sonidoMonedaEspecial : sonidoMoneda);

        if (EsDelEscenario2(moneda.transform))
        {
            recogidasEscenario2++;
        }
        else
        {
            recogidasEscenario1++;
        }

        Debug.Log("Moneda recogida: " + moneda.name +
                  " | " + MonedasRecogidas + " / " + MonedasTotales);

        if (!compuertaAbierta && recogidasEscenario1 >= totalEscenario1)
        {
            AbrirCompuerta();
        }

        ActualizarMonedas();
        Animar(textoMonedas, 1.25f);

        if (MonedasRecogidas >= MonedasTotales)
        {
            Victoria();
        }
    }

    private void AbrirCompuerta()
    {
        compuertaAbierta = true;

        if (compuerta != null)
        {
            compuerta.Abrir();
        }

        Sonar(sonidoCompuerta);
        MostrarAviso("¡COMPUERTA ABIERTA!\n<size=60%>Avanza al escenario 2</size>", true);
        Debug.Log("Escenario 1 completado: compuerta abierta.");
    }

    // ---------- Vidas, checkpoints y escenario 2 ----------

    public void ActivarCheckpoint(Checkpoint checkpoint)
    {
        if (estado != Estado.Jugando || checkpoint == checkpointActual)
        {
            return;
        }

        if (checkpointActual != null)
        {
            checkpointActual.Desactivar();
        }

        checkpointActual = checkpoint;
        puntoReaparicion = checkpoint.PuntoReaparicion;
        rotacionReaparicion = checkpoint.RotacionReaparicion;

        if (!string.IsNullOrEmpty(checkpoint.mensaje))
        {
            MostrarAviso(checkpoint.mensaje);
        }

        if (checkpoint.entradaEscenario2)
        {
            EntrarEscenario2();
        }

        Debug.Log("Checkpoint activado: " + checkpoint.name);
    }

    // Cambia la ambientación (luz, niebla y cielo) al entrar al escenario 2.
    public void EntrarEscenario2()
    {
        if (enEscenario2)
        {
            return;
        }

        enEscenario2 = true;
        StartCoroutine(RutinaAmbiente());
        Debug.Log("Entrando al escenario 2: cambia la ambientación.");
    }

    private IEnumerator RutinaAmbiente()
    {
        Light sol = RenderSettings.sun;
        if (sol == null)
        {
            foreach (Light luz in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (luz.type == LightType.Directional)
                {
                    sol = luz;
                    break;
                }
            }
        }

        // Copia del cielo para no modificar el material original del proyecto.
        Material cielo = null;
        float exposicionInicial = 1f;
        Color tinteInicial = Color.white;
        if (RenderSettings.skybox != null)
        {
            cielo = new Material(RenderSettings.skybox);
            RenderSettings.skybox = cielo;
            if (cielo.HasProperty("_Exposure")) exposicionInicial = cielo.GetFloat("_Exposure");
            if (cielo.HasProperty("_SkyTint")) tinteInicial = cielo.GetColor("_SkyTint");
        }

        Color colorLuzInicial = sol != null ? sol.color : Color.white;
        float intensidadInicial = sol != null ? sol.intensity : 1f;
        Color nieblaInicial = RenderSettings.fogColor;
        float densidadInicial = RenderSettings.fog ? RenderSettings.fogDensity : 0f;
        Color ambCielo = RenderSettings.ambientSkyColor;
        Color ambEcuador = RenderSettings.ambientEquatorColor;
        Color ambSuelo = RenderSettings.ambientGroundColor;

        // Con un cielo propio del escenario 2: el cielo actual se oscurece,
        // se cambia y el nuevo aparece (fundido en dos mitades).
        Material nuevoCielo = cieloEscenario2 != null ? new Material(cieloEscenario2) : null;
        bool cieloCambiado = false;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duracionTransicion);
            float k = Mathf.SmoothStep(0f, 1f, t);

            if (sol != null)
            {
                sol.color = Color.Lerp(colorLuzInicial, colorLuz2, k);
                sol.intensity = Mathf.Lerp(intensidadInicial, intensidadInicial * factorIntensidadLuz2, k);
            }

            RenderSettings.fogColor = Color.Lerp(nieblaInicial, colorNiebla2, k);
            RenderSettings.fogDensity = Mathf.Lerp(densidadInicial, densidadNiebla2, k);

            if (RenderSettings.ambientMode == UnityEngine.Rendering.AmbientMode.Trilight)
            {
                RenderSettings.ambientSkyColor = Color.Lerp(ambCielo, ambienteCielo2, k);
                RenderSettings.ambientEquatorColor = Color.Lerp(ambEcuador, ambienteEcuador2, k);
                RenderSettings.ambientGroundColor = Color.Lerp(ambSuelo, ambienteSuelo2, k);
            }

            if (nuevoCielo != null)
            {
                if (!cieloCambiado && t < 0.5f)
                {
                    if (cielo != null && cielo.HasProperty("_Exposure"))
                        cielo.SetFloat("_Exposure", Mathf.Lerp(exposicionInicial, 0.15f, t * 2f));
                }
                else
                {
                    if (!cieloCambiado)
                    {
                        RenderSettings.skybox = nuevoCielo;
                        if (reflejoEscenario2 != null) RenderSettings.customReflectionTexture = reflejoEscenario2;
                        cieloCambiado = true;
                    }
                    if (nuevoCielo.HasProperty("_Exposure"))
                        nuevoCielo.SetFloat("_Exposure", Mathf.Lerp(0.15f, exposicionNuevoCielo2, (t - 0.5f) * 2f));
                }
            }
            else if (cielo != null)
            {
                if (cielo.HasProperty("_Exposure"))
                    cielo.SetFloat("_Exposure", Mathf.Lerp(exposicionInicial, exposicionCielo2, k));
                if (cielo.HasProperty("_SkyTint"))
                    cielo.SetColor("_SkyTint", Color.Lerp(tinteInicial, new Color(0.9f, 0.3f, 0.15f), k));
            }

            yield return null;
        }

        if (nuevoCielo != null && nuevoCielo.HasProperty("_Exposure"))
        {
            nuevoCielo.SetFloat("_Exposure", exposicionNuevoCielo2);
        }
        DynamicGI.UpdateEnvironment();
    }

    // esCaida = true cuando el jugador cayó al vacío o a la lava: aunque esté
    // en período invulnerable, igual se le reubica en el checkpoint.
    public void PerderVida(string motivo, bool esCaida = false)
    {
        if (!JuegoActivo || jugador == null)
        {
            return;
        }

        if (Time.time < finInvulnerable)
        {
            if (esCaida)
            {
                jugador.Reaparecer(puntoReaparicion, rotacionReaparicion);
            }
            return;
        }

        vidas = Mathf.Max(0, vidas - 1);
        ActualizarVidas();
        Animar(textoVidas, 1.4f);
        Sonar(sonidoDanio);
        Destello();
        if (camara != null) camara.Sacudir(0.35f, 0.35f);
        Debug.Log(motivo + " | Vidas restantes: " + vidas);

        if (vidas <= 0)
        {
            Derrota("¡Te quedaste sin vidas!");
            return;
        }

        finInvulnerable = Time.time + tiempoInvulnerable;
        jugador.Reaparecer(puntoReaparicion, rotacionReaparicion);
        jugador.Parpadear(tiempoInvulnerable);
        MostrarAviso(motivo + "  <color=#FF5A5A>-1 vida</color>");
    }

    // ---------- Tiempo ----------

    public void AgregarTiempo(float segundos)
    {
        if (!JuegoActivo)
        {
            return;
        }

        tiempoRestante += segundos;
        ActualizarTiempo();
        Animar(textoTiempo, 1.35f);
        Sonar(sonidoBonus);
        MostrarAviso("<color=#5FE8FF>+" + Mathf.RoundToInt(segundos) + " segundos</color>");
    }

    // ---------- Pausa ----------

    public void Pausar()
    {
        if (estado != Estado.Jugando)
        {
            return;
        }

        estado = Estado.Pausa;
        Time.timeScale = 0f;
        if (panelPausa != null) panelPausa.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Sonar(sonidoClick);
    }

    // Botón "CONTINUAR" del panel de pausa.
    public void Continuar()
    {
        if (estado != Estado.Pausa)
        {
            return;
        }

        estado = Estado.Jugando;
        Time.timeScale = 1f;
        if (panelPausa != null) panelPausa.SetActive(false);
        Sonar(sonidoClick);
    }

    // ---------- Fin de partida ----------

    private void Victoria()
    {
        if (estado != Estado.Jugando)
        {
            return;
        }

        estado = Estado.Fin;

        if (jugador != null)
        {
            jugador.Detener();
            AnimacionPersonaje animacion = jugador.GetComponentInChildren<AnimacionPersonaje>();
            if (animacion != null) animacion.Celebrar();
        }

        Sonar(sonidoVictoria);
        MostrarPanelFin(true, "¡Recolectaste todas las monedas!");
    }

    private void Derrota(string motivo)
    {
        if (estado != Estado.Jugando)
        {
            return;
        }

        estado = Estado.Fin;
        StartCoroutine(RutinaDerrota(motivo));
    }

    private IEnumerator RutinaDerrota(string motivo)
    {
        if (jugador != null)
        {
            jugador.Explotar();
        }
        if (camara != null) camara.Sacudir(0.6f, 0.6f);

        yield return new WaitForSeconds(esperaPanelDerrota);

        Sonar(sonidoDerrota);
        MostrarPanelFin(false, motivo);
    }

    private void MostrarPanelFin(bool victoria, string motivo)
    {
        if (textoAviso != null) textoAviso.text = "";
        if (panelPausa != null) panelPausa.SetActive(false);

        if (panelFin != null)
        {
            panelFin.SetActive(true);
            StartCoroutine(RutinaEscala(panelFin.transform, 0.6f, 1f, 0.25f));
        }

        if (textoTituloFin != null)
        {
            textoTituloFin.text = victoria ? "¡VICTORIA!" : "DERROTA";
            textoTituloFin.color = victoria
                ? new Color(1f, 0.85f, 0.2f)
                : new Color(1f, 0.3f, 0.3f);
        }

        if (textoResumenFin != null)
        {
            textoResumenFin.text =
                motivo + "\n\n" +
                "Monedas recolectadas: <b>" + MonedasRecogidas + " / " + MonedasTotales + "</b>\n" +
                "Escenario 1: " + recogidasEscenario1 + " / " + totalEscenario1 +
                "     Escenario 2: " + recogidasEscenario2 + " / " + totalEscenario2 + "\n" +
                "Vidas restantes: " + vidas + "     Tiempo restante: " + FormatoReloj(tiempoRestante);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Detiene todo el juego de fondo (obstáculos, física, rotaciones).
        Time.timeScale = 0f;

        Debug.Log(victoria ? "VICTORIA" : "DERROTA: " + motivo);
    }

    // Botón "REINICIAR": vuelve a empezar la partida completa.
    public void Reiniciar()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ---------- HUD ----------

    private void ActualizarHUD()
    {
        ActualizarMonedas();
        ActualizarVidas();
        ActualizarTiempo();
    }

    private void ActualizarMonedas()
    {
        if (textoMonedas == null)
        {
            return;
        }

        string texto = "<color=#FFD54A>●</color> Monedas: <b>" + MonedasRecogidas + " / " + MonedasTotales + "</b>";

        if (compuertaAbierta)
        {
            texto += "\n<size=70%><color=#7CFC00>Escenario 2 desbloqueado</color></size>";
        }
        else
        {
            texto += "\n<size=70%>Escenario 1: " + recogidasEscenario1 + " / " +
                     totalEscenario1 + " para abrir la compuerta</size>";
        }

        textoMonedas.text = texto;
    }

    private void ActualizarVidas()
    {
        if (textoVidas == null)
        {
            return;
        }

        string corazones = "";
        for (int i = 0; i < vidasIniciales; i++)
        {
            corazones += i < vidas ? "<color=#FF4D5E>♥</color>" : "<color=#555555>♥</color>";
        }

        textoVidas.text = "Vidas " + corazones;
    }

    private void ActualizarTiempo()
    {
        if (textoTiempo == null)
        {
            return;
        }

        textoTiempo.text = FormatoReloj(tiempoRestante);
        bool advertencia = tiempoRestante <= tiempoAdvertencia;
        textoTiempo.color = advertencia ? new Color(1f, 0.3f, 0.3f) : Color.white;

        // Late cuando queda poco tiempo.
        float escala = advertencia && JuegoActivo
            ? 1f + Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI)) * 0.12f
            : 1f;
        if (!animando.Contains(textoTiempo.transform))
        {
            textoTiempo.transform.localScale = Vector3.one * escala;
        }
    }

    private static string FormatoReloj(float segundos)
    {
        int total = Mathf.CeilToInt(segundos);
        return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
    }

    private void MostrarAviso(string mensaje, bool grande = false)
    {
        if (textoAviso == null)
        {
            return;
        }

        if (rutinaAviso != null)
        {
            StopCoroutine(rutinaAviso);
        }

        rutinaAviso = StartCoroutine(RutinaAviso(mensaje, grande));
    }

    private IEnumerator RutinaAviso(string mensaje, bool grande)
    {
        textoAviso.text = mensaje;
        textoAviso.fontSize = grande ? tamanoAvisoBase * 1.6f : tamanoAvisoBase;
        StartCoroutine(RutinaEscala(textoAviso.transform, 0.7f, 1f, 0.15f));
        yield return new WaitForSeconds(grande ? duracionAviso * 1.3f : duracionAviso);
        textoAviso.text = "";
        textoAviso.fontSize = tamanoAvisoBase;
        rutinaAviso = null;
    }

    // ---------- Efectos del HUD ----------

    // "Salto" de tamaño de un texto del HUD.
    private void Animar(TextMeshProUGUI texto, float escalaMaxima)
    {
        if (texto != null && !animando.Contains(texto.transform))
        {
            StartCoroutine(RutinaPop(texto.transform, escalaMaxima));
        }
    }

    private IEnumerator RutinaPop(Transform objetivo, float escalaMaxima)
    {
        animando.Add(objetivo);
        float duracion = 0.25f;
        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Sin(Mathf.Clamp01(t / duracion) * Mathf.PI);
            objetivo.localScale = Vector3.one * Mathf.Lerp(1f, escalaMaxima, k);
            yield return null;
        }
        objetivo.localScale = Vector3.one;
        animando.Remove(objetivo);
    }

    private IEnumerator RutinaEscala(Transform objetivo, float desde, float hasta, float duracion)
    {
        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / duracion), 3f);
            objetivo.localScale = Vector3.one * Mathf.Lerp(desde, hasta, k);
            yield return null;
        }
        objetivo.localScale = Vector3.one * hasta;
    }

    private void Destello()
    {
        if (destelloDanio == null)
        {
            return;
        }

        if (rutinaDestello != null)
        {
            StopCoroutine(rutinaDestello);
        }
        rutinaDestello = StartCoroutine(RutinaDestello());
    }

    private IEnumerator RutinaDestello()
    {
        float duracion = 0.45f;
        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            destelloDanio.color = new Color(1f, 0f, 0f, Mathf.Lerp(0.45f, 0f, t / duracion));
            yield return null;
        }
        destelloDanio.color = new Color(1f, 0f, 0f, 0f);
        rutinaDestello = null;
    }

    // ---------- Sonido ----------

    private void PrepararSonidos()
    {
        audioFuente = GetComponent<AudioSource>();
        if (audioFuente == null)
        {
            audioFuente = gameObject.AddComponent<AudioSource>();
        }
        audioFuente.playOnAwake = false;
        audioFuente.spatialBlend = 0f; // sonido 2D
        audioFuente.ignoreListenerPause = true;

        if (sonidoMoneda == null) sonidoMoneda = GeneradorSonidos.Moneda();
        if (sonidoMonedaEspecial == null) sonidoMonedaEspecial = GeneradorSonidos.MonedaEspecial();
        if (sonidoDanio == null) sonidoDanio = GeneradorSonidos.Danio();
        if (sonidoBonus == null) sonidoBonus = GeneradorSonidos.Bonus();
        if (sonidoCompuerta == null) sonidoCompuerta = GeneradorSonidos.Compuerta();
        if (sonidoVictoria == null) sonidoVictoria = GeneradorSonidos.Victoria();
        if (sonidoDerrota == null) sonidoDerrota = GeneradorSonidos.Derrota();
        if (sonidoClick == null) sonidoClick = GeneradorSonidos.Click();
    }

    private void Sonar(AudioClip clip)
    {
        if (clip != null && audioFuente != null)
        {
            audioFuente.PlayOneShot(clip, volumen);
        }
    }
}
