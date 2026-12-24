using UnityEngine;

/// <summary>
/// Los munecos chistosos: cuadritos con ojazos, cejas y patitas.
/// El heroe es el mismo en movil y en Quest. Frente = +Z local.
/// </summary>
public static class Munecos
{
    /// <summary>Tamano del heroe: bajito, para que en tercera
    /// persona no tape al jefe ni la mira.</summary>
    public const float EscalaHeroe = 0.74f;

    static readonly Color Blanco = Color.white;
    static readonly Color Negro = new Color(0.08f, 0.06f, 0.08f);
    static readonly Color Boca = new Color(0.45f, 0.07f, 0.12f);
    static readonly Color Lengua = new Color(1f, 0.45f, 0.5f);
    static readonly Color Rojo = new Color(0.92f, 0.16f, 0.15f);
    static readonly Color Oro = new Color(1f, 0.8f, 0.1f);

    /// <summary>Ojo saltón: bola blanca, pupila y brillo.</summary>
    private static void Ojo(MallaCubitos m, Vector3 p, float r, Vector2 mira)
    {
        m.Bola(p, new Vector3(r, r, r * 0.6f), Blanco);
        float borde = m.Contorno; m.Contorno = 0f;
        var pup = p + new Vector3(mira.x * r, mira.y * r, r * 0.42f);
        m.Bola(pup, new Vector3(r * 0.45f, r * 0.45f, r * 0.27f), Negro);
        m.Bola(pup + new Vector3(r * 0.14f, r * 0.17f, r * 0.2f),
            Vector3.one * (r * 0.13f), Blanco, 8, 5);
        m.Contorno = borde;
    }

    /// <summary>Heroe: cubo cian, cara amarilla, bizco, dientes de
    /// conejo, gorra con helice y zapatones.</summary>
    public static void Heroe(Transform padre, out Transform pataIzq,
        out Transform pataDer)
    {
        var cian = new Color(0.05f, 0.75f, 0.95f);
        var piel = new Color(1f, 0.84f, 0.3f);
        var m = new MallaCubitos { Contorno = 0.022f };
        m.Caja(new Vector3(0f, 0.8f, 0f), new Vector3(0.82f, 0.86f, 0.7f), cian);
        // Pantalon con tirantes y boton.
        var azul = new Color(0.16f, 0.27f, 0.8f);
        m.Caja(new Vector3(0f, 0.5f, 0f), new Vector3(0.86f, 0.3f, 0.74f), azul);
        foreach (float x in new[] { -0.24f, 0.24f })
        {
            m.Caja(new Vector3(x, 0.9f, 0.36f), new Vector3(0.12f, 0.6f, 0.05f), azul);
            m.Caja(new Vector3(x, 0.9f, -0.36f), new Vector3(0.12f, 0.6f, 0.05f), azul);
            m.Bola(new Vector3(x, 0.72f, 0.4f), new Vector3(0.06f, 0.06f, 0.04f), Oro, 8, 5);
        }
        // Brazos con manitas.
        foreach (float x in new[] { -1f, 1f })
        {
            m.Caja(new Vector3(x * 0.53f, 0.92f, 0.08f),
                new Vector3(0.18f, 0.46f, 0.2f), cian,
                Quaternion.Euler(-35f, 0f, x * 14f));
            m.Bola(new Vector3(x * 0.6f, 0.7f, 0.26f), Vector3.one * 0.14f, piel, 10, 6);
        }
        // Cabezon.
        m.Caja(new Vector3(0f, 1.66f, 0f), new Vector3(0.9f, 0.82f, 0.8f), piel);
        Ojo(m, new Vector3(-0.2f, 1.76f, 0.4f), 0.2f, new Vector2(0.32f, -0.08f));
        Ojo(m, new Vector3(0.21f, 1.79f, 0.4f), 0.24f, new Vector2(-0.3f, 0.12f));
        m.Bola(new Vector3(0f, 1.58f, 0.47f), new Vector3(0.09f, 0.08f, 0.09f),
            new Color(1f, 0.55f, 0.2f), 10, 6);
        m.Caja(new Vector3(0f, 1.42f, 0.4f), new Vector3(0.44f, 0.12f, 0.04f), Boca);
        m.Caja(new Vector3(-0.065f, 1.4f, 0.43f), new Vector3(0.11f, 0.15f, 0.04f), Blanco);
        m.Caja(new Vector3(0.065f, 1.4f, 0.43f), new Vector3(0.11f, 0.15f, 0.04f), Blanco);
        // Orejas.
        m.Bola(new Vector3(-0.48f, 1.64f, 0f), new Vector3(0.09f, 0.15f, 0.12f), piel, 10, 6);
        m.Bola(new Vector3(0.48f, 1.64f, 0f), new Vector3(0.09f, 0.15f, 0.12f), piel, 10, 6);
        // Gorra roja.
        m.Caja(new Vector3(0f, 2.13f, -0.02f), new Vector3(0.96f, 0.2f, 0.86f), Rojo);
        m.Caja(new Vector3(0f, 2.06f, 0.56f), new Vector3(0.74f, 0.07f, 0.42f), Rojo,
            Quaternion.Euler(8f, 0f, 0f));
        m.Cono(new Vector3(0f, 2.23f, -0.02f), 0.03f, 0.03f, 0.16f, Negro, 6);
        m.Crear("Cuerpo", padre, Vector3.zero);

        var h = new MallaCubitos { Contorno = 0.015f };
        h.Caja(new Vector3(0.2f, 0f, 0f), new Vector3(0.36f, 0.03f, 0.11f), Oro);
        h.Caja(new Vector3(-0.2f, 0f, 0f), new Vector3(0.36f, 0.03f, 0.11f), cian);
        var helice = h.Crear("Helice", padre, new Vector3(0f, 2.41f, -0.02f));
        helice.AddComponent<MunecoVivo>().Helice();

        pataIzq = Pata(padre, -0.21f, azul);
        pataDer = Pata(padre, 0.21f, azul);
    }

