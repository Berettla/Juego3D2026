using UnityEngine;

// Genera por código los efectos de sonido del juego (estilo retro),
// así no se necesitan archivos de audio externos.
public static class GeneradorSonidos
{
    private const int Frecuencia = 44100;

    // Frecuencias de notas musicales (Hz).
    private const float C4 = 261.63f, E4 = 329.63f, G4 = 392.00f;
    private const float C5 = 523.25f, E5 = 659.25f, G5 = 783.99f;
    private const float C6 = 1046.50f, E6 = 1318.51f, G6 = 1567.98f, B6 = 1975.53f, C7 = 2093.00f;

    public static AudioClip Moneda() => Arpegio("Moneda", new[] { B6, E6 * 2f }, 0.07f, 0.35f);
    public static AudioClip MonedaEspecial() => Arpegio("MonedaEspecial", new[] { C6, E6, G6, C7 }, 0.06f, 0.35f);
    public static AudioClip Bonus() => Arpegio("Bonus", new[] { G5, C6, E6, G6 }, 0.07f, 0.35f, true);
    public static AudioClip Victoria() => Arpegio("Victoria", new[] { C5, E5, G5, C6, G5, C6 }, 0.13f, 0.4f);
    public static AudioClip Derrota() => Arpegio("Derrota", new[] { G4, E4, C4 * 0.75f }, 0.25f, 0.4f, true);

    // Golpe grave descendente con ruido.
    public static AudioClip Danio()
    {
        System.Random azar = new System.Random(1);
        float fase = 0f;
        return Crear("Danio", 0.35f, t =>
        {
            float f = Mathf.Lerp(320f, 70f, t / 0.35f);
            fase += f / Frecuencia;
            float onda = Cuadrada(fase) * 0.5f + ((float)azar.NextDouble() * 2f - 1f) * 0.35f;
            return onda * Envolvente(t, 0.35f) * 0.45f;
        });
    }

    // Retumbe grave (compuerta abriéndose) seguido de un acorde brillante.
    public static AudioClip Compuerta()
    {
        System.Random azar = new System.Random(2);
        float filtro = 0f;
        return Crear("Compuerta", 1.6f, t =>
        {
            float ruido = (float)azar.NextDouble() * 2f - 1f;
            filtro += (ruido - filtro) * 0.03f; // pasa bajos: retumbe
            float retumbe = (filtro * 3f + Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.4f)
                            * Mathf.Clamp01(1f - t / 1.3f);
            float acorde = 0f;
            if (t > 0.9f)
            {
                float ta = t - 0.9f;
                acorde = (Mathf.Sin(2f * Mathf.PI * C6 * ta) + Mathf.Sin(2f * Mathf.PI * E6 * ta) +
                          Mathf.Sin(2f * Mathf.PI * G6 * ta)) / 3f * Envolvente(ta, 0.7f);
            }
            return (retumbe * 0.5f + acorde * 0.35f) * Mathf.Clamp01(t / 0.05f);
        });
    }

    // Sonido corto para botones del menú.
    public static AudioClip Click() => Arpegio("Click", new[] { E6 }, 0.04f, 0.25f);

    // Pitidos de la cuenta regresiva "3, 2, 1, ¡YA!".
    public static AudioClip Pitido() => Arpegio("Pitido", new[] { G5 }, 0.1f, 0.35f);
    public static AudioClip PitidoFinal() => Arpegio("PitidoFinal", new[] { C6 }, 0.2f, 0.4f);

    // ---------- Música (loops) ----------

    private const float D3 = 146.83f, E3 = 164.81f, F3 = 174.61f, G3 = 196.00f, Gs3 = 207.65f;
    private const float A3 = 220.00f, B3 = 246.94f, D4 = 293.66f;

    // Escenario 1: alegre, en Do mayor (Do - Lam - Fa - Sol).
    public static AudioClip MusicaEscenario1() => Musica("MusicaEscenario1", 116f,
        new[] { new[] { C4, E4, G4 }, new[] { A3, C4, E4 }, new[] { F3, A3, C4 }, new[] { G3, B3, D4 } },
        new[] { 0, 1, 2, 3, 2, 1, 2, 1 }, false);

    // Escenario 2 (Volcán): tenso y más rápido, en La menor (Lam - Fa - Rem - Mi).
    public static AudioClip MusicaEscenario2() => Musica("MusicaEscenario2", 138f,
        new[] { new[] { A3, C4, E4 }, new[] { F3, A3, C4 }, new[] { D3, F3, A3 }, new[] { E3, Gs3, B3 } },
        new[] { 0, 2, 3, 2, 1, 2, 3, 2 }, true);

