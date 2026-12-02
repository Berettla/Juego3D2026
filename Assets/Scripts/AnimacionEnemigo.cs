using UnityEngine;

public class AnimacionEnemigo : MonoBehaviour
{
    public enum Estilo { Slime, Golem }

    public Estilo estilo = Estilo.Slime;
    public Transform modelo;
    public float velocidadGiro = 8f;

    [Header("Golem")]
    public float inclinacion = 6f;
    public float velocidadPaso = 5f;
    public float velocidadPulso = 3f;
    public Renderer[] brillantes;

    private Vector3 escalaBase;
    private Vector3 ultimaPosicion;
    private Quaternion giroFrente;
    private Material[] materiales;
    private Color[] emisionBase;

    private void Start()
    {
        if (modelo == null)
        {
            enabled = false;
            return;
        }

        escalaBase = modelo.localScale;
        giroFrente = modelo.rotation;
        ultimaPosicion = transform.position;

        if (brillantes != null && brillantes.Length > 0)
        {
            materiales = new Material[brillantes.Length];
            emisionBase = new Color[brillantes.Length];
            for (int i = 0; i < brillantes.Length; i++)
            {
                materiales[i] = brillantes[i].material;
                emisionBase[i] = materiales[i].GetColor("_EmissionColor");
            }
        }
    }

    private void Update()
    {
        Vector3 avance = transform.position - ultimaPosicion;
        float velocidadVertical = Time.deltaTime > 0f ? avance.y / Time.deltaTime : 0f;
        Vector3 plano = new Vector3(avance.x, 0f, avance.z);
        bool moviendose = plano.sqrMagnitude > 0.00001f;
        ultimaPosicion = transform.position;

        if (moviendose)
        {
            Quaternion destino = Quaternion.LookRotation(plano);
            giroFrente = Quaternion.Slerp(giroFrente, destino, velocidadGiro * Time.deltaTime);
        }

        float balanceo = 0f;

        if (estilo == Estilo.Slime)
        {
            float estirar = Mathf.Clamp(velocidadVertical * 0.06f, -0.25f, 0.25f);
            estirar += Mathf.Sin(Time.time * 3f) * 0.03f;

            modelo.localScale = new Vector3(
                escalaBase.x * (1f - estirar * 0.5f),
                escalaBase.y * (1f + estirar),
                escalaBase.z * (1f - estirar * 0.5f));
        }
        else
        {
            float amplitud = moviendose ? inclinacion : inclinacion * 0.2f;
            balanceo = Mathf.Sin(Time.time * velocidadPaso) * amplitud;
            PulsarBrillo();
        }

        modelo.rotation = giroFrente * Quaternion.Euler(0f, 0f, balanceo);
    }

    private void PulsarBrillo()
    {
        if (materiales == null)
        {
            return;
        }

        float factor = 0.75f + 0.45f * Mathf.Sin(Time.time * velocidadPulso);
        for (int i = 0; i < materiales.Length; i++)
        {
            materiales[i].SetColor("_EmissionColor", emisionBase[i] * factor);
        }
    }
}