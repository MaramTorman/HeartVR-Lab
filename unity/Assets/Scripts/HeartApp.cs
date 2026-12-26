using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.XR;

// Attach to one empty GameObject in an empty scene. Everything else is created here.
public class HeartApp : MonoBehaviour, IHeartObserver
{
    [System.Serializable] class User { public string role, pin; }
    [System.Serializable] class Part { public string id, name, info; }
    [System.Serializable] class Data { public User[] users; public Part[] parts; }

    // Empty = local mock file. Later: put your backend URL here.
    public string apiUrl = "";

    readonly HeartSelection selection = new HeartSelection();
    readonly Dictionary<Collider, System.Action> buttons = new Dictionary<Collider, System.Action>();
    Camera cam; Transform rig, laser, pivot, loginPanel;
    HeartModel heart; TextMesh status, info, pinText;
    Data data; string role = "Student", pin = ""; bool busy, wasPressed, rigPlaced;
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

        status = Label(transform, "Choose a role and enter your PIN", new Vector3(0, .75f, 2), Color.white);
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
        pinText = Label(loginPanel, "Student  PIN: ", new Vector3(0, .5f, 0), Color.cyan);
        Button(loginPanel, "Student", new Vector3(-.25f, .3f, 0), .45f, () => SetRole("Student"));
        Button(loginPanel, "Teacher", new Vector3(.25f, .3f, 0), .45f, () => SetRole("Teacher"));
        for (int n = 1; n <= 9; n++)
        {
            string d = n.ToString();
            Button(loginPanel, d, new Vector3((n - 1) % 3 * .22f - .22f, .1f - (n - 1) / 3 * .18f, 0), .2f, () => Type(d));
        }
        Button(loginPanel, "Clear", new Vector3(-.26f, -.44f, 0), .24f, () => { pin = ""; Refresh(); });
        Button(loginPanel, "0", new Vector3(0, -.44f, 0), .2f, () => Type("0"));
        Button(loginPanel, "Login", new Vector3(.26f, -.44f, 0), .24f, () => { if (!busy) StartCoroutine(Login()); });
    }

    void SetRole(string r) { role = r; Refresh(); }
    void Type(string d) { if (pin.Length < 4) pin += d; Refresh(); }
    void Refresh() => pinText.text = role + "  PIN: " + new string('*', pin.Length);
    void Say(string text, Color c) { status.text = text; status.color = c; }

    IEnumerator Login()
    {
        if (pin.Length != 4) { Say("Error: PIN must be 4 digits", Color.red); yield break; }
        busy = true;
        Say("Loading...", Color.yellow);

        string url = apiUrl;
        if (string.IsNullOrEmpty(url))
        {
            url = Path.Combine(Application.streamingAssetsPath, "heart.json");
            if (!url.Contains("://")) url = new System.Uri(url).AbsoluteUri; // Android already has jar:
        }

        using (var req = UnityWebRequest.Get(url))
        {
            req.timeout = 10;
            yield return req.SendWebRequest();
            busy = false;
            if (req.result != UnityWebRequest.Result.Success) { Say("Error: could not load data", Color.red); yield break; }
            try { data = JsonUtility.FromJson<Data>(req.downloadHandler.text); }
            catch (System.Exception) { data = null; }
        }

        if (data == null || data.users == null || data.parts == null) { Say("Error: invalid data", Color.red); yield break; }
        if (!System.Array.Exists(data.users, u => u.role == role && u.pin == pin))
        { Say("Error: wrong PIN", Color.red); pin = ""; Refresh(); yield break; }

        Destroy(loginPanel.gameObject);
        buttons.Clear();
        ShowHeart();
        Say("Success! Logged in as " + role, Color.green);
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
    }

    // Observer: info panel
    public void OnPartSelected(string id)
    {
        var p = System.Array.Find(data.parts, x => x.id == id);
        if (p != null) info.text = p.name + "\n\n" + p.info;
    }

    void Click(Ray ray)
    {
        if (!Physics.Raycast(ray, out var hit, 10)) return;
        if (buttons.TryGetValue(hit.collider, out var action)) action();
        else if (heart != null && heart.Parts.TryGetValue(hit.collider, out var id)) selection.Select(id);
    }

    void Update()
    {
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
