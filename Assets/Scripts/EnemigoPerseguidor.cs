using UnityEngine;

public class EnemigoPerseguidor : MonoBehaviour
{
    public float velocidad = 3.5f;
    public float radioDeteccion = 7f;
    
    public float radioZona = 3.5f;
  
    public float alturaMaxima = 2.5f;
  
    public float pausaTrasGolpe = 2.5f;

    [Header("Salto real (slime)")]
    public bool saltaAlMoverse = false;
    public float alturaSalto = 1f;
    public float duracionSalto = 0.7f;
    public float pausaAterrizaje = 0.25f;

    private Rigidbody rb;
    private Transform jugador;
    private Vector3 origen;
    private float pausa;
    private bool enAire;
    private float tiempoSalto;
    private float esperaSalto;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }

        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Start()
    {
        origen = transform.position;

        movimiento m = FindFirstObjectByType<movimiento>();
        if (m != null)
        {
            jugador = m.transform;
        }
    }

    private void FixedUpdate()
    {
        if (jugador == null)
        {
            return;
        }


        if (GameManager.Instancia != null && !GameManager.Instancia.PermiteControl)
        {
            return;
        }

        Vector3 objetivo = origen;

        if (pausa > 0f)
        {
            pausa -= Time.fixedDeltaTime;
        }
        else
        {
            Vector3 deOrigen = jugador.position - origen;
            float desnivel = Mathf.Abs(deOrigen.y);
            deOrigen.y = 0f;

            Vector3 aJugador = jugador.position - rb.position;
            aJugador.y = 0f;

            bool persigue = desnivel < alturaMaxima
                            && deOrigen.magnitude <= radioZona + 1f
                            && aJugador.magnitude <= radioDeteccion;

            if (persigue)
            {
                objetivo = origen + Vector3.ClampMagnitude(deOrigen, radioZona);
            }
        }

        Vector3 posicionPlana = new Vector3(rb.position.x, origen.y, rb.position.z);
        Vector3 faltante = objetivo - posicionPlana;
        faltante.y = 0f;
        bool hayQueMoverse = faltante.magnitude > 0.05f;

        float alturaActual = 0f;
        float factorVelocidad = 1f;

        if (saltaAlMoverse)
        {
            if (enAire)
            {
                tiempoSalto += Time.fixedDeltaTime;
                float p = Mathf.Clamp01(tiempoSalto / duracionSalto);
                alturaActual = 4f * alturaSalto * p * (1f - p);

                if (p >= 1f)
                {
                    enAire = false;
                    esperaSalto = pausaAterrizaje;
                }
            }
            else
            {
                factorVelocidad = 0f;
                esperaSalto -= Time.fixedDeltaTime;

                if (esperaSalto <= 0f && hayQueMoverse)
                {
                    enAire = true;
                    tiempoSalto = 0f;
                }
            }
        }

        Vector3 nueva = Vector3.MoveTowards(posicionPlana, objetivo, velocidad * factorVelocidad * Time.fixedDeltaTime);
        nueva.y = origen.y + alturaActual;
        rb.MovePosition(nueva);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.GetComponentInParent<movimiento>() != null)
        {
            pausa = pausaTrasGolpe;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 centro = Application.isPlaying ? origen : transform.position;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(centro, radioZona);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radioDeteccion);
    }
}