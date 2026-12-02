using UnityEngine;

// Ítem bonificador: al recogerlo suma segundos al temporizador.
// Requiere un Collider marcado como "Is Trigger".
[RequireComponent(typeof(Collider))]
public class BonusTiempo : MonoBehaviour
{
    public float segundosExtra = 10f;
    public Vector3 velocidadGiro = new Vector3(0f, 90f, 0f);

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void Update()
    {
        transform.Rotate(velocidadGiro * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<movimiento>() == null || GameManager.Instancia == null)
        {
            return;
        }

        if (!GameManager.Instancia.JuegoActivo)
        {
            return;
        }

        GameManager.Instancia.AgregarTiempo(segundosExtra);
        Debug.Log("Bonus de tiempo: +" + segundosExtra + " s");
        gameObject.SetActive(false);
    }
}
