using UnityEngine;

// Marca un obstáculo como peligroso: si el jugador lo toca
// (colisión o trigger), pierde 1 vida y vuelve al último checkpoint.
// Se puede agregar a cualquier obstáculo, incluido uno con ObstaculoPatrulla
// o BarraGiratoria.
public class Peligro : MonoBehaviour
{
    // Para superficies como lava: el jugador siempre es reubicado,
    // incluso durante el segundo de invulnerabilidad.
    public bool esLava = false;

    // Color opcional para distinguir visualmente los peligros.
    public bool pintarDeRojo = false;
    public Color color = new Color(0.85f, 0.15f, 0.15f);

    private void Start()
    {
        if (pintarDeRojo)
        {
            Renderer visual = GetComponent<Renderer>();
            if (visual != null)
            {
                visual.material.color = color;
            }
        }
    }
}
