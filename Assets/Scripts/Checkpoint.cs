using UnityEngine;

// Punto de control: al entrar en su trigger, pasa a ser el lugar
// donde el jugador reaparece al perder una vida.
// Requiere un Collider marcado como "Is Trigger".
[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    // Opcional: punto exacto de reaparición. Si está vacío se usa
    // la posición del checkpoint elevada en "alturaReaparicion".
    public Transform puntoReaparicion;
    public float alturaReaparicion = 1f;

    // Mensaje que se muestra en el HUD al activarlo.
    public string mensaje = "Checkpoint alcanzado";

    // Marcar en el checkpoint de entrada al escenario 2:
    // al activarlo cambian la ambientación (cielo, luz, niebla) y la música.
    public bool entradaEscenario2 = false;

    // Colores opcionales para indicar si está activo.
    public Renderer indicador;
    public Color colorInactivo = new Color(0.6f, 0.6f, 0.6f);
    public Color colorActivo = new Color(0.2f, 0.9f, 0.3f);

    public Vector3 PuntoReaparicion =>
        puntoReaparicion != null
            ? puntoReaparicion.position
            : transform.position + Vector3.up * alturaReaparicion;

    public Quaternion RotacionReaparicion =>
        puntoReaparicion != null ? puntoReaparicion.rotation : Quaternion.identity;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void Start()
    {
        if (indicador != null)
        {
            indicador.material.color = colorInactivo;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<movimiento>() == null || GameManager.Instancia == null)
        {
            return;
        }

        GameManager.Instancia.ActivarCheckpoint(this);

        if (indicador != null)
        {
            indicador.material.color = colorActivo;
        }
    }

    public void Desactivar()
    {
        if (indicador != null)
        {
            indicador.material.color = colorInactivo;
        }
    }
}
