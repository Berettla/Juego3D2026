using System.Collections;
using UnityEngine;

// Control del jugador: movimiento, salto, caída al vacío, recolección y daño.
// El estado de la partida lo maneja GameManager.
//
// Dos modos:
// - Pelota (modoPersonaje = false): la esfera rueda con fuerzas e inercia (versión original).
// - Personaje (modoPersonaje = true): la esfera física no rueda y se ve un humanoide encima
//   (hijo "Personaje"); acelera y frena como un personaje y resbala en superficies sin fricción.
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

    [Header("Modo personaje (humanoide)")]
    public bool modoPersonaje = false;
    public float velocidadMaxima = 7f;
    public float aceleracionSuelo = 45f;
    public float aceleracionAire = 18f;
    // En superficies sin fricción (pista de hielo) el personaje resbala.
    public float aceleracionHielo = 5f;
    // Caída un poco más rápida que la subida: el salto se siente más firme.
    public float multiplicadorCaida = 1.5f;

    private bool controlActivo = true;
    private bool enHielo;
    private Renderer[] visuales;
    private Vector3 posicionInicial;
    private Quaternion rotacionInicial;

    public bool EnSuelo => enSuelo;
    public bool EnHielo => enHielo;
    public bool ControlActivo => controlActivo;
    public Vector3 Velocidad => rb != null ? rb.linearVelocity : Vector3.zero;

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

        Transform personaje = transform.Find("Personaje");
        if (modoPersonaje && personaje != null)
        {
            PrepararModoPersonaje();
        }
        else
        {
            modoPersonaje = false;
            if (personaje != null) personaje.gameObject.SetActive(false);
            MeshRenderer esfera = GetComponent<MeshRenderer>();
            if (esfera != null) esfera.enabled = true;
        }

        // Partes visibles del jugador (para el parpadeo de invulnerabilidad).
        visuales = System.Array.FindAll(GetComponentsInChildren<Renderer>(), r => r.enabled);
    }

    private void PrepararModoPersonaje()
    {
        // La esfera sigue siendo el cuerpo físico, pero no rueda ni se ve.
        rb.freezeRotation = true;
        rb.rotation = Quaternion.identity;
        rotacionInicial = Quaternion.identity;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        MeshRenderer esfera = GetComponent<MeshRenderer>();
        if (esfera != null) esfera.enabled = false;

        // Sin fricción: no se pega a las paredes; el frenado lo controla el script.
        Collider cuerpo = GetComponent<Collider>();
        if (cuerpo != null)
        {
            cuerpo.material = new PhysicsMaterial("SinFriccion")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounciness = 0f,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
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
            out RaycastHit suelo,
            distanciaSuelo,
            ~0,
            QueryTriggerInteraction.Ignore
        );
        enHielo = enSuelo && suelo.collider.sharedMaterial != null &&
                  suelo.collider.sharedMaterial.dynamicFriction < 0.05f;

        float movimientoH = Input.GetAxis("Horizontal");
        float movimientoV = Input.GetAxis("Vertical");
        Vector3 dirMovimiento = new Vector3(movimientoH, 0f, movimientoV);

        if (modoPersonaje)
        {
            MoverPersonaje(dirMovimiento);
        }
        else
        {
            rb.AddForce(dirMovimiento * velocidad);
        }

        if (saltoSolicitado && enSuelo)
        {
            rb.AddForce(Vector3.up * fuerzaSalto, ForceMode.Impulse);
        }

        saltoSolicitado = false;
    }

    // Movimiento por velocidad: acelera hacia la velocidad deseada y frena al soltar.
    private void MoverPersonaje(Vector3 direccion)
    {
        if (direccion.sqrMagnitude > 1f)
        {
            direccion.Normalize();
        }

        Vector3 deseada = direccion * velocidadMaxima;
        Vector3 actual = rb.linearVelocity;
        Vector3 horizontal = new Vector3(actual.x, 0f, actual.z);

        float aceleracion = !enSuelo ? aceleracionAire : (enHielo ? aceleracionHielo : aceleracionSuelo);
        Vector3 nueva = Vector3.MoveTowards(horizontal, deseada, aceleracion * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector3(nueva.x, actual.y, nueva.z);

        if (!enSuelo && actual.y < 0f)
        {
            rb.AddForce(Physics.gravity * (multiplicadorCaida - 1f), ForceMode.Acceleration);
        }
    }

    // Reubica al jugador sin conservar el impulso previo.
    public void Reaparecer(Vector3 posicion, Quaternion rotacion)
    {
        if (modoPersonaje)
        {
            rotacion = Quaternion.identity;
        }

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

    // Hace parpadear al jugador mientras es invulnerable.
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
        float fin = Time.time + duracion;
        bool visible = true;

        while (Time.time < fin && controlActivo)
        {
            visible = !visible;
            foreach (Renderer r in visuales)
            {
                if (r != null) r.enabled = visible;
            }
            yield return new WaitForSeconds(0.08f);
        }

        if (controlActivo)
        {
            foreach (Renderer r in visuales)
            {
                if (r != null) r.enabled = true;
            }
        }
        rutinaParpadeo = null;
    }

    // Oculta al jugador y reproduce la explosión (derrota).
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
