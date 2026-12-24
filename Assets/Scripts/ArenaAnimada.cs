using UnityEngine;

/// <summary>
/// Escenario de dibujos animados, todo por codigo: suelo de tierra,
/// muros naranjas, cielo con nubes y sol, arboles y publico.
/// Solo decora: nada de aqui tiene colisionador, asi que no cambia
/// por donde se camina ni donde da el disparo.
/// </summary>
public static class ArenaAnimada
{
    private const float H = GameManager.ArenaHalf;

    public static void Construir()
    {
        var raiz = new GameObject("ArenaAnimada").transform;
        // Azar propio y fijo: igual en movil y Quest, y sin alterar
        // el Random del juego.
        var az = new System.Random(7);
        Suelo(raiz);
        Cielo(raiz, az);
        Muros(raiz);
        Decoracion(raiz, az);
        PonerPublico(raiz, az);
    }

    private static float R(System.Random az, float a, float b) =>
        a + (float)az.NextDouble() * (b - a);

    // ---------- Suelo ----------

    private static void Suelo(Transform raiz)
    {
        float m = H + 0.6f;
        var malla = new Mesh { name = "Tierra" };
        malla.vertices = new[] { new Vector3(-m, 0f, -m), new Vector3(-m, 0f, m),
            new Vector3(m, 0f, m), new Vector3(m, 0f, -m) };
        malla.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        malla.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        malla.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        malla.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        var go = new GameObject("Suelo");
        go.transform.SetParent(raiz, false);
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        go.AddComponent<MeshRenderer>().sharedMaterial =
            MallaCubitos.NuevoMaterial(TexturaTierra());
    }

