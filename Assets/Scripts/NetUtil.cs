using System.Globalization;
using UnityEngine;

/// <summary>Formato de vectores para los mensajes LAN (cultura invariable).</summary>
public static class NetUtil
{
    public static string V(Vector3 v) =>
        string.Format(CultureInfo.InvariantCulture,
            "{0:F2},{1:F2},{2:F2}", v.x, v.y, v.z);

    public static Vector3 ParseV(string s)
    {
        string[] p = s.Split(',');
        if (p.Length != 3) return Vector3.zero;
        return new Vector3(
            float.Parse(p[0], CultureInfo.InvariantCulture),
            float.Parse(p[1], CultureInfo.InvariantCulture),
            float.Parse(p[2], CultureInfo.InvariantCulture));
    }

    public static float ParseF(string s) =>
        float.Parse(s, CultureInfo.InvariantCulture);

    public static string F(float f) =>
        f.ToString("F2", CultureInfo.InvariantCulture);
}
