using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.XR;

// Attach to one empty GameObject in an empty scene. Everything else is created here.
public class HeartApp : MonoBehaviour, IHeartObserver
{
    [System.Serializable] class Part { public string name, partType, description, function, modelReference; }
    [System.Serializable] class Data { public Part[] parts; }
    [System.Serializable] class Creds { public string username, email, password; }
    [System.Serializable] class Session { public string accessToken; }

    // On a headset use your deployed HTTPS URL (localhost means the headset itself).
    public string apiUrl = "http://localhost:3000";
    public string demoPin = "2468";

    readonly HeartSelection selection = new HeartSelection();
    readonly Dictionary<Collider, System.Action> buttons = new Dictionary<Collider, System.Action>();
    Camera cam; Transform rig, laser, pivot, loginPanel, pinPanel;
    HeartModel heart; TextMesh status, info, pinText;
    Data data; string token, pin = ""; bool busy, wasPressed, rigPlaced;
    readonly string[] field = { "", "", "" }; readonly TextMesh[] fieldText = new TextMesh[3];
    static readonly string[] Names = { "Name (register only)", "Email", "Password" };
    static readonly string[] Demo = { "RA", "TRI", "RV", "PUL", "LA", "MIT", "LV", "AOR" };
    int active = 1, step; TouchScreenKeyboard keyboard;
    Vector3 lastMouse;

    void Start()
    {
        cam = Camera.main;
        rig = new GameObject("Rig").transform;
        cam.transform.SetParent(rig, false);
        cam.transform.localPosition = Vector3.zero;
        cam.transform.localRotation = Quaternion.identity;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.06f, .08f, .12f);
        cam.nearClipPlane = .05f;
        if (FindObjectOfType<Light>() == null)
            new GameObject("Sun").AddComponent<Light>().type = LightType.Directional;

        var l = GameObject.CreatePrimitive(PrimitiveType.Cube);
        l.GetComponent<Collider>().enabled = false;
        laser = l.transform; laser.gameObject.SetActive(false);