    private static Transform Pata(Transform padre, float x, Color color)
    {
        var m = new MallaCubitos { Contorno = 0.018f };
        m.Caja(new Vector3(0f, -0.1f, 0f), new Vector3(0.2f, 0.22f, 0.2f), color);
        m.Caja(new Vector3(0f, -0.27f, 0.07f), new Vector3(0.3f, 0.14f, 0.42f), Rojo);
        return m.Crear("Pata", padre, new Vector3(x, 0.36f, 0f)).transform;
    }

    /// <summary>Cuerpo del jefe (origen en el centro, a 1,6 m).</summary>
    public static Transform CuerpoJefe(Transform padre)
    {
        var m = new MallaCubitos { Contorno = 0.045f };
        m.Caja(Vector3.zero, new Vector3(1.9f, 2.0f, 1.4f), Blanco);
        // Barrigon con ombligo.
        m.Bola(new Vector3(0f, -0.3f, 0.55f), new Vector3(0.75f, 0.62f, 0.38f), Blanco, 16, 9);
        m.Bola(new Vector3(0f, -0.36f, 0.95f), new Vector3(0.07f, 0.09f, 0.03f), Negro, 8, 5);
        // Pajarita roja.
        m.Caja(new Vector3(-0.3f, 0.78f, 0.76f), new Vector3(0.46f, 0.4f, 0.12f), Rojo,
            Quaternion.Euler(0f, 0f, 14f));
        m.Caja(new Vector3(0.3f, 0.78f, 0.76f), new Vector3(0.46f, 0.4f, 0.12f), Rojo,
            Quaternion.Euler(0f, 0f, -14f));
        m.Bola(new Vector3(0f, 0.78f, 0.82f), Vector3.one * 0.14f, Oro, 10, 6);
        // Calzoncillos de lunares: el jefe no asusta tanto.
        m.Caja(new Vector3(0f, -0.88f, 0f), new Vector3(1.98f, 0.42f, 1.48f), Rojo);
        float borde = m.Contorno; m.Contorno = 0f;
        foreach (float x in new[] { -0.75f, -0.38f, 0f, 0.38f, 0.75f })
            m.Bola(new Vector3(x, x == 0f || Mathf.Abs(x) > 0.5f ? -0.82f : -0.95f, 0.745f),
                new Vector3(0.08f, 0.08f, 0.02f), Blanco, 10, 5);
        m.Contorno = borde;
        // Patitas ridiculas con zapatones.
        foreach (float x in new[] { -0.5f, 0.5f })
        {
            m.Caja(new Vector3(x, -1.24f, 0f), new Vector3(0.3f, 0.36f, 0.3f), Blanco);
            m.Caja(new Vector3(x, -1.47f, 0.15f), new Vector3(0.52f, 0.22f, 0.8f),
                new Color(0.5f, 0.2f, 0.65f));
        }
        var go = m.Crear("Cuerpo", padre, new Vector3(0f, 1.6f, 0f));
        go.AddComponent<BoxCollider>().size = new Vector3(1.9f, 2.6f, 1.4f);
        return go.transform;
    }

