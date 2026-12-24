using System.Collections;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Cubitos Rebeldes: 1 Quest (jefe) + 1 movil (heroe), misma WiFi.
///
/// ROL AUTOMATICO (arreglo de la prueba del 2026-12-22):
/// ya no depende solo de los simbolos JEFE_QUEST / JEFE_MOVIL.
/// En un dispositivo Android: si XR esta activo o el aparato es
/// una Quest -> JEFE; si no -> HEROE. Los simbolos quedan como
/// pista para el Editor. Antes, si el simbolo no estaba puesto,
/// el rol quedaba sin elegir y en Quest salia la ventana negra
/// de botones 2D (OnGUI) flotando en VR.
///
/// Sin Canvas ni OnGUI en Quest: las vidas van en carteles 3D
/// de la arena. El OnGUI solo se usa en movil/Editor.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum Role { None, Boss, Hero }
    public enum Phase { Waiting, Playing, Finished }

    public const float BossMaxHp = 300f;
    public const float HeroMaxHp = 100f;
    public const float ShotDamage = 10f;
    public const float SmashDamage = 20f;
    public const float SmashRadius = 4f;
    public const float SmashWarnSeconds = 0.7f;
    public const float ArenaHalf = 9f;

    public Role MyRole { get; private set; } = Role.None;
    public Phase CurrentPhase { get; private set; } = Phase.Waiting;
    public float BossHp { get; private set; } = BossMaxHp;
    public float HeroHp { get; private set; } = HeroMaxHp;
    public string Winner { get; private set; } = "";
    /// <summary>Controlador del jefe (Quest), para que el menu
    /// lea la pose de los mandos y pinte el puntero laser.</summary>
    public BossController Boss => _boss;

    /// <summary>Material de color solido para todo lo que crea el
    /// codigo. Usa Assets/Resources/CubitoSolido.shader, que Unity
    /// incluye siempre en la APK. No clonar el material por defecto
    /// de una primitiva: su shader (Standard) no viaja y sale rosa.
    /// </summary>
    private static Shader _solidShader;
    public static Material Unlit(Color color)
    {
        if (_solidShader == null)
            _solidShader = Resources.Load<Shader>("CubitoSolido");
        if (_solidShader == null)
        {
            Debug.LogError("Falta Resources/CubitoSolido.shader");
            _solidShader = Shader.Find("Sprites/Default");
        }
        return new Material(_solidShader) { color = color };
    }

    private LanLink _link;
    private BossController _boss;
    private HeroController _hero;
    private GameObject _bossAvatar;   // lo que ve el heroe
    private GameObject _heroAvatar;   // lo que ve el jefe
    private Transform _bossBody, _bossHead, _bossHandL, _bossHandR;
    private TextMesh _bannerNorth, _bannerSouth;
    private float _nextStateSync;
    private float _nextPosSync;
    private float _smashCooldownUntil;
    private float _shotCooldownUntil;
    private LineRenderer _heroTracer; // disparo del heroe, visto en Quest
    private float _heroTracerUntil;
    private float _traceCooldownUntil;
    private GameObject _bootCamera;
    private string _bootError = "";

    private void Awake()
    {
        // Capturar cualquier error de arranque y ensenarlo en
        // pantalla (movil) en vez de cerrarse sin decir por que.
        Application.logMessageReceived += OnLog;
        // Camara inmediata: nunca pantalla negra sin camara
        // mientras se decide el rol (~1 s). Se quita al crear
        // la camara del heroe/jefe.
        _bootCamera = new GameObject("CamaraArranque");
        var cam = _bootCamera.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.45f, 0.75f, 0.95f);
        _bootCamera.transform.position = new Vector3(0f, 2f, 8f);
        _bootCamera.transform.LookAt(Vector3.zero);
    }

    private void OnLog(string condition, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception)
            _bootError = condition;
    }

    private void Start()
    {
        try { BuildArena(); }
        catch (System.Exception e) { Debug.LogError("Arena: " + e); }
        try
        {
            _link = gameObject.AddComponent<LanLink>();
            _link.OnMessage += HandleMessage;
        }
        catch (System.Exception e) { Debug.LogError("Red: " + e); }
        // Menu de inicio (JUGAR/OPCIONES/SALIR) en los dos aparatos.
        gameObject.AddComponent<MainMenu>().Init(this);
        StartCoroutine(DecideRole());
    }

    private IEnumerator DecideRole()
    {
#if UNITY_EDITOR
        // En el Editor manda el simbolo si esta; si no, botones.
#if JEFE_QUEST
        ChooseRole(Role.Boss);
        yield break;
#elif JEFE_MOVIL
        ChooseRole(Role.Hero);
        yield break;
#else
        if (XRSettings.isDeviceActive) ChooseRole(Role.Boss);
        yield break;
#endif
#else
        // Dispositivo real: esperar un poco a que XR arranque.
        float waited = 0f;
        while (waited < 2.5f)
        {
            if (XRSettings.isDeviceActive || LooksLikeQuest())
            {
                ChooseRole(Role.Boss);
                yield break;
            }
            // Un movil normal no va a activar XR: no esperar de mas
            // si ya paso 1 segundo y no es una Quest.
            if (waited > 1f && !LooksLikeQuest())
                break;
            waited += Time.deltaTime;
            yield return null;
        }
        ChooseRole(XRSettings.isDeviceActive || LooksLikeQuest()
            ? Role.Boss : Role.Hero);
#endif
    }

    private static bool LooksLikeQuest()
    {
        string model = (SystemInfo.deviceModel ?? "").ToLowerInvariant();
        string name = (SystemInfo.deviceName ?? "").ToLowerInvariant();
        return model.Contains("quest") || model.Contains("oculus") ||
               name.Contains("quest") || name.Contains("oculus");
    }

    public void ChooseRole(Role role)
    {
        if (MyRole != Role.None) return;
        MyRole = role;
        try { ChooseRoleInner(role); }
        catch (System.Exception e)
        {
            Debug.LogError("Rol " + role + ": " + e);
        }
        if (_bootCamera != null) Destroy(_bootCamera);
    }

    private void ChooseRoleInner(Role role)
    {
        if (role == Role.Boss)
        {
            _boss = gameObject.AddComponent<BossController>();
            _boss.Init(this);
            _heroAvatar = BuildHeroAvatar();
            _link.StartHost();
        }
        else
        {
            _hero = gameObject.AddComponent<HeroController>();
            _hero.Init(this);
            BuildBossAvatar();
            _link.StartClient();
        }
    }

    // ---------- Escenario (todo por codigo, sin prefabs) ----------

    private void BuildArena()
    {
        // Suelo de tierra, a cuadros suaves para notar que te mueves.
        for (int x = -5; x < 5; x++)
        for (int z = -5; z < 5; z++)
        {
            var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tile.name = "Suelo";
            tile.transform.position = new Vector3(x * 2f + 1f, -0.05f, z * 2f + 1f);
            tile.transform.localScale = new Vector3(2f, 0.1f, 2f);
            tile.GetComponent<Renderer>().material = Unlit(
                (x + z) % 2 == 0
                    ? new Color(0.50f, 0.33f, 0.19f)
                    : new Color(0.60f, 0.42f, 0.26f));
            Destroy(tile.GetComponent<Collider>());
        }
        // Base invisible para que el rayo del heroe tenga suelo.
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "SueloColision";
        ground.transform.position = new Vector3(0f, -0.11f, 0f);
        ground.transform.localScale = new Vector3(2f, 1f, 2f);
        ground.GetComponent<Renderer>().enabled = false;

        for (int i = 0; i < 4; i++)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Muro" + i;
            float d = ArenaHalf + 0.5f;
            wall.transform.position = i switch
            {
                0 => new Vector3(0, 0.5f, d),
                1 => new Vector3(0, 0.5f, -d),
                2 => new Vector3(d, 0.5f, 0),
                _ => new Vector3(-d, 0.5f, 0),
            };
            wall.transform.localScale = i < 2
                ? new Vector3(20f, 1f, 0.5f)
                : new Vector3(0.5f, 1f, 20f);
            wall.GetComponent<Renderer>().material =
                Unlit(new Color(0.95f, 0.5f, 0.08f)); // naranja
        }

        var lightGo = new GameObject("Sol");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.6f, 0.65f, 0.7f);

        // TextMesh se lee desde su lado -Z: el cartel norte (z+) va sin
        // girar para leerse desde el centro, y el sur (z-) girado 180.
        // Antes estaban al reves y se leian en espejo (prueba de Jony).
        _bannerNorth = MakeBanner(new Vector3(0, 5.2f, ArenaHalf), 0f);
        _bannerSouth = MakeBanner(new Vector3(0, 5.2f, -ArenaHalf), 180f);
    }

    private static TextMesh MakeBanner(Vector3 pos, float yaw)
    {
        var go = new GameObject("Banner");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var tm = go.AddComponent<TextMesh>();
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.characterSize = 0.22f;
        tm.fontSize = 64;
        tm.color = new Color(0.1f, 0.1f, 0.35f);
        tm.text = "CUBITOS REBELDES";
        return tm;
    }

    /// <summary>Heroe tal como lo ve el jefe: cuadrito cian con ojos.</summary>
    private GameObject BuildHeroAvatar()
    {
        var root = new GameObject("HeroeAvatar");
        root.transform.position = new Vector3(0f, 0f, 5f);
        var cyan = new Color(0.05f, 0.75f, 0.95f);
        var body = MakeBox(root.transform, "Cuerpo",
            new Vector3(0f, 0.85f, 0f), new Vector3(0.8f, 1.1f, 0.8f), cyan);
        body.AddComponent<BoxCollider>();
        MakeBox(root.transform, "Cabeza", new Vector3(0f, 1.75f, 0f),
            new Vector3(0.65f, 0.65f, 0.65f), new Color(1f, 0.85f, 0.3f));
        // Ojos mirando hacia -Z local (hacia el jefe al empezar).
        MakeBox(root.transform, "OjoIzq", new Vector3(-0.16f, 1.82f, -0.34f),
            new Vector3(0.12f, 0.18f, 0.03f), Color.black);
        MakeBox(root.transform, "OjoDer", new Vector3(0.16f, 1.82f, -0.34f),
            new Vector3(0.12f, 0.18f, 0.03f), Color.black);
        MakeBox(root.transform, "PiernaIzq", new Vector3(-0.22f, 0.15f, 0f),
            new Vector3(0.25f, 0.3f, 0.25f), new Color(0.1f, 0.2f, 0.7f));
        MakeBox(root.transform, "PiernaDer", new Vector3(0.22f, 0.15f, 0f),
            new Vector3(0.25f, 0.3f, 0.25f), new Color(0.1f, 0.2f, 0.7f));
        var label = MakeBanner(Vector3.zero, 0f);
        label.gameObject.name = "EtiquetaHeroe";
        label.transform.SetParent(root.transform, false);
        label.transform.localPosition = new Vector3(0f, 2.6f, 0f);
        // Sin girar: el frente (-Z) queda hacia el jefe, como los ojos.
        label.transform.localRotation = Quaternion.identity;
        label.characterSize = 0.12f;
        label.text = "HEROE";
        return root;
    }

    private void BuildBossAvatar()
    {
        _bossAvatar = new GameObject("JefeAvatar");
        // Jefe blanco; ojos negros y corona amarilla para que resalte.
        var white = Color.white;
        _bossBody = MakeBox(_bossAvatar.transform, "Cuerpo",
            new Vector3(0f, 1.6f, 0f), new Vector3(1.9f, 2.6f, 1.4f), white).transform;
        _bossBody.gameObject.AddComponent<BoxCollider>();
        _bossHead = MakeBox(_bossAvatar.transform, "Cabeza",
            new Vector3(0f, 3.5f, 0f), new Vector3(1.1f, 1.1f, 1.1f), white).transform;
        MakeBox(_bossHead, "OjoIzq", new Vector3(-0.25f, 0.1f, 0.57f),
            new Vector3(0.18f, 0.25f, 0.03f), Color.black);
        MakeBox(_bossHead, "OjoDer", new Vector3(0.25f, 0.1f, 0.57f),
            new Vector3(0.18f, 0.25f, 0.03f), Color.black);
        MakeBox(_bossHead, "Corona", new Vector3(0f, 0.75f, 0f),
            new Vector3(0.9f, 0.35f, 0.9f), new Color(1f, 0.85f, 0.1f));
        _bossHandL = MakeSphere(_bossAvatar.transform, "ManoIzq",
            new Vector3(-1.4f, 1.6f, 0f), 0.55f, white).transform;
        _bossHandR = MakeSphere(_bossAvatar.transform, "ManoDer",
            new Vector3(1.4f, 1.6f, 0f), 0.55f, white).transform;
    }

    private static GameObject MakeBox(Transform parent, string name,
        Vector3 localPos, Vector3 size, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().material = Unlit(color);
        Destroy(go.GetComponent<Collider>());
        return go;
    }

    private static GameObject MakeSphere(Transform parent, string name,
        Vector3 localPos, float radius, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one * (radius * 2f);
        go.GetComponent<Renderer>().material = Unlit(color);
        Destroy(go.GetComponent<Collider>());
        return go;
    }

    // ---------- Bucle ----------

    private void Update()
    {
        if (MyRole == Role.None || _link == null) return;
        if (_heroTracer != null && _heroTracer.enabled &&
            Time.time > _heroTracerUntil)
            _heroTracer.enabled = false;
        if (MainMenu.IsOpen) return; // menu abierto: aun no se juega

        if (CurrentPhase == Phase.Waiting && _link.Connected)
            CurrentPhase = Phase.Playing;

        if (_link.Connected && Time.time >= _nextPosSync)
        {
            _nextPosSync = Time.time + 1f / 15f;
            if (MyRole == Role.Boss && _boss != null)
            {
                _link.Send("BOSS|" + NetUtil.V(_boss.HeadPos) + "|" +
                           NetUtil.V(_boss.HandLPos) + "|" +
                           NetUtil.V(_boss.HandRPos));
            }
            else if (MyRole == Role.Hero && _hero != null)
            {
                _link.Send("HERO|" + NetUtil.V(_hero.Position) + "|" +
                           NetUtil.F(_hero.Yaw));
            }
        }

        if (MyRole == Role.Boss && _link.Connected &&
            Time.time >= _nextStateSync)
        {
            _nextStateSync = Time.time + 0.25f;
            _link.Send(StateMessage());
        }

        UpdateBanner();

        if (CurrentPhase == Phase.Finished &&
            (InputCompat.KeyRDown() ||
             (MyRole == Role.Boss && _boss != null && _boss.TriggerPressed)))
        {
            if (MyRole == Role.Boss) Restart();
            else _link.Send("RESTART");
        }
    }

    private string StateMessage() =>
        "STATE|" + NetUtil.F(BossHp) + "|" + NetUtil.F(HeroHp) + "|" +
        (int)CurrentPhase + "|" + Winner;

    private void UpdateBanner()
    {
        string text = CurrentPhase switch
        {
            Phase.Waiting => _link != null ? _link.Status : "CUBITOS REBELDES",
            Phase.Playing => $"JEFE {BossHp:0}   HEROE {HeroHp:0}",
            _ => Winner == "Heroe"
                ? "¡EL HEROE GANA!\n(gatillo / R para revancha)"
                : "¡EL JEFE GANA!\n(gatillo / R para revancha)",
        };
        if (MyRole == Role.Boss && _boss != null)
        {
            text += "\n" + (XRSettings.isDeviceActive
                ? _boss.Diag
                : "XR NO ACTIVO: marca OpenXR en Android");
        }
        if (_bannerNorth != null) _bannerNorth.text = text;
        if (_bannerSouth != null) _bannerSouth.text = text;
    }

    // ---------- Acciones de juego ----------

    public void HeroShotBoss()
    {
        if (MainMenu.IsOpen) return;
        if (CurrentPhase != Phase.Playing) return;
        if (Time.time < _shotCooldownUntil) return;
        _shotCooldownUntil = Time.time + 0.25f;
        _link.Send("SHOOT");
    }

    /// <summary>Envia al jefe los extremos del rayo para que se
    /// vea tambien en Quest (antes solo se dibujaba en el movil).
    /// Va aparte del dano: se manda en cada disparo, acierte o no.
    /// </summary>
    public void HeroShotTrace(Vector3 start, Vector3 end)
    {
        if (MainMenu.IsOpen || _link == null) return;
        if (Time.time < _traceCooldownUntil) return;
        _traceCooldownUntil = Time.time + 0.08f;
        _link.Send("TRACE|" + NetUtil.V(start) + "|" + NetUtil.V(end));
    }

    /// <summary>Dibuja en Quest el rayo amarillo del heroe, grueso
    /// para verse en VR, con un destello en el punto de impacto.
    /// </summary>
    private void ShowHeroTrace(Vector3 start, Vector3 end)
    {
        if (_heroTracer == null)
        {
            var go = new GameObject("DisparoHeroe");
            _heroTracer = go.AddComponent<LineRenderer>();
            _heroTracer.positionCount = 2;
            _heroTracer.startWidth = 0.09f;
            _heroTracer.endWidth = 0.045f;
            _heroTracer.numCapVertices = 4;
            // Mismo material seguro que el laser del movil:
            // Sprites/Default entra siempre en la APK, sin rosa.
            var shader = Shader.Find("Sprites/Default");
            _heroTracer.material = shader != null
                ? new Material(shader)
                : Unlit(Color.yellow);
            _heroTracer.startColor = Color.yellow;
            _heroTracer.endColor = Color.yellow;
        }
        _heroTracer.SetPosition(0, start);
        _heroTracer.SetPosition(1, end);
        _heroTracer.enabled = true;
        _heroTracerUntil = Time.time + 0.15f;

        var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.name = "ImpactoHeroe";
        flash.transform.position = end;
        flash.transform.localScale = Vector3.one * 0.36f;
        flash.GetComponent<Renderer>().material = Unlit(Color.yellow);
        Destroy(flash.GetComponent<Collider>());
        Destroy(flash, 0.15f);
    }

    /// <summary>Golpe del jefe contra el suelo, con aviso:
    /// al golpear aparece un circulo rojo en el punto de impacto
    /// durante SmashWarnSeconds (visible en Quest y en movil por
    /// red) y solo al caer hace dano, si el heroe sigue dentro.
    /// Si el heroe sale del circulo, esquiva y no recibe dano.
    /// El dano lo decide el host (Quest) en el momento del
    /// impacto, con la ultima posicion conocida del heroe.
    /// </summary>
    public void BossSmash(Vector3 handPos)
    {
        if (MainMenu.IsOpen) return;
        if (MyRole != Role.Boss) return;
        Vector3 impact = new Vector3(
            Mathf.Clamp(handPos.x, -ArenaHalf, ArenaHalf), 0f,
            Mathf.Clamp(handPos.z, -ArenaHalf, ArenaHalf));
        if (CurrentPhase != Phase.Playing)
        {
            ShowSmashWave(impact);
            return;
        }
        if (Time.time < _smashCooldownUntil) return;
        _smashCooldownUntil =
            Time.time + SmashWarnSeconds + 1.2f;
        _link.Send("SMASH_WARN|" + NetUtil.V(impact));
        StartCoroutine(SmashImpact(impact));
    }

    private IEnumerator SmashImpact(Vector3 impact)
    {
        ShowSmashWarning(impact);
        yield return new WaitForSeconds(SmashWarnSeconds);
        _link.Send("SMASH|" + NetUtil.V(impact));
        ShowSmashWave(impact);
        if (CurrentPhase != Phase.Playing) yield break;
        if (_heroAvatar != null)
        {
            Vector3 heroPos = _heroAvatar.transform.position;
            float dist = Vector2.Distance(
                new Vector2(impact.x, impact.z),
                new Vector2(heroPos.x, heroPos.z));
            if (dist <= SmashRadius) DamageHero(SmashDamage);
        }
    }

    /// <summary>Circulo rojo de aviso en el suelo, pulsante,
    /// del tamano exacto del area de dano.</summary>
    private void ShowSmashWarning(Vector3 pos)
    {
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "AvisoGolpeJefe";
        disc.transform.position = new Vector3(pos.x, 0.04f, pos.z);
        disc.transform.localScale = new Vector3(
            SmashRadius * 2f, 0.04f, SmashRadius * 2f);
        var mat = Unlit(new Color(1f, 0.15f, 0.1f));
        disc.GetComponent<Renderer>().material = mat;
        Destroy(disc.GetComponent<Collider>());
        StartCoroutine(PulseWarning(disc, mat));
    }

    private IEnumerator PulseWarning(GameObject disc, Material mat)
    {
        float t = 0f;
        while (t < SmashWarnSeconds && disc != null)
        {
            float k = 0.65f + 0.35f *
                Mathf.Abs(Mathf.Sin(t * 14f));
            mat.color = new Color(k, 0.12f * k, 0.08f * k);
            t += Time.deltaTime;
            yield return null;
        }
        if (disc != null) Destroy(disc);
    }

    /// <summary>Onda del impacto: anillo naranja que crece
    /// desde el centro hasta el radio de dano y desaparece.</summary>
    private void ShowSmashWave(Vector3 pos)
    {
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "AplastonJefe";
        ring.transform.position = new Vector3(pos.x, 0.06f, pos.z);
        ring.transform.localScale = new Vector3(0.4f, 0.06f, 0.4f);
        ring.GetComponent<Renderer>().material =
            Unlit(new Color(1f, 0.45f, 0.1f));
        Destroy(ring.GetComponent<Collider>());
        StartCoroutine(ExpandWave(ring));
    }

    private IEnumerator ExpandWave(GameObject ring)
    {
        float t = 0f;
        const float dur = 0.4f;
        while (t < dur && ring != null)
        {
            float d = Mathf.Lerp(0.4f, SmashRadius * 2f, t / dur);
            ring.transform.localScale =
                new Vector3(d, 0.06f, d);
            t += Time.deltaTime;
            yield return null;
        }
        if (ring != null) Destroy(ring);
    }

    private void DamageBoss(float dmg)
    {
        if (CurrentPhase != Phase.Playing) return;
        BossHp = Mathf.Max(0f, BossHp - dmg);
        if (BossHp <= 0f) Finish("Heroe");
    }

    private void DamageHero(float dmg)
    {
        if (CurrentPhase != Phase.Playing) return;
        HeroHp = Mathf.Max(0f, HeroHp - dmg);
        if (HeroHp <= 0f) Finish("Jefe");
    }

    private void Finish(string winner)
    {
        CurrentPhase = Phase.Finished;
        Winner = winner;
        if (MyRole == Role.Boss) _link.Send(StateMessage());
    }

    private void Restart()
    {
        BossHp = BossMaxHp;
        HeroHp = HeroMaxHp;
        Winner = "";
        CurrentPhase = _link.Connected ? Phase.Playing : Phase.Waiting;
        if (MyRole == Role.Boss) _link.Send(StateMessage());
    }

    // ---------- Mensajes LAN ----------

    private void HandleMessage(string msg)
    {
        string[] p = msg.Split('|');
        switch (p[0])
        {
            case "BOSS" when MyRole == Role.Hero && p.Length == 4:
            {
                Vector3 head = NetUtil.ParseV(p[1]);
                Vector3 handL = NetUtil.ParseV(p[2]);
                Vector3 handR = NetUtil.ParseV(p[3]);
                if (_bossAvatar != null)
                {
                    _bossAvatar.transform.position =
                        new Vector3(head.x, 0f, head.z);
                    _bossHead.position = new Vector3(head.x,
                        Mathf.Max(head.y * 1.9f, 3.2f), head.z);
                    _bossHandL.position = handL;
                    _bossHandR.position = handR;
                }
                break;
            }
            case "HERO" when MyRole == Role.Boss && p.Length == 3:
            {
                if (_heroAvatar != null)
                {
                    Vector3 pos = NetUtil.ParseV(p[1]);
                    _heroAvatar.transform.position =
                        new Vector3(pos.x, 0f, pos.z);
                    _heroAvatar.transform.rotation =
                        Quaternion.Euler(0f, NetUtil.ParseF(p[2]), 0f);
                }
                break;
            }
            case "SHOOT" when MyRole == Role.Boss:
                DamageBoss(ShotDamage);
                break;
            case "TRACE" when MyRole == Role.Boss && p.Length == 3:
                ShowHeroTrace(NetUtil.ParseV(p[1]), NetUtil.ParseV(p[2]));
                break;
            case "SMASH_WARN" when MyRole == Role.Hero && p.Length == 2:
                ShowSmashWarning(NetUtil.ParseV(p[1]));
                break;
            case "SMASH" when MyRole == Role.Hero && p.Length == 2:
                ShowSmashWave(NetUtil.ParseV(p[1]));
                break;
            case "STATE" when MyRole == Role.Hero && p.Length == 5:
                BossHp = NetUtil.ParseF(p[1]);
                HeroHp = NetUtil.ParseF(p[2]);
                CurrentPhase = (Phase)int.Parse(p[3]);
                Winner = p[4];
                break;
            case "RESTART" when MyRole == Role.Boss:
                if (CurrentPhase == Phase.Finished) Restart();
                break;
        }
    }

    // ---------- HUD: SOLO movil / Editor, nunca en Quest ----------

    private void OnGUI()
    {
        if (XRSettings.isDeviceActive) return; // nada de ventana 2D en VR
        if (MyRole == Role.Boss) return; // el jefe NUNCA ve UI 2D
        if (_bootError.Length > 0)
        {
            var err = new GUIStyle(GUI.skin.label)
            { fontSize = (int)(Screen.height * 0.03f) };
            GUI.color = Color.red;
            GUI.Label(new Rect(20, Screen.height * 0.75f,
                Screen.width - 40, Screen.height * 0.24f),
                "ERROR: " + _bootError, err);
            GUI.color = Color.white;
        }
        if (MainMenu.IsOpen) return; // el menu tapa el HUD
        if (MyRole == Role.None)
        {
            var wait = new GUIStyle(GUI.skin.label)
            { fontSize = (int)(Screen.height * 0.04f) };
            GUI.Label(new Rect(20, 20, Screen.width - 40, 60),
                "Cubitos Rebeldes: arrancando...", wait);
#if UNITY_EDITOR
            GUI.Label(new Rect(20, 20, 500, 30),
                "Cubitos Rebeldes - elige rol (solo Editor):");
            if (GUI.Button(new Rect(20, 60, 220, 50), "Soy el JEFE (Quest)"))
                ChooseRole(Role.Boss);
            if (GUI.Button(new Rect(20, 120, 220, 50), "Soy el HEROE (movil)"))
                ChooseRole(Role.Hero);
#endif
            return;
        }
        if (MyRole == Role.Hero)
        {
            var style = new GUIStyle(GUI.skin.label)
            { fontSize = (int)(Screen.height * 0.035f) };
            GUI.Label(new Rect(20, 20, Screen.width - 40, 60),
                $"{(_link != null ? _link.Status : "Sin red")}   JEFE {BossHp:0}/{BossMaxHp:0}   " +
                $"TU VIDA {HeroHp:0}/{HeroMaxHp:0}", style);
            if (CurrentPhase == Phase.Finished)
                GUI.Label(new Rect(20, 80, Screen.width - 40, 60),
                    Winner == "Heroe" ? "¡Has ganado!" : "El jefe te ha ganado",
                    style);
        }
    }
}
