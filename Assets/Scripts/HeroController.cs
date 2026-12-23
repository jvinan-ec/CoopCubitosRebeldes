using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Heroe en movil EN TERCERA PERSONA: se ve el cuadrito cian
/// (ojos, gorra y patitas) y la camara va detras y encima,
/// suave. Joystick tactil GRANDE en la mitad izquierda,
/// arrastrar en la derecha para girar la vista, boton DISPARO
/// grande abajo a la derecha. Usa InputCompat, asi funciona
/// con Active Input Handling = Input System Package.
/// En el Editor: WASD + raton + clic.
/// </summary>
public class HeroController : MonoBehaviour
{
    public Vector3 Position => _body != null ? _body.position : Vector3.zero;
    public float Yaw => _yaw;

    private GameManager _game;
    private Transform _body, _camera;
    private float _yaw = 180f, _pitch;
    private Vector2 _joyOrigin, _joyValue;
    private int _joyTouchId = -1, _lookTouchId = -1;
    private Vector2 _lookLast;
    // Dedos del frame anterior: id -> seguia apoyado.
    private readonly Dictionary<int, bool> _knownTouches =
        new Dictionary<int, bool>();
    private LineRenderer _tracer;
    private float _tracerUntil;
    private Transform _model, _legL, _legR;
    private float _walkPhase;

    public void Init(GameManager game)
    {
        _game = game;
        _body = new GameObject("Heroe").transform;
        _body.position = new Vector3(0f, 0f, 5f);

        var camGo = new GameObject("HeroeCamara");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.45f, 0.75f, 0.95f);
        camGo.AddComponent<AudioListener>();
        _camera = camGo.transform; // libre: tercera persona
        BuildHeroModel();
        PlaceCamera(true);

