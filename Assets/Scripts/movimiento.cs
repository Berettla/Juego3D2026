using System.Collections;
using UnityEngine;

// Control del jugador (esfera): movimiento, salto, caída al vacío,
// recolección y daño. El estado de la partida lo maneja GameManager.
public class movimiento : MonoBehaviour
{
    private Rigidbody rb;
    public float velocidad = 10f;

    // Salto.
    public float fuerzaSalto = 5f;
    public float distanciaSuelo = 0.65f;
    private bool enSuelo;
    private bool saltoSolicitado;

    // Caída al vacío.
    public float limiteCaida = -5f;

    // Explosión al perder la partida.
    public ParticleSystem explosion;

    private bool controlActivo = true;
    private Vector3 posicionInicial;
    private Quaternion rotacionInicial;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        posicionInicial = rb.position;
        rotacionInicial = rb.rotation;

        if (explosion != null)
        {
            explosion.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (GameManager.Instancia == null)
        {
            Debug.LogError("No hay GameManager en la escena: monedas, vidas y tiempo no funcionarán. " +
                           "Sal de Play y usa el menú Juego > 5. Crear GameManager y HUD.");
        }

    }

    // El jugador solo se mueve durante la partida (no en el menú, la cuenta regresiva ni la pausa).
    private bool PuedeMoverse()
    {
        return controlActivo && (GameManager.Instancia == null || GameManager.Instancia.PermiteControl);
    }

    void Update()
    {
        if (!PuedeMoverse())
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            saltoSolicitado = true;
        }
    }

    private void FixedUpdate()
    {
        if (!PuedeMoverse())
        {
            return;
        }

        if (rb.position.y < limiteCaida)
        {
            if (GameManager.Instancia != null)
            {
                GameManager.Instancia.PerderVida("Caíste al vacío", true);
            }
            else
            {
                Reaparecer(posicionInicial, rotacionInicial);
            }
            return;
        }

        enSuelo = Physics.Raycast(
            transform.position,
            Vector3.down,
            distanciaSuelo,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        float movimientoH = Input.GetAxis("Horizontal");
        float movimientoV = Input.GetAxis("Vertical");

        Vector3 dirMovimiento = new Vector3(movimientoH, 0f, movimientoV);
        rb.AddForce(dirMovimiento * velocidad);

        if (saltoSolicitado && enSuelo)
        {
            rb.AddForce(Vector3.up * fuerzaSalto, ForceMode.Impulse);
        }

        saltoSolicitado = false;
    }

    // Reubica al jugador sin conservar el impulso previo.
    public void Reaparecer(Vector3 posicion, Quaternion rotacion)
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.position = posicion;
        rb.rotation = rotacion;
        transform.SetPositionAndRotation(posicion, rotacion);

        saltoSolicitado = false;
        enSuelo = false;
    }

    // Detiene al jugador y bloquea el control (fin de partida).
    public void Detener()
    {
        controlActivo = false;
        saltoSolicitado = false;

        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }
    }

    // Hace parpadear la esfera mientras es invulnerable.
    public void Parpadear(float duracion)
    {
        if (rutinaParpadeo != null)
        {
            StopCoroutine(rutinaParpadeo);
        }
        rutinaParpadeo = StartCoroutine(RutinaParpadeo(duracion));
    }

    private Coroutine rutinaParpadeo;

    private IEnumerator RutinaParpadeo(float duracion)
    {
        Renderer[] visuales = GetComponentsInChildren<Renderer>();
        float fin = Time.time + duracion;
        bool visible = true;

        while (Time.time < fin && controlActivo)
        {
            visible = !visible;
            foreach (Renderer r in visuales)
            {
                r.enabled = visible;
            }
            yield return new WaitForSeconds(0.08f);
        }

        if (controlActivo)
        {
            foreach (Renderer r in visuales)
            {
                r.enabled = true;
            }
        }
        rutinaParpadeo = null;
    }

    // Oculta la esfera y reproduce la explosión (derrota).
    public void Explotar()
    {
        if (rutinaParpadeo != null)
        {
            StopCoroutine(rutinaParpadeo);
            rutinaParpadeo = null;
        }

        Detener();

        foreach (Renderer visual in GetComponentsInChildren<Renderer>())
        {
            visual.enabled = false;
        }

        foreach (Collider colision in GetComponentsInChildren<Collider>())
        {
            colision.enabled = false;
        }

        if (explosion != null)
        {
            explosion.transform.position = transform.position;
            explosion.Play();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!controlActivo || GameManager.Instancia == null)
        {
            return;
        }

        if (other.CompareTag("Coleccionable") || other.CompareTag("Especial"))
        {
            GameManager.Instancia.RecogerMoneda(other.gameObject);
        }
        else
        {
            Peligro peligro = other.GetComponentInParent<Peligro>();
            if (peligro != null)
            {
                GameManager.Instancia.PerderVida("¡Tocaste un peligro!", peligro.esLava);
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!controlActivo || GameManager.Instancia == null)
        {
            return;
        }

        Peligro peligro = collision.collider.GetComponentInParent<Peligro>();
        if (peligro != null)
        {
            string motivo = peligro.esLava ? "¡Caíste en la lava!" : "¡Chocaste con un obstáculo!";
            GameManager.Instancia.PerderVida(motivo, peligro.esLava);
        }
    }
}
