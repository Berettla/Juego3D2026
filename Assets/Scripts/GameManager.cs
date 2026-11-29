using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Controla el estado de la partida: menú de inicio, cuenta regresiva, vidas,
// checkpoints, tiempo, monedas de ambos escenarios, HUD, pausa, música, sonidos,
// ambientación y pantallas de victoria/derrota con estrellas y récord.
public class GameManager : MonoBehaviour
{
    public enum Estado { Menu, Cuenta, Jugando, Pausa, Fin }

    public static GameManager Instancia { get; private set; }

    // Al reiniciar se salta el menú y se va directo a la cuenta regresiva.
    private static bool saltarMenu;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarEstaticos()
    {
        saltarMenu = false;
    }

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
    // Compuerta o puente que conecta ambos escenarios.
    public Compuerta compuerta;

    [Header("HUD (TextMeshPro)")]
    public GameObject grupoHUD;
    public TextMeshProUGUI textoMonedas;
    public TextMeshProUGUI textoVidas;
    public TextMeshProUGUI textoTiempo;
    public TextMeshProUGUI textoAviso;
    public TextMeshProUGUI textoCuenta;
    public float duracionAviso = 3f;
    // Imagen roja a pantalla completa que destella al recibir daño.
    public Image destelloDanio;

    [Header("Menú de inicio")]
    public GameObject panelInicio;
    public GameObject panelInstrucciones;
    public TextMeshProUGUI textoRecordInicio;

    [Header("Pausa (Esc o P)")]
    public GameObject panelPausa;

    [Header("Panel de fin de partida")]
    public GameObject panelFin;
    public TextMeshProUGUI textoTituloFin;
    public TextMeshProUGUI textoResumenFin;
    public TextMeshProUGUI textoRecordFin;
    public Image[] estrellas;
    // Estrella extra si terminas con al menos estas vidas / este tiempo restante.
    public int vidasParaEstrella = 2;
    public float segundosParaEstrella = 30f;
    // Espera antes de mostrar la derrota, para ver la explosión.
    public float esperaPanelDerrota = 1.5f;

    [Header("Ambiente del escenario 2")]
    public Color colorNiebla2 = new Color(0.35f, 0.12f, 0.06f);
    public float densidadNiebla2 = 0.018f;
    public Color colorLuz2 = new Color(1f, 0.5f, 0.3f);
    public float factorIntensidadLuz2 = 0.55f;
    public float exposicionCielo2 = 0.35f;
    public float duracionTransicion = 2.5f;

    [Header("Música (si queda vacía se genera por código)")]
    public AudioClip musicaEscenario1;
    public AudioClip musicaEscenario2;
    [Range(0f, 1f)] public float volumenMusica = 0.35f;

    [Header("Sonidos (si quedan vacíos se generan por código)")]
    public AudioClip sonidoMoneda;
    public AudioClip sonidoMonedaEspecial;
    public AudioClip sonidoDanio;
    public AudioClip sonidoBonus;
    public AudioClip sonidoCompuerta;
    public AudioClip sonidoVictoria;
    public AudioClip sonidoDerrota;
    public AudioClip sonidoClick;
    public AudioClip sonidoPitido;
    public AudioClip sonidoPitidoFinal;
    [Range(0f, 1f)] public float volumen = 0.8f;

    private const string ClaveRecord = "MejorTiempo";
    private static readonly Color ColorEstrella = new Color(1f, 0.82f, 0.2f);
    private static readonly Color ColorEstrellaApagada = new Color(0.28f, 0.28f, 0.34f);

    private Estado estado;
    private int vidas;
    private float tiempoRestante;
    private float tiempoJugado;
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
    private Coroutine rutinaMusica;
    private AudioSource audioFuente;
    private AudioSource musicaFuente;
    private CamaraController camara;
    private ParticleSystem chispas;
    private float tamanoAvisoBase = 48f;
    private readonly HashSet<Transform> animando = new HashSet<Transform>();

    public Estado EstadoActual => estado;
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

        vidas = vidasIniciales;
        tiempoRestante = tiempoInicial;

        if (jugador != null)
        {
            puntoReaparicion = jugador.transform.position;
            rotacionReaparicion = jugador.transform.rotation;
        }

        ContarMonedas();
        CrearChispas();

