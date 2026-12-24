using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Menu de inicio de Cubitos Rebeldes (rama nico/menu-inicio).
///
/// Es lo primero que se ve al abrir, en movil y en Quest:
///   JUGAR    -> empieza la partida tal como funciona hoy
///               (movil heroe / Quest jefe, misma WiFi).
///   OPCIONES -> sensibilidad de mirada del movil (real, se
///               guarda) + aviso de misma WiFi + VOLVER.
///   SALIR    -> cierra la aplicacion.
///
/// Movil/Editor: botones tactiles grandes con OnGUI (sin Canvas
/// ni materiales: nada puede salir magenta).
/// Quest: panel 3D inmersivo delante del jefe, sin ventana 2D.
/// Se apunta con el mando: linea laser desde cada mano con un
/// punto donde toca el panel, como el menu original de Quest;
/// el boton apuntado se ilumina y el gatillo de esa mano lo
/// pulsa. Si ningun mando apunta al panel, queda el respaldo
/// de mirar el boton y pulsar cualquier gatillo. Los textos
/// son TextMesh (fuente
/// por defecto, siempre en la build) y las placas usan el
/// material Sprites/Default sin luz, el mismo que arreglo el
/// laser amarillo; si ese shader no estuviera, se cae al
/// material por defecto de primitiva sin romper nada.
///
/// Mientras el menu esta abierto (IsOpen), GameManager no pasa
/// a Playing ni acepta disparos/aplastones, y el heroe no se
/// mueve. La conexion LAN si arranca, para que al dar JUGAR
/// en los dos aparatos la partida empiece sin esperar.
/// </summary>
public class MainMenu : MonoBehaviour
{
    /// <summary>True mientras el menu tapa el juego.</summary>
    public static bool IsOpen { get; private set; } = true;

    /// <summary>Sensibilidad de mirada del movil (0.5 a 2).</summary>
    public static float LookSensitivity { get; private set; } = 1f;

    private GameManager _game;
    private bool _options;          // pantalla de opciones
    private bool _vrBuilt;          // panel 3D ya creado
    private bool _vrPlaced;         // panel ya puesto delante
    private float _bossSince = -1f; // cuando se supo el rol jefe
    private GameObject _vrRoot;
    private Transform _bossDecor, _heroDecor;
    private TextMesh _vrInfo;
    // Punteros laser de los mandos (solo con el menu abierto).
    private LineRenderer _laserL, _laserR;
    private GameObject _dotL, _dotR;
    private bool _prevTriggerL, _prevTriggerR;

    private struct VrButton
    {
        public string Label;
        public Color Color;
        public System.Action Action;
        public GameObject Plate;
        public Renderer PlateRenderer;
        public float LocalY;
    }
    private readonly List<VrButton> _vrButtons = new List<VrButton>();
    private const float BtnW = 1.9f, BtnH = 0.42f;

    public void Init(GameManager game)
    {
        _game = game;
        IsOpen = true;
        _options = false;
        LookSensitivity = Mathf.Clamp(
            PlayerPrefs.GetFloat("sensibilidadMirada", 1f), 0.5f, 2f);
    }

    // ---------- Acciones ----------

    private void Play()
    {
        IsOpen = false;
        if (_vrRoot != null) Destroy(_vrRoot);
        _vrRoot = null;
        DestroyPointers(); // en partida el laser no estorba
        enabled = false; // el menu ya no pinta ni escucha
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        Debug.Log("SALIR: en el Editor no se cierra; en el movil/Quest si.");
#else
        Application.Quit();
#endif
    }

    private void SetSensitivity(float value)
    {
        LookSensitivity = Mathf.Clamp(value, 0.5f, 2f);
        PlayerPrefs.SetFloat("sensibilidadMirada", LookSensitivity);
        PlayerPrefs.Save();
        RefreshVrInfo();
    }

    // ---------- Bucle ----------