        status = Label(transform, "Log in or register", new Vector3(0, .75f, 2), Color.white);
        info = Label(transform, "", new Vector3(1.05f, .2f, 2), Color.white);
        BuildLogin();
        selection.Subscribe(this);
    }

    TextMesh Label(Transform parent, string text, Vector3 pos, Color color)
    {
        var t = new GameObject("Text").AddComponent<TextMesh>();
        t.transform.SetParent(parent, false);
        t.transform.localPosition = pos;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.GetComponent<MeshRenderer>().sharedMaterial = t.font.material;
        t.text = text; t.color = color;
        t.fontSize = 60; t.characterSize = .012f;
        t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center;
        return t;
    }

    void Button(Transform parent, string text, Vector3 pos, float width, System.Action onClick)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = new Vector3(width, .16f, .04f);
        g.GetComponent<Renderer>().material.color = new Color(.15f, .3f, .5f);
        buttons[g.GetComponent<Collider>()] = onClick;
        Label(parent, text, pos + Vector3.back * .03f, Color.white);
    }

    void BuildLogin()
    {
        loginPanel = new GameObject("Login").transform;
        loginPanel.position = new Vector3(0, 0, 2);
        for (int n = 0; n < 3; n++)
        {
            int i = n;
            Button(loginPanel, "", new Vector3(0, .35f - i * .22f, 0), 1.1f, () => Focus(i));
            fieldText[i] = Label(loginPanel, Names[i], new Vector3(0, .35f - i * .22f, -.04f), Color.cyan);
        }
        Button(loginPanel, "Login", new Vector3(-.28f, -.35f, 0), .5f, () => { if (!busy) StartCoroutine(SignIn(false)); });
        Button(loginPanel, "Register", new Vector3(.28f, -.35f, 0), .5f, () => { if (!busy) StartCoroutine(SignIn(true)); });
    }

    void Focus(int i)
    {
        active = i;
        if (TouchScreenKeyboard.isSupported)
            keyboard = TouchScreenKeyboard.Open(field[i], TouchScreenKeyboardType.Default, false, false, i == 2);
    }

    void Refresh(int i) => fieldText[i].text = field[i] == "" ? Names[i] : i == 2 ? new string('*', field[i].Length) : field[i];
    void Say(string text, Color c) { status.text = text; status.color = c; }

    UnityWebRequest Send(string path, string body)
    {
        var req = body == null ? UnityWebRequest.Get(apiUrl + path) : UnityWebRequest.Post(apiUrl + path, body, "application/json");
        if (token != null) req.SetRequestHeader("Authorization", "Bearer " + token);
        req.timeout = 10;
        return req;
    }

    IEnumerator SignIn(bool register)
    {
        if (!field[1].Contains("@") || field[2].Length < 8) { Say("Please enter a valid email and a password (8+).", Color.red); yield break; }
        busy = true;
        Say("Loading...", Color.yellow);
        var creds = JsonUtility.ToJson(new Creds { username = field[0], email = field[1], password = field[2] });
        using (var req = Send(register ? "/api/auth/register" : "/api/auth/login", creds))
        {
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                busy = false;
                Say(req.responseCode == 401 ? "Wrong email or password." : req.responseCode == 409 ? "This email is already registered."
                    : req.responseCode == 400 ? "Please check your details." : "Cannot reach the server. Try again.", Color.red);
                yield break;
            }
            if (register) { busy = false; Say("Your account was created. Please log in.", Color.green); yield break; }
            token = JsonUtility.FromJson<Session>(req.downloadHandler.text).accessToken;
        }
        using (var req = Send("/api/heart-parts", null))
        {
            yield return req.SendWebRequest();
            busy = false;
            if (req.result != UnityWebRequest.Result.Success) { Say("Error: could not load content", Color.red); yield break; }
            data = JsonUtility.FromJson<Data>("{\"parts\":" + req.downloadHandler.text + "}");
        }
        Destroy(loginPanel.gameObject);
        buttons.Clear();
        ShowMainMenu();
    }

    void ShowMainMenu()
    {
        var main = new GameObject("MainMenu").transform;
        main.position = new Vector3(0, 0, 2);
        System.Action<bool> open = demo =>
        {
            buttons.Clear();
            Destroy(main.gameObject);
            ShowHeart();
            if (demo) AskPin();
        };
        Button(main, "Explore heart", new Vector3(0, .15f, 0), .8f, () => open(false));
        Button(main, "Guided demo", new Vector3(0, -.1f, 0), .8f, () => open(true));
        Say("Main menu", Color.green);
    }

    void ShowHeart()
    {
        pivot = new GameObject("HeartPivot").transform;
        pivot.position = new Vector3(-.1f, 0, 2);
        heart = new GameObject("Heart").AddComponent<HeartModel>();
        heart.transform.SetParent(pivot, false);
        heart.Build();
        selection.Subscribe(heart);
        info.text = "Select a part";

        var menu = new GameObject("Menu").transform;
        menu.position = new Vector3(0, -.85f, 2);
        string[] names = { "Zoom +", "Zoom -", "Reset", "Start", "Pause", "Restart", "Stop", "Demo" };
        System.Action[] actions = {
            () => Zoom(1.15f), () => Zoom(1 / 1.15f),
            () => { pivot.localScale = Vector3.one; pivot.rotation = Quaternion.identity; },
            heart.Play, heart.Pause, heart.Restart, heart.Stop, AskPin };
        for (int i = 0; i < names.Length; i++)
            Button(menu, names[i], new Vector3(i % 4 * .42f - .63f, -(i / 4) * .19f, 0), .4f, actions[i]);
    }

    void Zoom(float k) => pivot.localScale = Vector3.one * Mathf.Clamp(pivot.localScale.x * k, .5f, 2f);

    void AskPin()
    {
        if (pinPanel != null) return;
        pin = "";
        pinPanel = new GameObject("Pin").transform;
        pinPanel.position = new Vector3(1.05f, -.2f, 1.9f);
        pinText = Label(pinPanel, "PIN:", new Vector3(0, .2f, 0), Color.cyan);
        for (int n = 0; n <= 9; n++)
        {
            string d = n.ToString();
            Button(pinPanel, d, new Vector3(n % 5 * .15f - .3f, -(n / 5) * .18f, 0), .13f, () => TypePin(d));
        }
    }

    void TypePin(string d)
    {
        pin += d;
        pinText.text = "PIN: " + new string('*', pin.Length);
        if (pin.Length < 4) return;
        Destroy(pinPanel.gameObject); pinPanel = null;
        if (pin != demoPin) { Say("Wrong PIN: student mode", Color.red); return; }
        step = 0; heart.Restart(); NextStep();
        Button(new GameObject("Next").transform, "Next step", new Vector3(1.05f, -.5f, 2), .45f, NextStep);
    }

    void NextStep() { selection.Select(Demo[step]); step = (step + 1) % Demo.Length; }

    // Observer: info panel
    public void OnPartSelected(string id)
    {
        var p = System.Array.Find(data.parts, x => x.modelReference == id);
        info.text = p == null ? "No information" : p.name + "\n\n" + Wrap(p.description) + "\n" + Wrap(p.function);
    }

    static string Wrap(string s) => System.Text.RegularExpressions.Regex.Replace(s, "(.{1,28})(\\s+|$)", "$1\n");

    void Click(Ray ray)
    {
        if (!Physics.Raycast(ray, out var hit, 10)) return;
        if (buttons.TryGetValue(hit.collider, out var action)) action();
        else if (heart != null && heart.Parts.TryGetValue(hit.collider, out var id)) selection.Select(id);
    }

    void Update()
    {
        if (loginPanel != null)
        {
            if (keyboard != null) { field[active] = keyboard.text; Refresh(active); }
            else if (Input.inputString.Length > 0)
            {
                foreach (char c in Input.inputString)
                {
                    if (c == '\b') { if (field[active].Length > 0) field[active] = field[active].Substring(0, field[active].Length - 1); }
                    else if (!char.IsControl(c)) field[active] += c;
                }
                Refresh(active);
            }
        }
        float turn = 0;
        var head = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
        var hand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        if (head.TryGetFeatureValue(CommonUsages.devicePosition, out var hp) &&
            head.TryGetFeatureValue(CommonUsages.deviceRotation, out var hr) && hp != Vector3.zero)
        {
            if (!rigPlaced) { rig.position = -hp; rigPlaced = true; } // start in front of the UI
            cam.transform.localPosition = hp; cam.transform.localRotation = hr;
        }

        if (hand.isValid) // Quest controller: trigger = select, stick = rotate
        {
            hand.TryGetFeatureValue(CommonUsages.devicePosition, out var p);
            hand.TryGetFeatureValue(CommonUsages.deviceRotation, out var q);
            hand.TryGetFeatureValue(CommonUsages.triggerButton, out var pressed);
            hand.TryGetFeatureValue(CommonUsages.primary2DAxis, out var stick);
            Vector3 origin = rig.TransformPoint(p), dir = rig.rotation * q * Vector3.forward;
            laser.gameObject.SetActive(true);
            laser.SetPositionAndRotation(origin + dir * 1.5f, Quaternion.LookRotation(dir));
            laser.localScale = new Vector3(.004f, .004f, 3);
            if (pressed && !wasPressed) Click(new Ray(origin, dir));
            wasPressed = pressed;
            if (Mathf.Abs(stick.x) > .2f) turn = -stick.x * 90 * Time.deltaTime;
        }
        else // Editor: left click = select, right drag or arrows = rotate
        {
            if (Input.GetMouseButtonDown(0)) Click(cam.ScreenPointToRay(Input.mousePosition));
            if (Input.GetMouseButton(1)) turn = (lastMouse.x - Input.mousePosition.x) * .4f;
            if (Input.GetKey(KeyCode.LeftArrow)) turn = 90 * Time.deltaTime;
            if (Input.GetKey(KeyCode.RightArrow)) turn = -90 * Time.deltaTime;
            lastMouse = Input.mousePosition;
        }
        if (pivot != null) pivot.Rotate(0, turn, 0);
    }
}