        if (panelFin != null) panelFin.SetActive(false);
        if (panelPausa != null) panelPausa.SetActive(false);
        if (panelInstrucciones != null) panelInstrucciones.SetActive(false);
        if (destelloDanio != null) destelloDanio.color = new Color(1f, 0f, 0f, 0f);
        if (textoCuenta != null) textoCuenta.text = "";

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
        TocarMusica(musicaEscenario1, false);

        if (saltarMenu || panelInicio == null)
        {
            if (panelInicio != null) panelInicio.SetActive(false);
            IniciarCuenta();
        }
        else
        {
            MostrarMenu();
        }
    }

    private void Update()
    {
        bool teclaPausa = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);

        if (teclaPausa)
        {
            if (estado == Estado.Jugando) Pausar();
            else if (estado == Estado.Pausa) Continuar();
            else if (estado == Estado.Menu && panelInstrucciones != null && panelInstrucciones.activeSelf)
                OcultarInstrucciones();
        }

        if (estado != Estado.Jugando)
        {
            return;
        }

        tiempoJugado += Time.deltaTime;
        tiempoRestante = Mathf.Max(0f, tiempoRestante - Time.deltaTime);
        ActualizarTiempo();

        if (tiempoRestante <= 0f)
        {
            Derrota("¡Se acabó el tiempo!");
        }
    }

    // ---------- Menú de inicio y cuenta regresiva ----------

    private void MostrarMenu()
    {
        estado = Estado.Menu;
        if (panelInicio != null) panelInicio.SetActive(true);
        if (grupoHUD != null) grupoHUD.SetActive(false);

        if (textoRecordInicio != null)
        {
            textoRecordInicio.text = PlayerPrefs.HasKey(ClaveRecord)
                ? "Mejor tiempo: " + FormatoReloj(PlayerPrefs.GetFloat(ClaveRecord))
                : "Mejor tiempo: --:--";
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Botón "JUGAR".
    public void Jugar()
    {
        if (estado != Estado.Menu)
        {
            return;
        }

        Sonar(sonidoClick);
        if (panelInicio != null) panelInicio.SetActive(false);
        if (panelInstrucciones != null) panelInstrucciones.SetActive(false);
        IniciarCuenta();
    }

    // Botón "INSTRUCCIONES".
    public void MostrarInstrucciones()
    {
        Sonar(sonidoClick);
        if (panelInstrucciones != null) panelInstrucciones.SetActive(true);
    }

    // Botón "VOLVER" del panel de instrucciones.
    public void OcultarInstrucciones()
    {
        Sonar(sonidoClick);
        if (panelInstrucciones != null) panelInstrucciones.SetActive(false);
    }

    // Botón "SALIR".
    public void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void IniciarCuenta()
    {
        estado = Estado.Cuenta;
        if (grupoHUD != null) grupoHUD.SetActive(true);
        StartCoroutine(RutinaCuenta());
    }

    private IEnumerator RutinaCuenta()
    {
        if (textoCuenta == null)
        {
            estado = Estado.Jugando;
            yield break;
        }

        for (int i = 3; i >= 1; i--)
        {
            textoCuenta.text = i.ToString();
            textoCuenta.color = Color.white;
            Sonar(sonidoPitido);
            StartCoroutine(RutinaEscala(textoCuenta.transform, 1.8f, 1f, 0.3f));
            yield return new WaitForSeconds(0.8f);
        }

        textoCuenta.text = "¡YA!";
        textoCuenta.color = new Color(0.5f, 1f, 0.4f);
        Sonar(sonidoPitidoFinal);
        StartCoroutine(RutinaEscala(textoCuenta.transform, 1.8f, 1f, 0.3f));

        estado = Estado.Jugando;
        Debug.Log("¡Partida iniciada!");

        yield return new WaitForSeconds(0.7f);
        if (textoCuenta.text == "¡YA!")
        {
            textoCuenta.text = "";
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

        bool especial = moneda.CompareTag("Especial");
        moneda.SetActive(false);
        Sonar(especial ? sonidoMonedaEspecial : sonidoMoneda);
        EmitirChispas(moneda.transform.position,
            especial ? new Color(1f, 0.35f, 0.3f) : new Color(1f, 0.85f, 0.25f), especial ? 45 : 25);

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
            EfectoCompuerta(compuerta.transform.position);
            compuerta.Abrir();
        }

        Sonar(sonidoCompuerta);
        MostrarAviso("¡COMPUERTA ABIERTA!\n<size=60%>Avanza al escenario 2</size>", true);
        Debug.Log("Escenario 1 completado: compuerta abierta.");
    }

    // Reutiliza el sistema de partículas de la explosión del jugador,
    // teñido de morado, para destacar la apertura de la compuerta.
    private void EfectoCompuerta(Vector3 posicion)
    {
        if (jugador == null || jugador.explosion == null)
        {
            return;
        }

        ParticleSystem efecto = Instantiate(jugador.explosion, posicion, jugador.explosion.transform.rotation);
        ParticleSystem.MainModule main = efecto.main;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.7f, 0.4f, 1f), new Color(1f, 0.9f, 1f));
        efecto.Play(true);
        Destroy(efecto.gameObject, 5f);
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

    // Cambia la ambientación y la música al entrar al Volcán.
    public void EntrarEscenario2()
    {
        if (enEscenario2)
        {
            return;
        }

        enEscenario2 = true;
        TocarMusica(musicaEscenario2, true);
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

            if (cielo != null)
            {
                if (cielo.HasProperty("_Exposure"))
                    cielo.SetFloat("_Exposure", Mathf.Lerp(exposicionInicial, exposicionCielo2, k));
                if (cielo.HasProperty("_SkyTint"))
                    cielo.SetColor("_SkyTint", Color.Lerp(tinteInicial, new Color(0.9f, 0.3f, 0.15f), k));
            }

            yield return null;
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
        if (musicaFuente != null) musicaFuente.Pause();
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
        if (musicaFuente != null) musicaFuente.UnPause();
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
        }

        DetenerMusica();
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
        DetenerMusica();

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
                "Vidas restantes: " + vidas + "     Tiempo restante: " + FormatoReloj(tiempoRestante) + "\n" +
                "Tiempo de juego: " + FormatoReloj(tiempoJugado);
        }

        // Récord (menor tiempo de juego en una victoria).
        bool hayRecord = PlayerPrefs.HasKey(ClaveRecord);
        float record = hayRecord ? PlayerPrefs.GetFloat(ClaveRecord) : 0f;
        if (victoria && (!hayRecord || tiempoJugado < record))
        {
            PlayerPrefs.SetFloat(ClaveRecord, tiempoJugado);
            PlayerPrefs.Save();
            if (textoRecordFin != null)
                textoRecordFin.text = "<color=#7CFC00>¡NUEVO RÉCORD!</color>  " + FormatoReloj(tiempoJugado);
        }
        else if (textoRecordFin != null)
        {
            textoRecordFin.text = hayRecord ? "Mejor tiempo: " + FormatoReloj(record) : "";
        }

        // Estrellas (solo en victoria).
        if (estrellas != null && estrellas.Length > 0 && estrellas[0] != null)
        {
            estrellas[0].transform.parent.gameObject.SetActive(victoria);
            if (victoria)
            {
                int ganadas = 1;
                if (vidas >= vidasParaEstrella) ganadas++;
                if (tiempoRestante >= segundosParaEstrella) ganadas++;
                StartCoroutine(RutinaEstrellas(ganadas));
            }
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Detiene todo el juego de fondo (obstáculos, física, rotaciones).
        Time.timeScale = 0f;

        Debug.Log(victoria ? "VICTORIA" : "DERROTA: " + motivo);
    }

    private IEnumerator RutinaEstrellas(int ganadas)
    {
        foreach (Image estrella in estrellas)
        {
            if (estrella != null) estrella.color = ColorEstrellaApagada;
        }

        for (int i = 0; i < estrellas.Length && i < ganadas; i++)
        {
            yield return new WaitForSecondsRealtime(0.35f);
            if (estrellas[i] == null) continue;
            estrellas[i].color = ColorEstrella;
            Sonar(sonidoMonedaEspecial);
            StartCoroutine(RutinaPop(estrellas[i].transform, 1.5f));
        }
    }

    // Botón "REINICIAR": vuelve a empezar directo en la cuenta regresiva.
    public void Reiniciar()
    {
        saltarMenu = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Botón "MENÚ": vuelve a la pantalla de inicio.
    public void IrAlMenu()
    {
        saltarMenu = false;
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

    // ---------- Efectos visuales ----------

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

    // Sistema de chispas para las monedas (usa el material de la explosión).
    private void CrearChispas()
    {
        if (jugador == null || jugador.explosion == null)
        {
            return;
        }

        ParticleSystemRenderer renderExplosion = jugador.explosion.GetComponent<ParticleSystemRenderer>();
        if (renderExplosion == null || renderExplosion.sharedMaterial == null)
        {
            return;
        }

        GameObject obj = new GameObject("ChispasMonedas");
        chispas = obj.AddComponent<ParticleSystem>();
        chispas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = chispas.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        main.gravityModifier = 0.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 400;

        ParticleSystem.EmissionModule emision = chispas.emission;
        emision.enabled = false;

        ParticleSystem.ShapeModule forma = chispas.shape;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 0.3f;

        ParticleSystem.ColorOverLifetimeModule color = chispas.colorOverLifetime;
        color.enabled = true;
        Gradient degradado = new Gradient();
        degradado.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = degradado;

        ParticleSystemRenderer render = obj.GetComponent<ParticleSystemRenderer>();
        render.sharedMaterial = renderExplosion.sharedMaterial;
    }

    private void EmitirChispas(Vector3 posicion, Color color, int cantidad)
    {
        if (chispas == null)
        {
            return;
        }

        ParticleSystem.EmitParams parametros = new ParticleSystem.EmitParams
        {
            position = posicion,
            applyShapeToPosition = true,
            startColor = color
        };
        chispas.Emit(parametros, cantidad);
    }

    // ---------- Música ----------

    private void TocarMusica(AudioClip clip, bool conFundido)
    {
        if (musicaFuente == null || clip == null)
        {
            return;
        }

        if (rutinaMusica != null)
        {
            StopCoroutine(rutinaMusica);
        }

        if (!conFundido || !musicaFuente.isPlaying)
        {
            musicaFuente.clip = clip;
            musicaFuente.volume = volumenMusica;
            musicaFuente.Play();
            return;
        }

        rutinaMusica = StartCoroutine(RutinaCambioMusica(clip));
    }

    private IEnumerator RutinaCambioMusica(AudioClip clip)
    {
        float inicio = musicaFuente.volume;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.8f)
        {
            musicaFuente.volume = Mathf.Lerp(inicio, 0f, t);
            yield return null;
        }

        musicaFuente.clip = clip;
        musicaFuente.Play();

        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.8f)
        {
            musicaFuente.volume = Mathf.Lerp(0f, volumenMusica, t);
            yield return null;
        }
        musicaFuente.volume = volumenMusica;
        rutinaMusica = null;
    }

    private void DetenerMusica()
    {
        if (rutinaMusica != null)
        {
            StopCoroutine(rutinaMusica);
            rutinaMusica = null;
        }
        if (musicaFuente != null)
        {
            musicaFuente.Stop();
        }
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

        musicaFuente = gameObject.AddComponent<AudioSource>();
        musicaFuente.playOnAwake = false;
        musicaFuente.loop = true;
        musicaFuente.spatialBlend = 0f;
        musicaFuente.volume = volumenMusica;

        if (musicaEscenario1 == null) musicaEscenario1 = GeneradorSonidos.MusicaEscenario1();
        if (musicaEscenario2 == null) musicaEscenario2 = GeneradorSonidos.MusicaEscenario2();
        if (sonidoMoneda == null) sonidoMoneda = GeneradorSonidos.Moneda();
        if (sonidoMonedaEspecial == null) sonidoMonedaEspecial = GeneradorSonidos.MonedaEspecial();
        if (sonidoDanio == null) sonidoDanio = GeneradorSonidos.Danio();
        if (sonidoBonus == null) sonidoBonus = GeneradorSonidos.Bonus();
        if (sonidoCompuerta == null) sonidoCompuerta = GeneradorSonidos.Compuerta();
        if (sonidoVictoria == null) sonidoVictoria = GeneradorSonidos.Victoria();
        if (sonidoDerrota == null) sonidoDerrota = GeneradorSonidos.Derrota();
        if (sonidoClick == null) sonidoClick = GeneradorSonidos.Click();
        if (sonidoPitido == null) sonidoPitido = GeneradorSonidos.Pitido();
        if (sonidoPitidoFinal == null) sonidoPitidoFinal = GeneradorSonidos.PitidoFinal();
    }

    private void Sonar(AudioClip clip)
    {
        if (clip != null && audioFuente != null)
        {
            audioFuente.PlayOneShot(clip, volumen);
        }
    }

    // Para el sonido de los botones (OnClick).
    public void SonarClick()
    {
        Sonar(sonidoClick);
    }
}