    private void Update()
    {
        if (!IsOpen || _game == null) return;
        bool vr = XRSettings.isDeviceActive &&
                  _game.MyRole == GameManager.Role.Boss;
        if (!vr) return; // en movil manda OnGUI

        if (!_vrBuilt) BuildVrPanel();
        if (!_vrPlaced)
        {
            if (_bossSince < 0f) _bossSince = Time.unscaledTime;
            // Dar un respiro a que la camara XR coja la pose real.
            if (Time.unscaledTime - _bossSince > 0.8f) PlaceVrPanel();
            return;
        }

        // Cubitos decorativos flotando un poco.
        float bob = Mathf.Sin(Time.unscaledTime * 2f) * 0.05f;
        if (_bossDecor != null)
            _bossDecor.localPosition = new Vector3(-1.45f, 0.15f + bob, 0f);
        if (_heroDecor != null)
            _heroDecor.localPosition = new Vector3(1.45f, -0.25f - bob, 0f);

        // Puntero laser de cada mando: linea + punto en el panel.
        // El boton que apunta un mando se ilumina y el gatillo de
        // ESA mano lo pulsa. Si ningun mando toca el panel, vale
        // el respaldo de antes: mirar el boton + cualquier gatillo.
        EnsurePointers();
        int hoverL = UpdatePointer(true);
        int hoverR = UpdatePointer(false);
        int hovered = hoverR >= 0 ? hoverR : hoverL;
        bool pointerActive = hovered >= 0;
        if (!pointerActive) hovered = GazeButton();
        for (int i = 0; i < _vrButtons.Count; i++)
        {
            var b = _vrButtons[i];
            if (b.PlateRenderer != null)
                b.PlateRenderer.material.color =
                    i == hovered ? Color.Lerp(b.Color, Color.white, 0.45f)
                                 : b.Color;
            if (b.Plate != null)
                b.Plate.transform.localScale = new Vector3(
                    BtnW, BtnH, 0.06f) * (i == hovered ? 1.07f : 1f);
        }
        bool trigL = HandTrigger(XRNode.LeftHand);
        bool trigR = HandTrigger(XRNode.RightHand);
        bool pressed;
        if (hoverR >= 0) pressed = trigR && !_prevTriggerR;
        else if (hoverL >= 0) pressed = trigL && !_prevTriggerL;
        else pressed = (trigL && !_prevTriggerL) ||
                       (trigR && !_prevTriggerR);
        _prevTriggerL = trigL;
        _prevTriggerR = trigR;
        if (pressed && hovered >= 0)
            _vrButtons[hovered].Action?.Invoke();
    }

    private static bool HandTrigger(XRNode node)
    {
        var dev = InputDevices.GetDeviceAtXRNode(node);
        if (!dev.isValid) return false;
        if (dev.TryGetFeatureValue(CommonUsages.triggerButton,
                out bool t) && t)
            return true;
        return dev.TryGetFeatureValue(CommonUsages.primaryButton,
            out bool p) && p;
    }

    private void EnsurePointers()
    {
        if (_laserL != null) return;
        _laserL = MakeLaser("PunteroIzq", out _dotL);
        _laserR = MakeLaser("PunteroDer", out _dotR);
    }

    private static LineRenderer MakeLaser(string name, out GameObject dot)
    {
        var go = new GameObject(name);
        var line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.startWidth = 0.012f;
        line.endWidth = 0.006f;
        // Amarillo claro sin luz, material seguro (nada rosado).
        line.material = PlateMaterial(new Color(1f, 0.9f, 0.25f));
        line.startColor = line.endColor = new Color(1f, 0.9f, 0.25f);
        line.enabled = false;
        dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dot.name = name + "Punto";
        dot.transform.localScale = Vector3.one * 0.045f;
        dot.GetComponent<Renderer>().material =
            PlateMaterial(new Color(1f, 0.95f, 0.4f));
        Destroy(dot.GetComponent<Collider>());
        dot.SetActive(false);
        return line;
    }

