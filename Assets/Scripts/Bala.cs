using UnityEngine;

public class Bala : MonoBehaviour
{
    [HideInInspector] public Vector3 direccion = Vector3.right;
    public float velocidad = 7f;
    public float vidaUtil = 6f;

    private Rigidbody rb;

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

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void Start()
    {
        Destroy(gameObject, vidaUtil);
    }

    private void FixedUpdate()
    {
        rb.MovePosition(rb.position + direccion.normalized * velocidad * Time.fixedDeltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        // Al tocar al jugador, la bala desaparece (el daño lo aplica movimiento.cs).
        if (other.GetComponentInParent<movimiento>() != null)
        {
            Destroy(gameObject);
        }
    }
}