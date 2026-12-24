using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using XrCommonUsages = UnityEngine.XR.CommonUsages;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
#endif

/// <summary>
/// Jefe en Quest (arreglo 2026-12-23, segunda prueba real):
/// - Camara XR estereo: una sola camara, stereoTargetEye=Both,
///   near 0.03 / far 100, SIN FOV manual (lo pone el visor).
///   TrackedPoseDriver con acciones EXPLICITAS a
///   <XRHMD>/centerEyePosition|Rotation (antes se anadia sin
///   configurar y podia no seguir la cabeza: profundidad fatal).
///   Ademas se aplica la pose de cabeza de InputDevices si llega.
/// - Origen de tracking: se pide Floor; si el origen es "device"
///   (cabeza a y~0) el rig se levanta 1.55 m para no estar a ras
///   de suelo (eso tambien destroza la profundidad/escala).
/// - Manos ROJAS de verdad: material Unlit/Color (el Standard con
///   luz fuerte + Gamma lavaba el rojo a rosa), tamano moderado.
/// - Pose de mandos por DOS vias: UnityEngine.XR.InputDevices
///   (XRNode) y UnityEngine.InputSystem XRController
///   (leftHand/rightHand). Si ninguna da pose, la mano se ve
///   delante y el cartel dice MANDOS SIN POSE (diagnostico).
///   OJO: sin el perfil "Meta Quest Touch Plus" en OpenXR
///   Interaction Profiles los mandos NO dan pose; ese ajuste es
///   local del PC y no viaja en el repo.
/// - Gatillo/boton principal = aplaston con anillo naranja.
/// En el Editor sin XR: raton para mirar, WASD, Espacio aplasta.
/// </summary>
public class BossController : MonoBehaviour
{
    public Vector3 HeadPos { get; private set; } = new Vector3(0, 1.7f, -4);
    public Vector3 HandLPos { get; private set; } = new Vector3(-0.4f, 1.2f, -3.4f);
    public Vector3 HandRPos { get; private set; } = new Vector3(0.4f, 1.2f, -3.4f);
    // Rotacion mundial de cada mando: la usa el puntero laser
    // del menu (MainMenu) para saber hacia donde apunta.
    public Quaternion HandLRot { get; private set; } = Quaternion.identity;
    public Quaternion HandRRot { get; private set; } = Quaternion.identity;
    public bool TriggerPressed { get; private set; }
    public bool LeftTracked { get; private set; }
    public bool RightTracked { get; private set; }
    public string Diag { get; private set; } = "MANDOS: ...";

    private GameManager _game;
    private Transform _rig, _camera, _handL, _handR;
    private Vector3 _prevHandL, _prevHandR;
    private bool _prevTriggerL, _prevTriggerR;
    private float _editorYaw;
    private float _nextOriginTry;

    public void Init(GameManager game)
    {
        _game = game;

        _rig = new GameObject("JefeRig").transform;
        _rig.position = new Vector3(0f, 0f, -4f);
        _rig.localScale = Vector3.one; // 1 unidad = 1 metro

        var camGo = new GameObject("JefeCamara");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 100f;
        cam.stereoTargetEye = StereoTargetEyeMask.Both;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.45f, 0.75f, 0.95f);
        // Sin tocar fieldOfView: en VR lo manda el visor (OpenXR).
        camGo.AddComponent<AudioListener>();
#if ENABLE_INPUT_SYSTEM
        var driver = camGo.AddComponent<TrackedPoseDriver>();
        driver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
        driver.positionInput = new InputActionProperty(new InputAction(
            "HeadPosition", binding: "<XRHMD>/centerEyePosition",
            expectedControlType: "Vector3"));
        driver.rotationInput = new InputActionProperty(new InputAction(
            "HeadRotation", binding: "<XRHMD>/centerEyeRotation",
            expectedControlType: "Quaternion"));
        if (driver.positionInput.action != null)
            driver.positionInput.action.Enable();
        if (driver.rotationInput.action != null)
            driver.rotationInput.action.Enable();
#endif
        _camera = camGo.transform;
        _camera.SetParent(_rig, false);
        _camera.localPosition = new Vector3(0f, 1.6f, 0f);
        _camera.localScale = Vector3.one;