    // Genera un loop con arpegio, bajo, acorde de fondo y percusión simple.
    // Cada acorde dura un compás de 8 corcheas; la progresión se repite 2 veces.
    private static AudioClip Musica(string nombre, float bpm, float[][] acordes, int[] patron, bool tenso)
    {
        float corchea = 60f / bpm / 2f;
        int pasosPorAcorde = patron.Length;
        float duracionAcorde = corchea * pasosPorAcorde;
        float total = duracionAcorde * acordes.Length * 2;
        System.Random azar = new System.Random(3);

        return Crear(nombre, total, t =>
        {
            int paso = (int)(t / corchea);
            float tl = t - paso * corchea;
            int indiceAcorde = (paso / pasosPorAcorde) % acordes.Length;
            int vuelta = paso / (pasosPorAcorde * acordes.Length);
            float[] acorde = acordes[indiceAcorde];

            // Arpegio (una octava arriba; en la segunda vuelta, más agudo en los tiempos débiles).
            int nota = patron[paso % pasosPorAcorde];
            float f = (nota == 3 ? acorde[0] * 2f : acorde[nota]) * 2f;
            if (vuelta == 1 && paso % 2 == 1) f *= 2f;
            float arpegio = Triangular(f * tl) * Envolvente(tl, corchea * 1.2f);

            // Bajo: corcheas (tenso) o negras (alegre).
            float duracionBajo = tenso ? corchea : corchea * 2f;
            float tb = t % duracionBajo;
            float fb = acorde[0] / 2f;
            float bajo = (Mathf.Sin(2f * Mathf.PI * fb * tb) * 0.7f + Cuadrada(fb * tb) * 0.3f)
                         * Envolvente(tb, duracionBajo);

            // Acorde de fondo suave, con fundido en cada cambio de acorde.
            float tc = t % duracionAcorde;
            float fundido = Mathf.Clamp01(tc / 0.05f) * Mathf.Clamp01((duracionAcorde - tc) / 0.05f);
            float fondo = (Mathf.Sin(2f * Mathf.PI * acorde[0] * t) +
                           Mathf.Sin(2f * Mathf.PI * acorde[1] * t) +
                           Mathf.Sin(2f * Mathf.PI * acorde[2] * t)) / 3f * fundido;

            // Bombo en cada negra.
            float tk = t % (corchea * 2f);
            float bombo = Mathf.Sin(2f * Mathf.PI * (50f + 90f * Mathf.Exp(-tk * 30f)) * tk) * Mathf.Exp(-tk * 14f);

            // Platillo (solo en el volcán) en cada corchea.
            float platillo = tenso ? ((float)azar.NextDouble() * 2f - 1f) * Mathf.Exp(-tl * 70f) : 0f;

            return arpegio * 0.17f + bajo * 0.22f + fondo * 0.05f + bombo * 0.22f + platillo * 0.06f;
        });
    }

    // ---------- Utilidades ----------

    private static AudioClip Arpegio(string nombre, float[] notas, float duracionNota, float volumen,
        bool suave = false)
    {
        float ultimaNota = duracionNota * 3f;
        float total = duracionNota * (notas.Length - 1) + ultimaNota;

        return Crear(nombre, total, t =>
        {
            int indice = Mathf.Min((int)(t / duracionNota), notas.Length - 1);
            float inicio = indice * duracionNota;
            float dur = indice == notas.Length - 1 ? ultimaNota : duracionNota;
            float tl = t - inicio;
            float fase = notas[indice] * tl;

            float onda = suave
                ? Triangular(fase)
                : Mathf.Sin(2f * Mathf.PI * fase) * 0.6f + Cuadrada(fase) * 0.25f;

            return onda * Envolvente(tl, dur) * volumen;
        });
    }

    private static AudioClip Crear(string nombre, float duracion, System.Func<float, float> muestra)
    {
        int n = Mathf.CeilToInt(Frecuencia * duracion);
        float[] datos = new float[n];
        for (int i = 0; i < n; i++)
        {
            datos[i] = Mathf.Clamp(muestra(i / (float)Frecuencia), -1f, 1f);
        }

        AudioClip clip = AudioClip.Create(nombre, n, 1, Frecuencia, false);
        clip.SetData(datos, 0);
        return clip;
    }

    private static float Envolvente(float t, float duracion)
    {
        float ataque = Mathf.Clamp01(t / 0.005f);
        float caida = Mathf.Clamp01(1f - t / duracion);
        return ataque * caida * caida;
    }

    private static float Cuadrada(float fase) => (fase % 1f) < 0.5f ? 1f : -1f;

    private static float Triangular(float fase) => 1f - 4f * Mathf.Abs((fase % 1f) - 0.5f);
}
