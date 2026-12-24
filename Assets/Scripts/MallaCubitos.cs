using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Junta muchas figuras sencillas (cajas, bolas, conos) de colores
/// en UNA sola malla: se dibuja de una vez y va ligera en Quest.
/// Con Contorno > 0 cada figura lleva un borde oscuro de dibujo
/// animado (una copia un poco mayor con las caras hacia dentro).
/// </summary>
public class MallaCubitos
{
    public float Contorno;
    public Color ColorContorno = new Color(0.13f, 0.09f, 0.12f);

    private readonly List<Vector3> _v = new List<Vector3>();
    private readonly List<Vector3> _n = new List<Vector3>();
    private readonly List<Color> _c = new List<Color>();
    private readonly List<int> _t = new List<int>();
    private static Shader _shader;

    public static Material NuevoMaterial(Texture textura = null)
    {
        if (_shader == null)
            _shader = Resources.Load<Shader>("CubitoDecorado");
        if (_shader == null)
        {
            Debug.LogError("Falta Resources/CubitoDecorado.shader");
            return GameManager.Unlit(Color.white);
        }
        var m = new Material(_shader);
        if (textura != null) m.mainTexture = textura;
        return m;
    }

    public void Caja(Vector3 centro, Vector3 lados, Color color,
        Quaternion? giro = null)
    {
        var q = giro ?? Quaternion.identity;
        CajaCruda(centro, lados, color, q, false);
        if (Contorno > 0f)
            CajaCruda(centro, lados + Vector3.one * (Contorno * 2f),
                ColorContorno, q, true);
    }

    private void CajaCruda(Vector3 p, Vector3 s, Color color,
        Quaternion q, bool dentro)
    {
        Vector3[] ejes = { Vector3.right, Vector3.left, Vector3.up,
            Vector3.down, Vector3.forward, Vector3.back };
        foreach (var n in ejes)
        {
            Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up;
            Vector3 w = Vector3.Cross(n, u);
            Vector3 P(float a, float b) =>
                p + q * Vector3.Scale(s * 0.5f, n + u * a + w * b);
            Cara(P(-1, -1), P(-1, 1), P(1, 1), P(1, -1), q * n, color, dentro);
        }
    }

    public void Bola(Vector3 centro, Vector3 radios, Color color,
        int gajos = 12, int anillos = 7)
    {
        BolaCruda(centro, radios, color, gajos, anillos, false);
        if (Contorno > 0f)
            BolaCruda(centro, radios + Vector3.one * Contorno,
                ColorContorno, gajos, anillos, true);
    }

    private void BolaCruda(Vector3 p, Vector3 r, Color color,
        int gajos, int anillos, bool dentro)
    {
        int b = _v.Count;
        Color col = Lineal(color);
        for (int i = 0; i <= anillos; i++)
        for (int j = 0; j <= gajos; j++)
        {
            float a = Mathf.PI * i / anillos, g = 2f * Mathf.PI * j / gajos;
            var d = new Vector3(Mathf.Sin(a) * Mathf.Cos(g), Mathf.Cos(a),
                Mathf.Sin(a) * Mathf.Sin(g));
            _v.Add(p + Vector3.Scale(d, r));
            _n.Add(new Vector3(d.x / r.x, d.y / r.y, d.z / r.z).normalized);
            _c.Add(col);
        }
        for (int i = 0; i < anillos; i++)
        for (int j = 0; j < gajos; j++)
        {
            int k = b + i * (gajos + 1) + j, m = k + gajos + 1;
            Tri(k, k + 1, m, dentro);
            Tri(k + 1, m + 1, m, dentro);
        }
    }

    /// <summary>Cono/cilindro vertical: base en 'pie'.</summary>
    public void Cono(Vector3 pie, float rAbajo, float rArriba, float alto,
        Color color, int lados = 8)
    {
        ConoCrudo(pie, rAbajo, rArriba, alto, color, lados, false);
        if (Contorno > 0f)
            ConoCrudo(pie - Vector3.up * Contorno, rAbajo + Contorno,
                rArriba + Contorno, alto + Contorno * 2f, ColorContorno,
                lados, true);
    }

    private void ConoCrudo(Vector3 p, float r0, float r1, float h,
        Color color, int lados, bool dentro)
    {
        for (int i = 0; i < lados; i++)
        {
            float a = 2f * Mathf.PI * i / lados, b = 2f * Mathf.PI * (i + 1) / lados;
            var da = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            var db = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
            Vector3 up = Vector3.up * h;
            Vector3 n = ((da + db).normalized * h +
                         Vector3.up * (r0 - r1)).normalized;
            Cara(p + da * r0, p + db * r0, p + up + db * r1,
                p + up + da * r1, n, color, dentro);
            Cara(p + up, p + up, p + up + da * r1, p + up + db * r1,
                Vector3.up, color, dentro);
        }
    }

    /// <summary>Cuadrilatero; el orden de puntos se corrige solo
    /// para que la cara mire hacia la normal.</summary>
    public void Cara(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n,
        Color color, bool dentro = false)
    {
        int k = _v.Count;
        _v.Add(a); _v.Add(b); _v.Add(c); _v.Add(d);
        Color col = Lineal(color);
        for (int i = 0; i < 4; i++) { _n.Add(n); _c.Add(col); }
        bool alReves = Vector3.Dot(Vector3.Cross(c - a, d - b), n) < 0f;
        Tri(k, k + 1, k + 2, dentro != alReves);
        Tri(k, k + 2, k + 3, dentro != alReves);
    }

    /// <summary>Cara del cielo: mira hacia el centro, sin sombra.</summary>
    public void CaraCielo(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        int k = _v.Count;
        Cara(a, b, c, d, -(a + c).normalized, color);
        for (int i = k; i < _n.Count; i++) _n[i] = Vector3.up;
    }

    private void Tri(int a, int b, int c, bool girar)
    {
        _t.Add(a); _t.Add(girar ? c : b); _t.Add(girar ? b : c);
    }

    // Los colores de vertice no se convierten solos en modo Linear.
    private static Color Lineal(Color c) =>
        QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;

    public GameObject Crear(string nombre, Transform padre, Vector3 pos,
        Material material = null)
    {
        var malla = new Mesh { name = nombre };
        if (_v.Count > 65000)
            malla.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        malla.SetVertices(_v);
        malla.SetNormals(_n);
        malla.SetColors(_c);
        malla.SetUVs(0, new List<Vector2>(new Vector2[_v.Count]));
        malla.SetTriangles(_t, 0);
        malla.RecalculateBounds();
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        go.AddComponent<MeshRenderer>().sharedMaterial =
            material != null ? material : Compartido();
        return go;
    }

    private static Material _compartido;
    private static Material Compartido()
    {
        if (_compartido == null) _compartido = NuevoMaterial();
        return _compartido;
    }
}
