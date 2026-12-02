using UnityEngine;

// Obstáculo dinámico que patrulla de forma continua.
// Modo 1: si se asignan 2 o más "puntos", recorre esos Transforms en orden (ida y vuelta).
// Modo 2: si no hay puntos, va y vuelve entre su posición inicial y
//         posición inicial + "desplazamiento".
// Usa un Rigidbody cinemático para empujar al jugador de forma estable.
public class ObstaculoPatrulla : MonoBehaviour
{
    public Transform[] puntos;
    public Vector3 desplazamiento = new Vector3(6f, 0f, 0f);
    public float velocidad = 3f;
    // Pausa en cada extremo.
    public float espera = 0.3f;

    private Rigidbody rb;
    private Vector3[] ruta;
    private int indiceDestino = 1;
    private int sentido = 1;
    private float tiempoEspera;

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
        if (puntos != null && puntos.Length >= 2)
        {
            ruta = new Vector3[puntos.Length];
            for (int i = 0; i < puntos.Length; i++)
            {
                ruta[i] = puntos[i].position;
            }
            rb.position = ruta[0];
            transform.position = ruta[0];
        }
        else
        {
            ruta = new[] { transform.position, transform.position + desplazamiento };
        }
    }

    private void FixedUpdate()
    {
        if (tiempoEspera > 0f)
        {
            tiempoEspera -= Time.fixedDeltaTime;
            return;
        }

        Vector3 destino = ruta[indiceDestino];
        Vector3 nueva = Vector3.MoveTowards(rb.position, destino, velocidad * Time.fixedDeltaTime);
        rb.MovePosition(nueva);

        if ((nueva - destino).sqrMagnitude < 0.0001f)
        {
            if (indiceDestino + sentido >= ruta.Length || indiceDestino + sentido < 0)
            {
                sentido = -sentido;
            }
            indiceDestino += sentido;
            tiempoEspera = espera;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        if (puntos != null && puntos.Length >= 2)
        {
            for (int i = 0; i < puntos.Length - 1; i++)
            {
                if (puntos[i] != null && puntos[i + 1] != null)
                {
                    Gizmos.DrawLine(puntos[i].position, puntos[i + 1].position);
                }
            }
        }
        else if (!Application.isPlaying)
        {
            Gizmos.DrawLine(transform.position, transform.position + desplazamiento);
            Gizmos.DrawWireCube(transform.position + desplazamiento, transform.lossyScale);
        }
    }
}
