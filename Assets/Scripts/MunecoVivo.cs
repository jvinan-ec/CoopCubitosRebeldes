using UnityEngine;

/// <summary>Animaciones sencillas por codigo: respirar, saltar,
/// girar la helice, flotar las nubes o mirar a la camara.</summary>
public class MunecoVivo : MonoBehaviour
{
    private enum Modo { Salta, Helice, Nube, Cartel, Mira }
    private Modo _modo;
    private float _fase, _fuerza, _ritmo;
    private Vector3 _base;
    private Transform _camara;

    private MunecoVivo Poner(Modo modo, float fuerza, float ritmo, float fase)
    {
        _modo = modo; _fuerza = fuerza; _ritmo = ritmo; _fase = fase;
        _base = transform.localPosition;
        return this;
    }

    public void Salta(float alto, float ritmo, float fase) => Poner(Modo.Salta, alto, ritmo, fase);
    public void Helice() => Poner(Modo.Helice, 1f, 420f, 0f);
    public void Nube(float velocidad) => Poner(Modo.Nube, 1f, velocidad, 0f);
    public void Cartel() => Poner(Modo.Cartel, 1f, 1f, 0f);

    /// <summary>Gira hacia la camara (el jefe no te pierde de vista).</summary>
    public void Mira(float fuerza, float ritmo) => Poner(Modo.Mira, fuerza, ritmo, 0f);

    private void LateUpdate()
    {
        float t = Time.time * _ritmo + _fase;
        switch (_modo)
        {
            case Modo.Salta:
                float s = Mathf.Abs(Mathf.Sin(t));
                transform.localPosition = _base + Vector3.up * (s * _fuerza);
                Aplastar((s - 0.35f) * 0.16f);
                break;
            case Modo.Helice:
                transform.localRotation = Quaternion.Euler(0f, t % 360f, 0f);
                break;
            case Modo.Nube:
                Vector3 p = transform.localPosition;
                p.x += _ritmo * Time.deltaTime;
                if (p.x > 62f) p.x = -62f;
                transform.localPosition = p;
                break;
            case Modo.Mira: // solo giro y escala: la posicion llega por red
                Aplastar(Mathf.Sin(t) * _fuerza);
                Encarar(1f, 1f - Mathf.Exp(-5f * Time.deltaTime));
                break;
            case Modo.Cartel: // TextMesh se lee desde su lado -Z
                Encarar(-1f, 1f);
                break;
        }
    }

    private void Encarar(float sentido, float suavidad)
    {
        if (_camara == null && Camera.main != null)
            _camara = Camera.main.transform;
        if (_camara == null) return;
        Vector3 d = (_camara.position - transform.position) * sentido;
        d.y = 0f;
        if (d.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(d), suavidad);
    }

    private void Aplastar(float k) => transform.localScale =
        new Vector3(1f - k * 0.5f, 1f + k, 1f - k * 0.5f);
}
