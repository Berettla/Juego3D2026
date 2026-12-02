using UnityEngine;

// Moneda que gira sobre su eje vertical (muestra cara y canto) y flota subiendo y bajando.
public class MonedaAnimada : MonoBehaviour
{
    public float velocidadGiro = 140f;
    public float alturaFlote = 0.12f;
    public float frecuencia = 2f;

    private float fase;
    private Vector3 ultimoDesplazamiento;

    private void Start()
    {
        // Cada moneda en un momento distinto del ciclo, para que no floten sincronizadas.
        fase = (transform.position.x * 0.37f + transform.position.z * 0.61f) % (Mathf.PI * 2f);
        transform.Rotate(0f, fase * Mathf.Rad2Deg, 0f, Space.World);
    }

    private void Update()
    {
        transform.Rotate(0f, velocidadGiro * Time.deltaTime, 0f, Space.World);

        Vector3 desplazamiento = Vector3.up * Mathf.Sin(Time.time * frecuencia + fase) * alturaFlote;
        transform.position += desplazamiento - ultimoDesplazamiento;
        ultimoDesplazamiento = desplazamiento;
    }
}