    private void DestroyPointers()
    {
        if (_laserL != null) Destroy(_laserL.gameObject);
        if (_laserR != null) Destroy(_laserR.gameObject);
        if (_dotL != null) Destroy(_dotL);
        if (_dotR != null) Destroy(_dotR);
        _laserL = _laserR = null;
        _dotL = _dotR = null;
    }

    /// <summary>Dibuja el laser de una mano y devuelve el boton
    /// apuntado, o -1 si el rayo no toca ningun boton. El punto
    /// se ve donde el rayo toca el panel, aunque sea fuera de
    /// los botones, para saber donde se esta senalando.</summary>
    private int UpdatePointer(bool left)
    {
        var line = left ? _laserL : _laserR;
        var dot = left ? _dotL : _dotR;
        var boss = _game != null ? _game.Boss : null;
        bool tracked = boss != null &&
            (left ? boss.LeftTracked : boss.RightTracked);
        if (line == null || !tracked || _vrRoot == null)
        {
            if (line != null) line.enabled = false;
            if (dot != null) dot.SetActive(false);
            return -1;
        }
        Vector3 origin = left ? boss.HandLPos : boss.HandRPos;
        Quaternion rot = left ? boss.HandLRot : boss.HandRRot;
        Vector3 dir = rot * Vector3.forward;
        Vector3 start = origin + dir * 0.12f;

        // Interseccion con el plano del panel (z local = 0.06,
        // justo delante de las placas), matematica pura.
        Vector3 o = _vrRoot.transform.InverseTransformPoint(start);
        Vector3 d = _vrRoot.transform.InverseTransformDirection(dir);
        int hovered = -1;
        Vector3 end = start + dir * 3.5f;
        bool onPanel = false;
        if (Mathf.Abs(d.z) > 0.0001f)
        {
            float t = (0.06f - o.z) / d.z;
            if (t > 0f)
            {
                Vector3 hit = o + d * t;
                if (Mathf.Abs(hit.x) <= 1.35f &&
                    Mathf.Abs(hit.y) <= 1.25f)
                {
                    onPanel = true;
                    end = _vrRoot.transform.TransformPoint(hit);
                    for (int i = 0; i < _vrButtons.Count; i++)
                    {
                        if (Mathf.Abs(hit.x) <= BtnW * 0.5f &&
                            Mathf.Abs(hit.y - _vrButtons[i].LocalY)
                                <= BtnH * 0.5f)
                            hovered = i;
                    }
                }
            }
        }
        line.enabled = true;
        line.SetPosition(0, start);
        line.SetPosition(1, end);
        dot.SetActive(onPanel);
        if (onPanel) dot.transform.position = end;
        return hovered;
    }

    /// <summary>Boton mirado por la camara, o -1. Matematica pura,
    /// sin colliders (los de primitivas pueden faltar en la APK).</summary>
    private int GazeButton()
    {
        var cam = Camera.main;
        if (cam == null || _vrRoot == null) return -1;
        Vector3 o = _vrRoot.transform.InverseTransformPoint(cam.transform.position);
        Vector3 d = _vrRoot.transform.InverseTransformDirection(cam.transform.forward);
        if (Mathf.Abs(d.z) < 0.0001f) return -1;
        float t = -o.z / d.z;
        if (t < 0f) return -1;
        Vector3 hit = o + d * t;
        for (int i = 0; i < _vrButtons.Count; i++)
        {
            if (Mathf.Abs(hit.x) <= BtnW * 0.5f &&
                Mathf.Abs(hit.y - _vrButtons[i].LocalY) <= BtnH * 0.5f)
                return i;
        }
        return -1;
    }

    // ---------- Panel 3D (Quest) ----------