    /// <summary>Tierra de dibujos: manchas de tono plano, grietas y
    /// piedrecitas pintadas.</summary>
    private static Texture2D TexturaTierra()
    {
        const int N = 512;
        var px = new Color32[N * N];
        Color32 clara = new Color(0.74f, 0.51f, 0.30f), media = new Color(0.66f, 0.43f, 0.24f),
            oscura = new Color(0.57f, 0.36f, 0.20f), linea = new Color(0.47f, 0.28f, 0.15f);
        for (int y = 0; y < N; y++)
        for (int x = 0; x < N; x++)
        {
            float a = Mathf.PerlinNoise(x * 0.017f + 5f, y * 0.017f + 9f) * 0.75f +
                      Mathf.PerlinNoise(x * 0.06f + 40f, y * 0.06f + 3f) * 0.25f;
            Color32 c = a > 0.58f ? clara : a > 0.40f ? media : oscura;
            // Bordes suaves de la mancha: linea fina como de tinta.
            if (Mathf.Abs(a - 0.40f) < 0.006f) c = linea;
            px[y * N + x] = c;
        }
        var az = new System.Random(21);
        for (int i = 0; i < 26; i++) Grieta(px, N, az, linea);
        for (int i = 0; i < 150; i++)
        {
            int cx = az.Next(8, N - 8), cy = az.Next(8, N - 8), r = az.Next(2, 6);
            Mancha(px, N, cx, cy, r + 1, linea);
            Mancha(px, N, cx, cy, r, i % 3 == 0 ? new Color(0.72f, 0.68f, 0.62f)
                                               : new Color(0.83f, 0.62f, 0.40f));
            Mancha(px, N, cx - r / 3, cy + r / 3, r / 2, new Color(0.92f, 0.80f, 0.62f));
        }
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, true)
        { name = "Tierra", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4,
          filterMode = FilterMode.Trilinear };
        tex.SetPixels32(px);
        tex.Apply(true, true);
        return tex;
    }

    private static void Grieta(Color32[] px, int n, System.Random az, Color32 c)
    {
        float x = az.Next(n), y = az.Next(n), ang = R(az, 0f, 6.28f);
        int largo = az.Next(25, 60);
        for (int i = 0; i < largo; i++)
        {
            if (i % 7 == 0) ang += R(az, -0.9f, 0.9f);
            x += Mathf.Cos(ang); y += Mathf.Sin(ang);
            Mancha(px, n, (int)x, (int)y, i < largo * 0.6f ? 1 : 0, c);
        }
    }

    private static void Mancha(Color32[] px, int n, int cx, int cy, int r, Color32 c)
    {
        for (int y = -r; y <= r; y++)
        for (int x = -r; x <= r; x++)
        {
            int u = cx + x, v = cy + y;
            if (x * x + y * y <= r * r + 1 && u >= 0 && v >= 0 && u < n && v < n)
                px[v * n + u] = c;
        }
    }

    // ---------- Cielo ----------

    private static void Cielo(Transform raiz, System.Random az)
    {
        // Cupula con degradado (radio < 100, el limite de Quest).
        var m = new MallaCubitos();
        Color[] tono = { new Color(0.80f, 0.94f, 1f), new Color(0.62f, 0.87f, 1f),
            new Color(0.42f, 0.74f, 0.98f), new Color(0.27f, 0.60f, 0.95f),
            new Color(0.22f, 0.52f, 0.92f) };
        float[] alt = { -8f, 6f, 14f, 26f, 45f, 90f };
        const int G = 24;
        for (int i = 0; i < 5; i++)
        for (int j = 0; j < G; j++)
        {
            Vector3 P(float e, int g) => Quaternion.Euler(-e, g * 360f / G, 0f) *
                                         Vector3.forward * 88f;
            Vector3 a = P(alt[i], j), b = P(alt[i], j + 1), c = P(alt[i + 1], j + 1),
                d = P(alt[i + 1], j);
            m.CaraCielo(a, b, c, d, tono[i]);
        }
        m.Crear("Cielo", raiz, Vector3.zero);

        for (int i = 0; i < 9; i++)
        {
            var n = new MallaCubitos();
            int bolas = az.Next(4, 7);
            for (int k = 0; k < bolas; k++)
            {
                float t = k / (bolas - 1f) - 0.5f;
                float r = R(az, 2.2f, 3.4f) * (1.15f - Mathf.Abs(t));
                n.Bola(new Vector3(t * 11f, r * 0.45f, R(az, -1f, 1f)),
                    new Vector3(r * 1.2f, r, r), Color.white, 14, 8);
            }
            float lado = i % 2 == 0 ? 1f : -1f;
            n.Crear("Nube", raiz, new Vector3(-56f + i * 14f, R(az, 17f, 30f),
                lado * R(az, 38f, 52f))).AddComponent<MunecoVivo>()
                .Nube(R(az, 0.3f, 0.9f));
        }

        // Sol con cara, detras del jefe visto desde el movil.
        var s = new MallaCubitos();
        var sol = new Color(1f, 0.85f, 0.2f);
        s.Bola(Vector3.zero, new Vector3(5f, 5f, 1.5f), sol, 24, 12);
        for (int i = 0; i < 12; i++)
        {
            var q = Quaternion.Euler(0f, 0f, i * 30f);
            s.Caja(q * new Vector3(0f, 6.8f, 0f), new Vector3(1f, i % 2 == 0 ? 2.4f : 1.5f, 0.4f),
                new Color(1f, 0.68f, 0.12f), q);
        }
        var negro = new Color(0.25f, 0.12f, 0.05f);
        s.Bola(new Vector3(-1.6f, 1f, 1.3f), new Vector3(0.55f, 0.9f, 0.4f), negro);
        s.Bola(new Vector3(1.6f, 1f, 1.3f), new Vector3(0.55f, 0.9f, 0.4f), negro);
        for (int i = -4; i <= 4; i++) // sonrisa
            s.Bola(new Vector3(i * 0.5f, -1.9f + i * i * 0.07f, 1.3f),
                new Vector3(0.35f, 0.3f, 0.35f), negro, 8, 5);
        var solGo = s.Crear("SolConCara", raiz, new Vector3(24f, 25f, -62f));
        solGo.transform.rotation = Quaternion.LookRotation(-solGo.transform.position);
    }

    // ---------- Muros ----------

    private static void Muros(Transform raiz)
    {
        // El muro que para el disparo sigue en GameManager; esto lo viste.
        var claro = new Color(1f, 0.62f, 0.16f);
        var fuerte = new Color(0.93f, 0.44f, 0.07f);
        var oscuro = new Color(0.76f, 0.32f, 0.05f);
        var m = new MallaCubitos { Contorno = 0.03f };
        for (int l = 0; l < 4; l++)
        {
            var q = Quaternion.Euler(0f, l * 90f, 0f);
            for (int i = 0; i < 10; i++) // almenas
                m.Caja(q * new Vector3(-9f + i * 2f, 1.14f, H + 0.5f),
                    new Vector3(1.25f, 0.42f, 0.64f), i % 2 == 0 ? claro : fuerte, q);
            m.Caja(q * new Vector3(0f, 0.12f, H + 0.48f),
                new Vector3(19f, 0.24f, 0.62f), oscuro, q);
            float borde = m.Contorno; m.Contorno = 0f;
            for (int i = 0; i < 26; i++) // ladrillos sueltos en la cara
                m.Caja(q * new Vector3(-9f + (i * 7 % 26) * 0.71f, 0.38f + (i % 3) * 0.2f, H + 0.25f),
                    new Vector3(0.46f, 0.13f, 0.04f), i % 2 == 0 ? claro : oscuro, q);
            m.Contorno = borde;

            // Torre de esquina con banderin.
            Vector3 e = q * new Vector3(H + 0.85f, 0f, H + 0.85f);
            m.Caja(e + Vector3.up * 0.95f, new Vector3(0.95f, 1.9f, 0.95f), fuerte);
            m.Caja(e + Vector3.up * 1.95f, new Vector3(1.2f, 0.25f, 1.2f), claro);
            m.Cono(e + Vector3.up * 2.07f, 0.72f, 0.03f, 0.9f, new Color(0.87f, 0.18f, 0.2f));
            m.Cono(e + Vector3.up * 2.9f, 0.04f, 0.04f, 0.8f, oscuro, 6);
            m.Caja(e + new Vector3(0.33f, 3.5f, 0f), new Vector3(0.6f, 0.34f, 0.04f),
                new Color(1f, 0.85f, 0.2f));
        }
        m.Crear("MurosDecorados", raiz, Vector3.zero);
    }

    // ---------- Alrededores ----------

    private static void Decoracion(Transform raiz, System.Random az)
    {
        var hierba = new Color(0.45f, 0.78f, 0.28f);
        var hierba2 = new Color(0.36f, 0.68f, 0.25f);
        var p = new MallaCubitos();
        p.Cono(new Vector3(0f, -0.35f, 0f), 84f, 84f, 0.25f, hierba, 32); // prado
        for (int i = 0; i < 14; i++) // colinas
        {
            float a = i * 25.7f + R(az, -6f, 6f), r = R(az, 9f, 17f);
            p.Bola(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -1.5f, R(az, 48f, 62f)),
                new Vector3(r, r * R(az, 0.45f, 0.75f), r),
                i % 2 == 0 ? hierba2 : hierba, 18, 9);
        }
        p.Crear("Prado", raiz, Vector3.zero);

        var m = new MallaCubitos { Contorno = 0.05f };
        for (int i = 0; i < 22; i++) // arboles
        {
            Vector3 b = Quaternion.Euler(0f, i * 16.4f + R(az, -4f, 4f), 0f) *
                        new Vector3(0f, -0.1f, R(az, 21f, 34f));
            Arbol(m, b, R(az, 0.9f, 1.5f), i % 3 == 0);
        }
        // Dentro de la arena, solo pegado al muro y bajito.
        m.Contorno = 0.02f;
        for (int l = 0; l < 4; l++)
        {
            var q = Quaternion.Euler(0f, l * 90f, 0f);
            for (int i = 0; i < 7; i++)
            {
                Vector3 b = q * new Vector3(R(az, -8.6f, 8.6f), 0f, R(az, 8.75f, 9.05f));
                if (i % 7 < 3) Mata(m, b, hierba2);
                else if (i % 7 < 5) Seta(m, b, i % 2 == 0 ? new Color(0.9f, 0.2f, 0.2f)
                                                         : new Color(0.6f, 0.3f, 0.8f));
                else Piedra(m, b, az);
            }
        }
        // Fuera, flores.
        for (int i = 0; i < 40; i++)
        {
            Vector3 b = Quaternion.Euler(0f, i * 9f + R(az, -3f, 3f), 0f) *
                        new Vector3(0f, -0.1f, R(az, 15.5f, 21f));
            Color[] col = { new Color(1f, 0.4f, 0.6f), new Color(1f, 0.9f, 0.3f), Color.white };
            m.Cono(b, 0.04f, 0.04f, 0.5f, hierba2, 5);
            m.Bola(b + Vector3.up * 0.58f, new Vector3(0.22f, 0.12f, 0.22f), col[i % 3], 8, 5);
            m.Bola(b + Vector3.up * 0.68f, Vector3.one * 0.08f, new Color(1f, 0.6f, 0.1f), 6, 4);
        }
        m.Crear("Decoracion", raiz, Vector3.zero);
    }

    private static void Arbol(MallaCubitos m, Vector3 b, float k, bool pino)
    {
        var tronco = new Color(0.55f, 0.33f, 0.18f);
        var hoja = pino ? new Color(0.16f, 0.55f, 0.35f) : new Color(0.30f, 0.70f, 0.25f);
        m.Cono(b, 0.4f * k, 0.28f * k, 1.8f * k, tronco);
        if (pino)
            for (int i = 0; i < 3; i++)
                m.Cono(b + Vector3.up * ((1.3f + i * 1.2f) * k), (1.9f - i * 0.45f) * k,
                    0.1f, 1.9f * k, hoja, 9);
        else
        {
            m.Bola(b + new Vector3(0f, 3f, 0f) * k, new Vector3(1.6f, 1.45f, 1.6f) * k, hoja);
            m.Bola(b + new Vector3(1.1f, 2.4f, 0.3f) * k, Vector3.one * (0.95f * k), hoja);
            m.Bola(b + new Vector3(-1.1f, 2.5f, -0.2f) * k, Vector3.one * (1f * k), hoja);
        }
    }

    private static void Mata(MallaCubitos m, Vector3 b, Color c)
    {
        for (int i = -1; i <= 1; i++)
            m.Caja(b + new Vector3(i * 0.09f, 0.13f, 0f), new Vector3(0.07f, 0.34f, 0.07f), c,
                Quaternion.Euler(0f, 30f * i, -i * 24f));
    }

    private static void Seta(MallaCubitos m, Vector3 b, Color c)
    {
        m.Cono(b, 0.08f, 0.07f, 0.2f, new Color(1f, 0.95f, 0.85f));
        m.Bola(b + Vector3.up * 0.24f, new Vector3(0.22f, 0.14f, 0.22f), c, 10, 6);
        float borde = m.Contorno; m.Contorno = 0f;
        for (int i = 0; i < 5; i++)
            m.Bola(b + Vector3.up * 0.31f + Quaternion.Euler(0f, i * 72f, 0f) *
                new Vector3(0f, 0f, 0.13f), new Vector3(0.04f, 0.03f, 0.04f), Color.white, 6, 4);
        m.Contorno = borde;
    }

    private static void Piedra(MallaCubitos m, Vector3 b, System.Random az) =>
        m.Bola(b + Vector3.up * 0.06f, new Vector3(R(az, 0.18f, 0.32f), R(az, 0.12f, 0.2f),
            R(az, 0.15f, 0.25f)), new Color(0.62f, 0.60f, 0.63f), 7, 4);

    /// <summary>Cubitos animando detras de los muros.</summary>
    private static void PonerPublico(Transform raiz, System.Random az)
    {
        Color[] col = { new Color(0.95f, 0.35f, 0.55f), new Color(0.55f, 0.85f, 0.3f),
            new Color(0.6f, 0.4f, 0.9f), new Color(1f, 0.75f, 0.2f),
            new Color(0.25f, 0.7f, 0.9f), new Color(0.95f, 0.5f, 0.2f) };
        int n = 0;
        for (int l = 0; l < 4; l++)
        for (int i = 0; i < 4; i++, n++)
        {
            var q = Quaternion.Euler(0f, l * 90f, 0f);
            Vector3 p = q * new Vector3(-6.6f + i * 4.4f + R(az, -0.6f, 0.6f), 0.45f,
                H + 2.6f + R(az, 0f, 0.8f));
            var go = Munecos.Publico(raiz, p, col[n % col.Length], n);
            go.transform.rotation = Quaternion.LookRotation(new Vector3(-p.x * 0.3f, 0f, -p.z)
                * (l % 2 == 0 ? 1f : 0f) + new Vector3(-p.x, 0f, -p.z * 0.3f) * (l % 2 == 0 ? 0f : 1f));
            go.AddComponent<MunecoVivo>().Salta(R(az, 0.25f, 0.6f), R(az, 3f, 5f), R(az, 0f, 3f));
        }
    }
}