    /// <summary>Cabeza del jefe (origen en el centro).</summary>
    public static Transform CabezaJefe(Transform padre)
    {
        var m = new MallaCubitos { Contorno = 0.04f };
        m.Caja(Vector3.zero, new Vector3(1.4f, 1.15f, 1.15f), Blanco);
        // Un ojo mucho mas grande que el otro, y bizco.
        Ojo(m, new Vector3(-0.31f, 0.17f, 0.58f), 0.33f, new Vector2(0.3f, -0.1f));
        Ojo(m, new Vector3(0.36f, 0.14f, 0.58f), 0.22f, new Vector2(-0.3f, 0.1f));
        // Cejas de enfadado.
        m.Caja(new Vector3(-0.34f, 0.5f, 0.7f), new Vector3(0.56f, 0.13f, 0.12f), Negro,
            Quaternion.Euler(0f, 0f, -20f));
        m.Caja(new Vector3(0.38f, 0.42f, 0.7f), new Vector3(0.44f, 0.13f, 0.12f), Negro,
            Quaternion.Euler(0f, 0f, 24f));
        // Bocaza con lengua y dos dientes sueltos.
        m.Caja(new Vector3(0f, -0.33f, 0.58f), new Vector3(0.86f, 0.3f, 0.05f), Boca);
        m.Bola(new Vector3(0.12f, -0.42f, 0.61f), new Vector3(0.22f, 0.09f, 0.06f), Lengua, 10, 6);
        m.Caja(new Vector3(-0.24f, -0.25f, 0.62f), new Vector3(0.16f, 0.17f, 0.05f), Blanco);
        m.Caja(new Vector3(0.26f, -0.27f, 0.62f), new Vector3(0.12f, 0.12f, 0.05f), Blanco);
        // Mofletes.
        float borde = m.Contorno; m.Contorno = 0f;
        var rosa = new Color(1f, 0.66f, 0.66f);
        m.Bola(new Vector3(-0.57f, -0.16f, 0.575f), new Vector3(0.11f, 0.08f, 0.02f), rosa, 10, 5);
        m.Bola(new Vector3(0.57f, -0.16f, 0.575f), new Vector3(0.11f, 0.08f, 0.02f), rosa, 10, 5);
        m.Contorno = borde;
        // Corona con puntas y joyas.
        m.Caja(new Vector3(0f, 0.68f, 0f), new Vector3(0.96f, 0.24f, 0.86f), Oro);
        foreach (float x in new[] { -0.36f, 0f, 0.36f })
        foreach (float z in new[] { -0.32f, 0.32f })
            m.Cono(new Vector3(x, 0.79f, z), 0.13f, 0.02f, 0.3f, Oro, 4);
        m.Bola(new Vector3(0f, 0.68f, 0.45f), Vector3.one * 0.08f, Rojo, 8, 5);
        return m.Crear("Cabeza", padre, new Vector3(0f, 3.25f, 0f)).transform;
    }

    /// <summary>Guante gordo de dibujos animados.</summary>
    public static Transform ManoJefe(Transform padre, float lado)
    {
        var m = new MallaCubitos { Contorno = 0.035f };
        m.Bola(Vector3.zero, new Vector3(0.42f, 0.42f, 0.36f), Blanco);
        foreach (float x in new[] { -0.26f, 0f, 0.26f })
            m.Bola(new Vector3(x, 0.1f, 0.34f), new Vector3(0.15f, 0.16f, 0.2f), Blanco, 10, 6);
        m.Bola(new Vector3(-lado * 0.4f, 0.12f, 0.12f), new Vector3(0.15f, 0.14f, 0.2f), Blanco, 10, 6);
        m.Bola(new Vector3(0f, 0f, -0.32f), new Vector3(0.34f, 0.34f, 0.13f), Rojo);
        return m.Crear(lado < 0f ? "ManoIzq" : "ManoDer", padre,
            new Vector3(lado * 1.5f, 1.6f, 0.2f)).transform;
    }

    /// <summary>Cubito del publico, de un solo color.</summary>
    public static GameObject Publico(Transform padre, Vector3 pos,
        Color color, int tipo)
    {
        var m = new MallaCubitos { Contorno = 0.04f };
        float alto = 1f + 0.25f * (tipo % 3);
        m.Caja(new Vector3(0f, 0.3f + alto / 2f, 0f), new Vector3(1.1f, alto, 0.9f), color);
        float y = 0.3f + alto * 0.68f;
        if (tipo % 4 == 1) // ciclope
            Ojo(m, new Vector3(0f, y, 0.45f), 0.3f, new Vector2(0f, -0.2f));
        else
        {
            Ojo(m, new Vector3(-0.23f, y, 0.45f), 0.2f, new Vector2(0.25f, -0.15f));
            Ojo(m, new Vector3(0.25f, y, 0.45f), 0.24f, new Vector2(-0.2f, -0.15f));
        }
        m.Caja(new Vector3(0f, y - 0.4f, 0.45f), new Vector3(0.42f, 0.16f, 0.04f), Boca);
        // Brazos en alto, animando.
        foreach (float x in new[] { -1f, 1f })
        {
            m.Caja(new Vector3(x * 0.72f, 0.3f + alto * 0.8f, 0f),
                new Vector3(0.18f, 0.6f, 0.18f), color, Quaternion.Euler(0f, 0f, -x * 30f));
            m.Caja(new Vector3(x * 0.27f, 0.14f, 0.05f), new Vector3(0.28f, 0.26f, 0.4f), Negro);
        }
        if (tipo % 2 == 0)
            m.Cono(new Vector3(0f, 0.3f + alto, 0f), 0.3f, 0.02f, 0.6f,
                tipo % 4 == 0 ? Rojo : Oro, 8);
        return m.Crear("Publico", padre, pos);
    }
}