        var tracerGo = new GameObject("Disparo");
        _tracer = tracerGo.AddComponent<LineRenderer>();
        _tracer.positionCount = 2;
        _tracer.startWidth = 0.05f;
        _tracer.endWidth = 0.02f;
        // Sprites/Default: Unity lo incluye siempre en la APK (Always
        // Included Shaders) y no necesita normales, que una linea no
        // tiene. Si faltara, se usa el material solido.
        var tracerShader = Shader.Find("Sprites/Default");
        _tracer.material = tracerShader != null
            ? new Material(tracerShader)
            : GameManager.Unlit(Color.yellow);
        _tracer.startColor = Color.yellow;
        _tracer.endColor = Color.yellow;
        _tracer.enabled = false;
    }

    /// <summary>Cuadrito cian del heroe, visible en el movil.
    /// Frente hacia +Z local (hacia donde mira/apunta).</summary>
    private void BuildHeroModel()
    {
        _model = new GameObject("HeroeModelo").transform;
        _model.SetParent(_body, false);
        var cyan = new Color(0.05f, 0.75f, 0.95f);
        MakePart("Cuerpo", new Vector3(0f, 0.85f, 0f),
            new Vector3(0.8f, 1.1f, 0.8f), cyan);
        MakePart("Cabeza", new Vector3(0f, 1.75f, 0f),
            new Vector3(0.65f, 0.65f, 0.65f), new Color(1f, 0.85f, 0.3f));
        MakePart("OjoIzq", new Vector3(-0.16f, 1.82f, 0.34f),
            new Vector3(0.12f, 0.18f, 0.03f), Color.black);
        MakePart("OjoDer", new Vector3(0.16f, 1.82f, 0.34f),
            new Vector3(0.12f, 0.18f, 0.03f), Color.black);
        // Gorra roja con visera hacia delante.
        MakePart("Gorra", new Vector3(0f, 2.12f, 0f),
            new Vector3(0.72f, 0.16f, 0.72f), new Color(0.9f, 0.15f, 0.15f));
        MakePart("Visera", new Vector3(0f, 2.05f, 0.5f),
            new Vector3(0.6f, 0.07f, 0.35f), new Color(0.9f, 0.15f, 0.15f));
        // Bracitos a los lados.
        MakePart("BrazoIzq", new Vector3(-0.52f, 0.95f, 0f),
            new Vector3(0.22f, 0.7f, 0.22f), cyan);
        MakePart("BrazoDer", new Vector3(0.52f, 0.95f, 0f),
            new Vector3(0.22f, 0.7f, 0.22f), cyan);
        _legL = MakePart("PiernaIzq", new Vector3(-0.22f, 0.15f, 0f),
            new Vector3(0.25f, 0.3f, 0.25f), new Color(0.1f, 0.2f, 0.7f)).transform;
        _legR = MakePart("PiernaDer", new Vector3(0.22f, 0.15f, 0f),
            new Vector3(0.25f, 0.3f, 0.25f), new Color(0.1f, 0.2f, 0.7f)).transform;
    }

    private GameObject MakePart(string name, Vector3 pos, Vector3 size,
        Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(_model, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        // CubitoSolido via Unlit: material seguro, nada rosado.
        go.GetComponent<Renderer>().material = GameManager.Unlit(color);
        Destroy(go.GetComponent<Collider>()); // no bloquear el disparo
        return go;
    }

    /// <summary>Camara detras y encima del heroe, suave y sin
    /// salir de la arena (no atraviesa los muros).</summary>
    private void PlaceCamera(bool snap)
    {
        Vector3 target = _body.position + Vector3.up * 1.5f;
        Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
        Vector3 desired = target - rot * Vector3.forward * 3.8f
                          + Vector3.up * 0.5f;
        float lim = GameManager.ArenaHalf + 0.2f;
        desired.x = Mathf.Clamp(desired.x, -lim, lim);
        desired.z = Mathf.Clamp(desired.z, -lim, lim);
        desired.y = Mathf.Max(desired.y, 0.5f);
        if (snap)
        {
            _camera.position = desired;
            _camera.rotation = rot;
        }
        else
        {
            float k = 1f - Mathf.Exp(-10f * Time.deltaTime);
            _camera.position = Vector3.Lerp(_camera.position, desired, k);
            _camera.rotation = Quaternion.Slerp(_camera.rotation, rot, k);
        }
    }

    private void Update()
    {
        if (MainMenu.IsOpen) return; // menu abierto: no moverse
        if (_body == null || _camera == null) return;
        var touches = InputCompat.GetTouches();
        // Siempre, aunque no haya dedos: asi se suelta el joystick.
        Vector2 moveInput = UpdateTouch(touches);
        if (touches.Count == 0) moveInput = UpdateEditor();

        Vector3 forward = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
        Vector3 move = (forward * moveInput.y + right * moveInput.x) *
                       (4f * Time.deltaTime);
        _body.position = new Vector3(
            Mathf.Clamp(_body.position.x + move.x,
                -GameManager.ArenaHalf, GameManager.ArenaHalf),
            0f,
            Mathf.Clamp(_body.position.z + move.z,
                -GameManager.ArenaHalf, GameManager.ArenaHalf));
        // El cuadrito mira hacia donde apunta la vista y camina
        // con las patitas cuando se mueve.
        _body.rotation = Quaternion.Euler(0f, _yaw, 0f);
        float speed = moveInput.magnitude;
        _walkPhase += Time.deltaTime * (4f + 8f * speed);
        float swing = Mathf.Sin(_walkPhase) * 35f * speed;
        if (_legL != null) _legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
        if (_legR != null) _legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        if (_model != null)
            _model.localPosition = Vector3.up *
                (Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.08f * speed);
        PlaceCamera(false);

        if (_tracer.enabled && Time.time > _tracerUntil)
            _tracer.enabled = false;
    }

    /// <summary>
    /// Input System solo guarda el ULTIMO estado de cada dedo: si en
    /// un mismo frame se apoya y se mueve, "empieza" no se llega a
    /// ver; si se levanta y otro dedo ocupa su sitio, tampoco se ve
    /// "termina"; y un dedo quieto repite "empieza" varios frames.
    /// Por eso aqui un dedo es nuevo si su id no estaba antes, y
    /// esta suelto si ya no aparece, sin depender de esas fases.
    /// </summary>
    private Vector2 UpdateTouch(List<InputCompat.TouchInfo> touches)
    {
        // Soltar primero joystick/mirada si su dedo ya no esta.
        if (!IsDown(touches, _joyTouchId))
        {
            _joyTouchId = -1;
            _joyValue = Vector2.zero;
        }
        if (!IsDown(touches, _lookTouchId)) _lookTouchId = -1;

        foreach (var t in touches)
        {
            bool down = t.Phase != 2;
            bool isNew = !_knownTouches.TryGetValue(t.Id, out bool wasDown) ||
                         (down && !wasDown);
            if (isNew) BeginTouch(t, down);
            if (!down) continue;

            if (t.Id == _joyTouchId)
            {
                Vector2 delta = (t.Position - _joyOrigin) /
                                (Screen.height * 0.16f);
                _joyValue = Vector2.ClampMagnitude(delta, 1f);
            }
            else if (t.Id == _lookTouchId)
            {
                Vector2 d = t.Position - _lookLast;
                _lookLast = t.Position;
                _yaw += d.x * 0.25f * MainMenu.LookSensitivity;
                _pitch = Mathf.Clamp(
                    _pitch - d.y * 0.25f * MainMenu.LookSensitivity,
                    -60f, 60f);
            }
        }

        _knownTouches.Clear();
        foreach (var t in touches) _knownTouches[t.Id] = t.Phase != 2;
        return _joyValue;
    }

    private void BeginTouch(InputCompat.TouchInfo t, bool down)
    {
        Vector2 start = t.StartPosition;
        bool fireZone = start.x > Screen.width * 0.72f &&
                        start.y < Screen.height * 0.38f;
        if (fireZone) Shoot(); // tambien un toque rapidisimo
        else if (!down) return;
        else if (start.x < Screen.width * 0.5f)
        {
            if (_joyTouchId >= 0) return;
            _joyTouchId = t.Id;
            _joyOrigin = start;
        }
        else if (_lookTouchId < 0)
        {
            _lookTouchId = t.Id;
            _lookLast = start;
        }
    }

    private static bool IsDown(List<InputCompat.TouchInfo> touches, int id)
    {
        foreach (var t in touches)
            if (t.Id == id && t.Phase != 2) return true;
        return false;
    }

    private Vector2 UpdateEditor()
    {
        Vector2 delta = InputCompat.MouseDelta();
        _yaw += delta.x * 2.5f;
        _pitch = Mathf.Clamp(_pitch - delta.y * 2.5f, -60f, 60f);
        if (InputCompat.FireDown()) Shoot();
        return InputCompat.MoveAxes();
    }

    private void Shoot()
    {
        Ray ray = new Ray(_camera.position, _camera.forward);
        Vector3 end = ray.origin + ray.direction * 30f;
        if (Physics.Raycast(ray, out RaycastHit hit, 30f))
        {
            end = hit.point;
            if (hit.transform.root.name == "JefeAvatar")
                _game.HeroShotBoss();
        }
        // El rayo sale de la manita del cuadrito, no de la camara.
        Vector3 start = _body.position + Vector3.up * 1.1f +
                        _body.right * 0.55f + _body.forward * 0.45f;
        _tracer.SetPosition(0, start);
        _tracer.SetPosition(1, end);
        _tracer.enabled = true;
        _tracerUntil = Time.time + 0.12f;
        // El rayo tambien viaja al jefe: sin esto solo se veia en
        // el movil y en Quest el disparo era invisible.
        _game.HeroShotTrace(start, end);
    }

    /// <summary>Anillo de choque donde el jefe aplasto (aviso visual).</summary>
    public void ShowSmash(Vector3 pos)
    {
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "Aplaston";
        ring.transform.position = new Vector3(pos.x, 0.06f, pos.z);
        ring.transform.localScale = new Vector3(
            GameManager.SmashRadius * 2f, 0.06f,
            GameManager.SmashRadius * 2f);
        ring.GetComponent<Renderer>().material =
            GameManager.Unlit(new Color(1f, 0.45f, 0.1f));
        Destroy(ring.GetComponent<Collider>());
        Destroy(ring, 0.45f);
    }

    private void OnGUI()
    {
        // Solo movil (heroe): nada de esto se dibuja en Quest.
        if (UnityEngine.XR.XRSettings.isDeviceActive) return;
        if (MainMenu.IsOpen) return; // el menu tapa el HUD
        float h = Screen.height;
        var big = new GUIStyle(GUI.skin.button) { fontSize = (int)(h * 0.045f) };
        GUI.color = new Color(1f, 0.3f, 0.2f, 0.95f);
        GUI.Button(new Rect(Screen.width * 0.74f, h * 0.62f,
            Screen.width * 0.23f, h * 0.32f), "DISPARO", big);
        GUI.color = Color.white;
        var cross = new GUIStyle(GUI.skin.label)
        { fontSize = (int)(h * 0.06f), alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(Screen.width / 2f - 30f, h / 2f - 30f, 60f, 60f),
            "+", cross);

        // Joystick: base grande siempre visible + palanca opaca.
        Vector2 basePos = _joyTouchId >= 0
            ? _joyOrigin
            : new Vector2(Screen.width * 0.16f, h * 0.22f);
        float baseR = h * 0.16f;
        GUI.color = new Color(1f, 1f, 1f, 0.35f);
        GUI.Box(new Rect(basePos.x - baseR, h - basePos.y - baseR,
            baseR * 2f, baseR * 2f), "");
        Vector2 knob = basePos + _joyValue * baseR * 0.7f;
        float knobR = h * 0.07f;
        GUI.color = new Color(0.1f, 0.8f, 1f, 0.95f);
        GUI.Box(new Rect(knob.x - knobR, h - knob.y - knobR,
            knobR * 2f, knobR * 2f), "");
        GUI.color = Color.white;
    }
}
