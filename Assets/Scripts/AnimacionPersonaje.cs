using UnityEngine;

// Animación por código del personaje humanoide (sin Animator ni clips).
// Lee la velocidad y el estado del jugador (movimiento) y mueve las piezas:
// - Gira el cuerpo hacia donde camina.
// - Balancea brazos y piernas según la rapidez, con rebote del torso.
// - Respira cuando está quieto.
// - En el aire sube los brazos y recoge las piernas.
// - Se aplasta un poco al aterrizar y celebra al ganar.
public class AnimacionPersonaje : MonoBehaviour
{
    public movimiento jugador;

    [Header("Piezas (las asigna el menú Juego > 7)")]
    public Transform cuerpo;        // agrupa todo lo que rebota y se inclina
    public Transform torso;
    public Transform cabeza;
    public Transform brazoIzquierdo;
    public Transform brazoDerecho;
    public Transform piernaIzquierda;
    public Transform piernaDerecha;

    [Header("Ajustes")]
    public float velocidadGiro = 12f;
    public float pasosPorMetro = 1.6f;
    public float anguloMaximoPierna = 40f;
    public float anguloMaximoBrazo = 35f;
    public float rebote = 0.06f;

    private float fase;
    private float suavizadoRapidez;
    private bool estabaEnSuelo = true;
    private float velocidadVerticalAnterior;
    private float aplastamiento;
    private bool celebrando;
    private float tiempoCelebracion;
    private Vector3 posicionCuerpoBase;
    private Vector3 escalaBase;

    private void Start()
    {
        if (jugador == null) jugador = GetComponentInParent<movimiento>();
        escalaBase = transform.localScale;
        if (cuerpo != null) posicionCuerpoBase = cuerpo.localPosition;
    }

    // Lo llama el GameManager al ganar (funciona aunque el juego esté detenido).
    public void Celebrar()
    {
        celebrando = true;
        tiempoCelebracion = 0f;
    }

    private void LateUpdate()
    {
        if (jugador == null)
        {
            return;
        }

        if (celebrando)
        {
            AnimarCelebracion();
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            return; // juego en pausa
        }

        Vector3 velocidad = jugador.Velocidad;
        Vector3 horizontal = new Vector3(velocidad.x, 0f, velocidad.z);
        float rapidez = horizontal.magnitude;
        suavizadoRapidez = Mathf.Lerp(suavizadoRapidez, rapidez, dt * 10f);
        bool enSuelo = jugador.EnSuelo;

        // Girar hacia la dirección de movimiento (no en el hielo si solo resbala sin control).
        if (rapidez > 0.4f)
        {
            Quaternion objetivo = Quaternion.LookRotation(horizontal.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, objetivo, dt * velocidadGiro);
        }

        // Aterrizaje: aplastamiento breve proporcional a la caída.
        if (enSuelo && !estabaEnSuelo && velocidadVerticalAnterior < -3f)
        {
            aplastamiento = Mathf.Clamp01(-velocidadVerticalAnterior / 14f) * 0.25f;
        }
        aplastamiento = Mathf.MoveTowards(aplastamiento, 0f, dt * 1.2f);
        estabaEnSuelo = enSuelo;
        velocidadVerticalAnterior = velocidad.y;

        float intensidad = Mathf.Clamp01(suavizadoRapidez / 6f);
        float piernas, brazos, brazosArriba = 0f, alturaRebote = 0f, inclinacion;

        if (enSuelo)
        {
            fase += rapidez * pasosPorMetro * dt * Mathf.PI;
            float onda = Mathf.Sin(fase);
            piernas = onda * anguloMaximoPierna * intensidad;
            brazos = -onda * anguloMaximoBrazo * intensidad;
            alturaRebote = Mathf.Abs(Mathf.Cos(fase)) * rebote * intensidad;
            inclinacion = intensidad * 10f;
        }
        else
        {
            // En el aire: brazos arriba al subir, piernas recogidas.
            float subida = Mathf.Clamp(velocidad.y / 6f, -1f, 1f);
            piernas = 25f;
            brazos = 0f;
            brazosArriba = Mathf.Lerp(60f, 150f, (subida + 1f) * 0.5f);
            inclinacion = 5f;
        }

        // Respiración en reposo.
        float respiracion = Mathf.Sin(Time.time * 2.2f) * 0.015f * (1f - intensidad);

        RotarX(piernaIzquierda, piernas, dt);
        RotarX(piernaDerecha, enSuelo ? -piernas : -piernas * 0.4f, dt);
        RotarX(brazoIzquierdo, enSuelo ? brazos : -brazosArriba, dt, enSuelo ? 0f : -12f);
        RotarX(brazoDerecho, enSuelo ? -brazos : -brazosArriba, dt, enSuelo ? 0f : 12f);

        if (cuerpo != null)
        {
            cuerpo.localPosition = posicionCuerpoBase + Vector3.up * (alturaRebote - aplastamiento * 0.3f);
            cuerpo.localRotation = Quaternion.Slerp(cuerpo.localRotation, Quaternion.Euler(inclinacion, 0f, 0f), dt * 8f);
        }

        if (torso != null)
        {
            torso.localScale = new Vector3(1f, 1f + respiracion, 1f);
        }

        transform.localScale = new Vector3(
            escalaBase.x * (1f + aplastamiento * 0.5f),
            escalaBase.y * (1f - aplastamiento),
            escalaBase.z * (1f + aplastamiento * 0.5f));
    }

    // Saltitos con los brazos arriba (usa tiempo real porque el juego se detiene al ganar).
    private void AnimarCelebracion()
    {
        tiempoCelebracion += Time.unscaledDeltaTime;
        float salto = Mathf.Abs(Mathf.Sin(tiempoCelebracion * 6f));

        if (cuerpo != null)
        {
            cuerpo.localPosition = posicionCuerpoBase + Vector3.up * salto * 0.25f;
            cuerpo.localRotation = Quaternion.identity;
        }

        float saludo = Mathf.Sin(tiempoCelebracion * 12f) * 15f;
        Fijar(brazoIzquierdo, -160f + saludo, -15f);
        Fijar(brazoDerecho, -160f - saludo, 15f);
        Fijar(piernaIzquierda, salto * 15f, 0f);
        Fijar(piernaDerecha, -salto * 15f, 0f);
        transform.localScale = escalaBase;
    }

    private static void RotarX(Transform pieza, float angulo, float dt, float abertura = 0f)
    {
        if (pieza == null) return;
        Quaternion objetivo = Quaternion.Euler(angulo, 0f, abertura);
        pieza.localRotation = Quaternion.Slerp(pieza.localRotation, objetivo, dt * 15f);
    }

    private static void Fijar(Transform pieza, float angulo, float abertura)
    {
        if (pieza == null) return;
        pieza.localRotation = Quaternion.Euler(angulo, 0f, abertura);
    }
}