    private static Material _spriteMat;
    private static Material PlateMaterial(Color color)
    {
        // Sprites/Default: sin luz, colores tal cual, y es el
        // material que si entra en la APK (laser amarillo).
        // Nada de Shader.Find de shaders que puedan no ir.
        if (_spriteMat == null)
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader != null) _spriteMat = new Material(shader);
        }
        if (_spriteMat != null)
        {
            var m = new Material(_spriteMat);
            m.color = color;
            return m;
        }
        // Respaldo: material por defecto de primitiva con color.
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var mat = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
        Destroy(tmp);
        mat.color = color;
        return mat;
    }

    private void BuildVrPanel()
    {
        _vrBuilt = true;
        _vrRoot = new GameObject("MenuInicioVR");
        // Fondo del panel.
        var back = MakePlate(_vrRoot.transform, new Vector3(0f, 0f, -0.05f),
            new Vector3(2.7f, 2.5f, 0.05f), new Color(0.08f, 0.12f, 0.35f, 0.92f));
        back.name = "FondoMenu";
        MakeText(_vrRoot.transform, "CUBITOS\nREBELDES",
            new Vector3(0f, 0.92f, 0.02f), 0.62f, Color.white);
        _vrInfo = MakeText(_vrRoot.transform, "Sensibilidad: 1.00\nMisma WiFi",
            new Vector3(0f, -1.08f, 0.02f), 0.3f,
            new Color(0.85f, 0.9f, 1f));
        _bossDecor = BuildDecorCubito(_vrRoot.transform,
            new Vector3(-1.45f, 0.15f, 0f), Color.white, true);
        _heroDecor = BuildDecorCubito(_vrRoot.transform,
            new Vector3(1.45f, -0.25f, 0f),
            new Color(0.05f, 0.75f, 0.95f), false);
        BuildVrButtons();
        RefreshVrInfo();
    }

    private void PlaceVrPanel()
    {
        var cam = Camera.main;
        if (cam == null || _vrRoot == null) return;
        Vector3 head = cam.transform.position;
        Vector3 fwd = cam.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
        fwd.Normalize();
        _vrRoot.transform.position =
            head + fwd * 2.6f + Vector3.up * (1.5f - head.y);
        // El frente del texto mira al jefe.
        _vrRoot.transform.LookAt(new Vector3(head.x, 1.5f, head.z));
        _vrPlaced = true;
    }

    private void BuildVrButtons()
    {
        foreach (var b in _vrButtons)
        {
            if (b.Plate != null) Destroy(b.Plate);
            var old = _vrRoot.transform.Find("Texto" + b.Label);
            if (old != null) Destroy(old.gameObject);
        }
        _vrButtons.Clear();

        var defs = _options
            ? new[]
              {
                  ("SENSIBILIDAD  -", new Color(0.15f, 0.55f, 0.95f),
                      (System.Action)(() => SetSensitivity(LookSensitivity - 0.25f))),
                  ("SENSIBILIDAD  +", new Color(0.15f, 0.55f, 0.95f),
                      (System.Action)(() => SetSensitivity(LookSensitivity + 0.25f))),
                  ("VOLVER", new Color(0.45f, 0.45f, 0.5f),
                      (System.Action)(() => { _options = false; BuildVrButtons(); RefreshVrInfo(); })),
              }
            : new[]
              {
                  ("JUGAR", new Color(0.15f, 0.75f, 0.3f),
                      (System.Action)Play),
                  ("OPCIONES", new Color(0.95f, 0.55f, 0.1f),
                      (System.Action)(() => { _options = true; BuildVrButtons(); RefreshVrInfo(); })),
                  ("SALIR", new Color(0.85f, 0.2f, 0.2f),
                      (System.Action)QuitGame),
              };

        for (int i = 0; i < defs.Length; i++)
        {
            float y = 0.28f - i * 0.58f;
            var plate = MakePlate(_vrRoot.transform, new Vector3(0f, y, 0f),
                new Vector3(BtnW, BtnH, 0.06f), defs[i].Item2);
            plate.name = "Boton" + defs[i].Item1;
            var label = MakeText(_vrRoot.transform, defs[i].Item1,
                new Vector3(0f, y, 0.05f), 0.2f, Color.white);
            label.gameObject.name = "Texto" + defs[i].Item1;
            _vrButtons.Add(new VrButton
            {
                Label = defs[i].Item1,
                Color = defs[i].Item2,
                Action = defs[i].Item3,
                Plate = plate,
                PlateRenderer = plate.GetComponent<Renderer>(),
                LocalY = y,
            });
        }
    }

    private void RefreshVrInfo()
    {
        if (_vrInfo == null) return;
        _vrInfo.text = _options
            ? $"Sensibilidad: {LookSensitivity:0.00}\nMisma WiFi en movil y Quest"
            : "Apunta con el mando y pulsa el gatillo";
    }

    private static GameObject MakePlate(Transform parent, Vector3 localPos,
        Vector3 size, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().material = PlateMaterial(color);
        Destroy(go.GetComponent<Collider>());
        return go;
    }

    /// <summary>Texto 3D autoajustado a una altura real en metros:
    /// se mide el TextMesh y se escala, para que no dependa de
    /// la relacion characterSize/fontSize.</summary>
    private static TextMesh MakeText(Transform parent, string text,
        Vector3 localPos, float targetHeight, Color color)
    {
        var go = new GameObject("TextoMenu");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        // El panel mira al jefe con LookAt (+Z hacia el), pero un
        // TextMesh se lee desde su lado -Z: sin este giro de 180
        // los textos del menu se verian en espejo en Quest.
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var tm = go.AddComponent<TextMesh>();
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.characterSize = 0.1f;
        tm.fontSize = 64;
        tm.color = color;
        tm.text = text;
        float h = tm.GetComponent<Renderer>().bounds.size.y;
        if (h > 0.001f)
        {
            float k = targetHeight / h;
            go.transform.localScale = Vector3.one * k;
        }
        return tm;
    }

    /// <summary>Cuadrito chistoso: cuerpo, ojos y patitas.
    /// Jefe blanco con corona; heroe de color.</summary>
    private static Transform BuildDecorCubito(Transform parent, Vector3 pos,
        Color body, bool crown)
    {
        var root = new GameObject(crown ? "JefeMenu" : "HeroeMenu");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = pos;
        MakePlate(root.transform, Vector3.zero,
            new Vector3(0.55f, 0.65f, 0.4f), body);
        MakePlate(root.transform, new Vector3(-0.13f, 0.1f, 0.21f),
            new Vector3(0.09f, 0.14f, 0.02f), Color.black);
        MakePlate(root.transform, new Vector3(0.13f, 0.1f, 0.21f),
            new Vector3(0.09f, 0.14f, 0.02f), Color.black);
        MakePlate(root.transform, new Vector3(-0.16f, -0.42f, 0f),
            new Vector3(0.16f, 0.2f, 0.2f), new Color(0.1f, 0.2f, 0.7f));
        MakePlate(root.transform, new Vector3(0.16f, -0.42f, 0f),
            new Vector3(0.16f, 0.2f, 0.2f), new Color(0.1f, 0.2f, 0.7f));
        if (crown)
            MakePlate(root.transform, new Vector3(0f, 0.45f, 0f),
                new Vector3(0.45f, 0.18f, 0.4f), new Color(1f, 0.85f, 0.1f));
        return root.transform;
    }

    // ---------- Menu movil / Editor (OnGUI, nunca en VR) ----------

    private void OnGUI()
    {
        if (!IsOpen) return;
        if (XRSettings.isDeviceActive) return; // en Quest, panel 3D
        float w = Screen.width, h = Screen.height;

        GUI.color = new Color(0.08f, 0.12f, 0.35f, 0.97f);
        GUI.Box(new Rect(0, 0, w, h), "");
        GUI.color = Color.white;

        var title = new GUIStyle(GUI.skin.label)
        {
            fontSize = (int)Mathf.Min(h * 0.075f, w * 0.055f),
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
        };
        GUI.Label(new Rect(0, h * 0.04f, w, h * 0.2f),
            "CUBITOS REBELDES", title);

        DrawCubito2D(w * 0.16f, h * 0.3f, h * 0.13f, Color.white, true);
        DrawCubito2D(w * 0.84f, h * 0.3f, h * 0.13f,
            new Color(0.05f, 0.75f, 0.95f), false);

        var btn = new GUIStyle(GUI.skin.button)
        {
            fontSize = (int)(h * 0.05f),
            fontStyle = FontStyle.Bold,
        };
        float bw = Mathf.Min(w * 0.62f, h * 0.9f), bh = h * 0.13f;
        float bx = (w - bw) * 0.5f;

        if (!_options)
        {
            GUI.color = new Color(0.15f, 0.75f, 0.3f);
            if (GUI.Button(new Rect(bx, h * 0.42f, bw, bh), "JUGAR", btn))
                Play();
            GUI.color = new Color(0.95f, 0.55f, 0.1f);
            if (GUI.Button(new Rect(bx, h * 0.58f, bw, bh), "OPCIONES", btn))
                _options = true;
            GUI.color = new Color(0.85f, 0.2f, 0.2f);
            if (GUI.Button(new Rect(bx, h * 0.74f, bw, bh), "SALIR", btn))
                QuitGame();
            GUI.color = Color.white;
        }
        else
        {
            var label = new GUIStyle(GUI.skin.label)
            {
                fontSize = (int)(h * 0.04f),
                alignment = TextAnchor.MiddleCenter,
            };
            GUI.Label(new Rect(0, h * 0.4f, w, h * 0.08f),
                $"Sensibilidad de mirada: {LookSensitivity:0.00}", label);
            float newSens = GUI.HorizontalSlider(
                new Rect(bx, h * 0.5f, bw, h * 0.06f),
                LookSensitivity, 0.5f, 2f);
            if (Mathf.Abs(newSens - LookSensitivity) > 0.001f)
                SetSensitivity(newSens);
            GUI.Label(new Rect(0, h * 0.58f, w, h * 0.08f),
                "Movil y Quest en la misma WiFi", label);
            GUI.color = new Color(0.45f, 0.45f, 0.5f);
            if (GUI.Button(new Rect(bx, h * 0.72f, bw, bh), "VOLVER", btn))
                _options = false;
            GUI.color = Color.white;
        }
    }

    private static void DrawCubito2D(float cx, float cy, float size,
        Color body, bool crown)
    {
        GUI.color = body;
        GUI.Box(new Rect(cx - size * 0.5f, cy - size * 0.5f, size, size * 1.1f), "");
        GUI.color = Color.black;
        float eye = size * 0.14f;
        GUI.Box(new Rect(cx - size * 0.28f, cy - size * 0.18f, eye, eye * 1.5f), "");
        GUI.Box(new Rect(cx + size * 0.14f, cy - size * 0.18f, eye, eye * 1.5f), "");
        GUI.color = new Color(0.1f, 0.2f, 0.7f);
        GUI.Box(new Rect(cx - size * 0.38f, cy + size * 0.6f, size * 0.28f, size * 0.3f), "");
        GUI.Box(new Rect(cx + size * 0.1f, cy + size * 0.6f, size * 0.28f, size * 0.3f), "");
        if (crown)
        {
            GUI.color = new Color(1f, 0.85f, 0.1f);
            GUI.Box(new Rect(cx - size * 0.4f, cy - size * 0.85f, size * 0.8f, size * 0.3f), "");
        }
        GUI.color = Color.white;
    }
}