        _handL = MakeHand("ManoIzqLocal");
        _handR = MakeHand("ManoDerLocal");
        _handL.localPosition = new Vector3(-0.35f, 1.2f, 0.55f);
        _handR.localPosition = new Vector3(0.35f, 1.2f, 0.55f);
        _prevHandL = HandLPos;
        _prevHandR = HandRPos;
        TryFloorOrigin();
    }

    private static void TryFloorOrigin()
    {
        var subsystems = new List<XRInputSubsystem>();
        SubsystemManager.GetSubsystems(subsystems);
        foreach (var s in subsystems)
        {
            if (s != null && s.running)
                s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
        }
    }

    private Transform MakeHand(string name)
    {
        var root = new GameObject(name).transform;
        root.SetParent(_rig, false);
        root.localScale = Vector3.one;
        var red = new Color(0.85f, 0.02f, 0.02f); // rojo solido
        AddBall(root, Vector3.zero, 0.30f, red);
        AddBall(root, new Vector3(-0.10f, 0.04f, 0.17f), 0.11f, red);
        AddBall(root, new Vector3(0f, 0.06f, 0.19f), 0.11f, red);
        AddBall(root, new Vector3(0.10f, 0.04f, 0.17f), 0.11f, red);
        AddBall(root, new Vector3(0f, 0.13f, -0.06f), 0.14f,
            new Color(1f, 0.8f, 0.1f)); // pulsera amarilla
        return root;
    }

    private static void AddBall(Transform parent, Vector3 localPos,
        float diameter, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one * diameter;
        go.GetComponent<Renderer>().material = GameManager.Unlit(color);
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
        if (Time.time >= _nextOriginTry)
        {
            _nextOriginTry = Time.time + 2f;
            TryFloorOrigin();
        }
        // Pose de cabeza tambien por InputDevices (respaldo del
        // TrackedPoseDriver; ambas leen la misma fuente OpenXR).
        var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        Vector3 hp = Vector3.zero;
        bool headTracked = head.isValid &&
            head.TryGetFeatureValue(XrCommonUsages.devicePosition, out hp);
        if (headTracked)
        {
            _camera.localPosition = hp;
            if (head.TryGetFeatureValue(XrCommonUsages.deviceRotation,
                    out var hr))
                _camera.localRotation = hr;
        }
        // Origen "device" (cabeza cerca de y=0): levantar el rig
        // para no ver el mundo desde el suelo. Con origen Floor
        // la cabeza va a ~1.6 y el rig queda a 0.
        float camY = _camera.localPosition.y;
        _rig.position = new Vector3(0f,
            camY < 0.4f ? 1.55f : 0f, -4f);

        LeftTracked = UpdateHand(XRNode.LeftHand, _handL, true,
            ref _prevTriggerL);
        RightTracked = UpdateHand(XRNode.RightHand, _handR, false,
            ref _prevTriggerR);
        HeadPos = _camera.position;
        HandLPos = _handL.position;
        HandRPos = _handR.position;
        HandLRot = _handL.rotation;
        HandRRot = _handR.rotation;
        Diag = (LeftTracked && RightTracked)
            ? "MANDOS: OK"
            : "MANDOS SIN POSE: revisa Touch Plus en OpenXR";
    }

    private bool UpdateHand(XRNode node, Transform hand, bool isLeft,
        ref bool prevTrigger)
    {
        bool tracked = false;
        Vector3 pos = Vector3.zero;
        Quaternion rot = Quaternion.identity;
        bool trigger = false;

        // Via 1: UnityEngine.XR.InputDevices (OpenXR clasico).
        var device = InputDevices.GetDeviceAtXRNode(node);
        if (device.isValid &&
            device.TryGetFeatureValue(XrCommonUsages.devicePosition, out pos))
        {
            tracked = true;
            if (device.TryGetFeatureValue(XrCommonUsages.deviceRotation,
                    out var r))
                rot = r;
            if (device.TryGetFeatureValue(XrCommonUsages.triggerButton,
                    out bool t) && t)
                trigger = true;
            if (device.TryGetFeatureValue(XrCommonUsages.primaryButton,
                    out bool b) && b)
                trigger = true;
            if (device.TryGetFeatureValue(XrCommonUsages.trigger,
                    out float axis) && axis > 0.6f)
                trigger = true;
        }

#if ENABLE_INPUT_SYSTEM
        // Via 2: Input System XRController (Touch Plus/OpenXR).
        var ctrl = isLeft ? XRController.leftHand : XRController.rightHand;
        if (ctrl != null)
        {
            bool ctrlTracked = ctrl.isTracked != null &&
                               ctrl.isTracked.isPressed;
            if (!tracked && ctrlTracked && ctrl.devicePosition != null)
            {
                pos = ctrl.devicePosition.ReadValue();
                if (ctrl.deviceRotation != null)
                    rot = ctrl.deviceRotation.ReadValue();
                tracked = true;
            }
            // Gatillo/boton: SOLO via 1 (XR InputDevices +
            // XrCommonUsages). XRController de Input System no
            // tiene miembros trigger/primaryButton (CS1061).
        }
#endif

        if (tracked)
        {
            hand.localPosition = pos;
            hand.localRotation = rot;
        }
        else
        {
            Vector3 inFront = _camera.TransformPoint(
                new Vector3(isLeft ? -0.4f : 0.4f, -0.3f, 0.7f));
            hand.position = inFront;
            hand.rotation = _camera.rotation;
        }

        if (trigger && !prevTrigger)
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
        _camera.localPosition = new Vector3(0f, 1.6f, 0f);
        _camera.localRotation = Quaternion.Euler(0f, _editorYaw, 0f);
        _handL.localPosition = new Vector3(-0.4f, 1.1f, 0.6f);
        _handR.localPosition = new Vector3(0.4f, 1.1f, 0.6f);
        HeadPos = _camera.position;
        HandLPos = _handL.position;
        HandRPos = _handR.position;
        Diag = "MANDOS: (Editor)";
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
