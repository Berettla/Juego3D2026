using System.Collections;
using UnityEngine;

// Acceso entre el escenario 1 y el 2. Permanece bloqueado hasta que
// GameManager llama a Abrir() (al recoger todas las monedas del escenario 1).
public class Compuerta : MonoBehaviour
{
    public enum TipoApertura
    {
        Bajar,       // La compuerta se hunde en el suelo y desaparece.
        Desaparecer, // La compuerta se desactiva al instante.
        Aparecer     // Para un puente: empieza oculto y aparece al abrir.
    }

    public TipoApertura tipo = TipoApertura.Bajar;
    public float distanciaBajada = 4f;
    public float duracion = 1.5f;

    private bool abierta;

    private void Awake()
    {
        if (tipo == TipoApertura.Aparecer)
        {
            gameObject.SetActive(false);
        }
    }

    public void Abrir()
    {
        if (abierta)
        {
            return;
        }

        abierta = true;

        switch (tipo)
        {
            case TipoApertura.Bajar:
                gameObject.SetActive(true);
                StartCoroutine(RutinaBajar());
                break;
            case TipoApertura.Desaparecer:
                gameObject.SetActive(false);
                break;
            case TipoApertura.Aparecer:
                gameObject.SetActive(true);
                break;
        }
    }

    private IEnumerator RutinaBajar()
    {
        Vector3 inicio = transform.position;
        Vector3 fin = inicio + Vector3.down * distanciaBajada;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duracion);
            transform.position = Vector3.Lerp(inicio, fin, t);
            yield return null;
        }

        gameObject.SetActive(false);
    }
}
