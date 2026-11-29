using UnityEngine;

public class CamaraController : MonoBehaviour
{
    // Obtener el jugador
    public GameObject jugador;
    // Para guardar la diferencia entre la posición de la cámara y el jugador
    private Vector3 offset;

    // Sacudida de cámara (al recibir daño).
    private float tiempoSacudida;
    private float duracionSacudida;
    private float intensidadSacudida;

    void Start()
    {
        // Calculando diferencia: a la cámara le restamos la posición del jugador
        offset = transform.position - jugador.transform.position;
    }

    // Se ejecuta cada frame después de haber procesado todo, es mejor para la cámara
    private void LateUpdate()
    {
        Vector3 sacudida = Vector3.zero;

        if (tiempoSacudida > 0f)
        {
            tiempoSacudida -= Time.unscaledDeltaTime;
            float fuerza = intensidadSacudida * (tiempoSacudida / duracionSacudida);
            sacudida = Random.insideUnitSphere * fuerza;
        }

        // Actualizando la posición de la cámara
        transform.position = jugador.transform.position + offset + sacudida;
    }

    public void Sacudir(float duracion = 0.3f, float intensidad = 0.3f)
    {
        duracionSacudida = Mathf.Max(0.01f, duracion);
        tiempoSacudida = duracionSacudida;
        intensidadSacudida = intensidad;
    }
}
