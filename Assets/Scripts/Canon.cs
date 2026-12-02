using UnityEngine;

public class Canon : MonoBehaviour
{
    public GameObject balaPrefab;
    public Vector3 direccion = Vector3.right;
    public float intervalo = 3f;
    public float retrasoInicial = 1f;
    public float velocidadBala = 7f;

    private float temporizador;

    private void Start()
    {
        temporizador = retrasoInicial;
    }

    private void Update()
    {

        if (GameManager.Instancia != null && !GameManager.Instancia.PermiteControl)
        {
            return;
        }

        temporizador -= Time.deltaTime;
        if (temporizador <= 0f)
        {
            Disparar();
            temporizador = intervalo;
        }
    }

    private void Disparar()
    {
        GameObject obj = Instantiate(balaPrefab, transform.position, Quaternion.identity);
        Bala bala = obj.GetComponent<Bala>();
        if (bala != null)
        {
            bala.direccion = direccion;
            bala.velocidad = velocidadBala;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, direccion.normalized * 6f);
    }
}