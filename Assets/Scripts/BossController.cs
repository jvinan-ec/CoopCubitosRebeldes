using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Jefe en Quest: camara seguida por el visor (TrackedPoseDriver si
/// esta el Input System nuevo; si no, pose XR manual) y manos
/// GRANDES rojas visibles siguiendo los mandos por
/// UnityEngine.XR.InputDevices (funciona con OpenXR y con el
/// perfil Meta Quest Touch Plus).
/// Ataque: gatillo (o boton principal) de cualquier mando, o golpe
/// rapido de la mano hacia abajo. Si un mando aun no da pose, su
/// mano se dibuja delante de la camara para que nunca parezca que
/// no tienes manos.
/// En el Editor sin XR: raton para mirar, WASD, Espacio aplasta.
/// </summary>
public class BossController : MonoBehaviour
{
    public Vector3 HeadPos { get; private set; } = new Vector3(0, 1.7f, -4);
    public Vector3 HandLPos { get; private set; } = new Vector3(-0.4f, 1.2f, -3.4f);
    public Vector3 HandRPos { get; private set; } = new Vector3(0.4f, 1.2f, -3.4f);
    public bool TriggerPressed { get; private set; }
    public bool LeftTracked { get; private set; }
    public bool RightTracked { get; private set; }

    private GameManager _game;
    private Transform _rig, _camera, _handL, _handR;
    private Vector3 _prevHandL, _prevHandR;
    private bool _prevTriggerL, _prevTriggerR;
    private bool _hasPoseDriver;
    private float _editorYaw;

    public void Init(GameManager game)
    {
        _game = game;

        _rig = new GameObject("JefeRig").transform;
        _rig.position = new Vector3(0f, 0f, -4f);

        var camGo = new GameObject("JefeCamara");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.45f, 0.75f, 0.95f); // cielo claro
        camGo.AddComponent<AudioListener>();
#if ENABLE_INPUT_SYSTEM
        // Con el Input System nuevo, este componente mueve la camara
        // con el visor. Sin el, en Quest puedes quedarte como una
        // cabeza fija mirando una ventana.
        camGo.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
        _hasPoseDriver = true;
#endif
        _camera = camGo.transform;
        _camera.SetParent(_rig, false);
        _camera.localPosition = new Vector3(0f, 1.7f, 0f);

        _handL = MakeHand("ManoIzqLocal");
        _handR = MakeHand("ManoDerLocal");
        _handL.localPosition = new Vector3(-0.4f, 1.2f, 0.6f);
        _handR.localPosition = new Vector3(0.4f, 1.2f, 0.6f);
        _prevHandL = HandLPos;
        _prevHandR = HandRPos;
    }

    private Transform MakeHand(string name)
    {
        // Mano de jefe: esfera roja grande + dedos, imposible de perder.
        var root = new GameObject(name).transform;
        root.SetParent(_rig, false);
        var red = new Color(0.9f, 0.15f, 0.15f);
        AddBall(root, Vector3.zero, 0.5f, red);
        AddBall(root, new Vector3(-0.16f, 0.05f, 0.28f), 0.18f, red);
        AddBall(root, new Vector3(0f, 0.08f, 0.32f), 0.18f, red);
        AddBall(root, new Vector3(0.16f, 0.05f, 0.28f), 0.18f, red);
        AddBall(root, new Vector3(0f, 0.18f, -0.1f), 0.22f,
            new Color(1f, 0.85f, 0.2f)); // pulsera amarilla
        return root;
    }

    private static void AddBall(Transform parent, Vector3 localPos,
        float diameter, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one * diameter;
        go.GetComponent<Renderer>().material.color = color;
        Destroy(go.GetComponent<Collider>());
    }

    private void Update()
    {
        TriggerPressed = false;
        if (XRSettings.isDeviceActive) UpdateXr();
        else UpdateEditorFallback();
        DetectSmash();
    }

    private void UpdateXr()
    {
        if (!_hasPoseDriver)
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (head.TryGetFeatureValue(CommonUsages.devicePosition, out var hp))
                _camera.localPosition = hp;
            if (head.TryGetFeatureValue(CommonUsages.deviceRotation, out var hr))
                _camera.localRotation = hr;
        }
        LeftTracked = UpdateHand(XRNode.LeftHand, _handL, true, ref _prevTriggerL);
        RightTracked = UpdateHand(XRNode.RightHand, _handR, false, ref _prevTriggerR);
        HeadPos = _camera.position;
        HandLPos = _handL.position;
        HandRPos = _handR.position;
    }

    private bool UpdateHand(XRNode node, Transform hand, bool isLeft,
        ref bool prevTrigger)
    {
        var device = InputDevices.GetDeviceAtXRNode(node);
        // Sin cortocircuito &&: si el mando no es valido, el out no
        // se ejecuta y 'pos' quedaria sin asignar (error CS0165).
        Vector3 pos = Vector3.zero;
        bool tracked = device.isValid &&
            device.TryGetFeatureValue(CommonUsages.devicePosition, out pos);
        if (tracked)
        {
            hand.localPosition = pos;
            if (device.TryGetFeatureValue(CommonUsages.deviceRotation, out var rot))
                hand.localRotation = rot;
        }
        else
        {
            // Sin pose todavia: mano visible delante de ti, no en el suelo.
            Vector3 inFront = _camera.TransformPoint(
                new Vector3(isLeft ? -0.45f : 0.45f, -0.35f, 0.8f));
            hand.position = inFront;
            hand.rotation = _camera.rotation;
        }

        bool trigger = false;
        if (device.isValid)
        {
            if (device.TryGetFeatureValue(CommonUsages.triggerButton, out bool t) && t)
                trigger = true;
            if (device.TryGetFeatureValue(CommonUsages.primaryButton, out bool b) && b)
                trigger = true;
            if (device.TryGetFeatureValue(CommonUsages.trigger, out float axis) && axis > 0.6f)
                trigger = true;
        }
        if (trigger && !prevTrigger) // solo al apretar, no en bucle
        {
            TriggerPressed = true;
            _game.BossSmash(hand.position);
        }
        prevTrigger = trigger;
        return tracked;
    }

    private void UpdateEditorFallback()
    {
        Vector2 delta = InputCompat.MouseDelta();
        _editorYaw += delta.x * 2.5f;
        Vector2 axes = InputCompat.MoveAxes();
        Vector3 move = new Vector3(axes.x, 0f, axes.y);
        _rig.position += Quaternion.Euler(0f, _editorYaw, 0f) * move *
                         (3f * Time.deltaTime);
        _rig.position = new Vector3(
            Mathf.Clamp(_rig.position.x, -GameManager.ArenaHalf,
                GameManager.ArenaHalf),
            0f,
            Mathf.Clamp(_rig.position.z, -GameManager.ArenaHalf,
                GameManager.ArenaHalf));
        _camera.localRotation = Quaternion.Euler(0f, _editorYaw, 0f);
        _handL.localPosition = new Vector3(-0.5f, 1.1f, 0.7f);
        _handR.localPosition = new Vector3(0.5f, 1.1f, 0.7f);
        HeadPos = _camera.position;
        HandLPos = _handL.position;
        HandRPos = _handR.position;
        if (InputCompat.SpaceDown())
        {
            TriggerPressed = true;
            _game.BossSmash(HandRPos);
        }
    }

    private void DetectSmash()
    {
        if (!XRSettings.isDeviceActive) return;
        CheckHandSmash(HandLPos, ref _prevHandL);
        CheckHandSmash(HandRPos, ref _prevHandR);
    }

    private void CheckHandSmash(Vector3 pos, ref Vector3 prev)
    {
        float dt = Mathf.Max(Time.deltaTime, 0.001f);
        float vy = (pos.y - prev.y) / dt;
        if (vy < -2.2f && pos.y < 1.2f)
            _game.BossSmash(pos);
        prev = pos;
    }
}
