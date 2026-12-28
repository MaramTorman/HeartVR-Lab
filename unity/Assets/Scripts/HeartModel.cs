using System.Collections.Generic;
using UnityEngine;

// Builds the 3D heart, animates blood flow, and highlights the selection (observer)
public class HeartModel : MonoBehaviour, IHeartObserver
{
    public readonly Dictionary<Collider, string> Parts = new Dictionary<Collider, string>();
    readonly List<(Renderer r, string id, Color c)> pieces = new List<(Renderer, string, Color)>();
    readonly List<(Transform t, Vector3[] path, float offset)> cells = new List<(Transform, Vector3[], float)>();

    static readonly Color Blue = new Color(.2f, .35f, .85f), Red = new Color(.85f, .15f, .15f);

    GameObject flow; float time; bool playing;

    public void Play() { flow.SetActive(true); playing = true; }
    public void Pause() => playing = false;
    public void Restart() { time = 0; Play(); }
    public void Stop() { playing = false; time = 0; flow.SetActive(false); }

    public void Build()
    {
        flow = new GameObject("Flow");
        flow.transform.SetParent(transform, false);
        // Viewer's left = patient's right side
        Chamber("RA", V(-.28f, .15f, 0), V(.42f, .40f, .40f), 0, new Color(.35f, .45f, .75f));
        Chamber("LA", V(.26f, .20f, .08f), V(.40f, .34f, .36f), 0, new Color(.80f, .40f, .40f));
        Chamber("RV", V(-.17f, -.22f, -.04f), V(.44f, .62f, .42f), 25, new Color(.40f, .35f, .65f));
        Chamber("LV", V(.18f, -.25f, .03f), V(.48f, .72f, .46f), 25, new Color(.70f, .20f, .25f));

        Vessel("VC", Blue, .13f, V(-.36f, .70f, 0), V(-.34f, .25f, 0));
        Vessel("VC", Blue, .13f, V(-.34f, -.60f, .1f), V(-.33f, .05f, 0));
        Vessel("AO", Red, .15f, V(.08f, .05f, .05f), V(-.02f, .55f, .05f), V(.12f, .72f, .1f), V(.34f, .60f, .15f), V(.36f, .30f, .2f));
        Vessel("PA", Blue, .14f, V(-.08f, .02f, -.18f), V(.03f, .38f, -.15f), V(.30f, .46f, -.05f), V(.55f, .48f, .05f));
        Vessel("PV", Red, .08f, V(.65f, .28f, .08f), V(.35f, .22f, .08f));
        Vessel("PV", Red, .08f, V(.65f, .12f, .08f), V(.35f, .16f, .08f));

        Valve("TRI", V(-.23f, -.02f, -.28f));
        Valve("PUL", V(-.08f, .06f, -.29f));
        Valve("MIT", V(.22f, .01f, -.28f));
        Valve("AOR", V(.08f, .10f, -.27f));

        var legend = new GameObject("Legend").AddComponent<TextMesh>();
        legend.transform.SetParent(flow.transform, false);
        legend.transform.localPosition = V(0, -.68f, -.3f);
        legend.text = "Blue: oxygen-poor   Red: oxygen-rich";
        legend.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        legend.GetComponent<MeshRenderer>().sharedMaterial = legend.font.material;
        legend.anchor = TextAnchor.MiddleCenter; legend.fontSize = 60; legend.characterSize = .009f;

        // Flow paths are drawn just in front of the heart so they stay visible
        const float z = -.32f;
        Flow(Blue, V(-.36f, .70f, z), V(-.30f, .15f, z), V(-.20f, -.30f, z), V(-.08f, .02f, z), V(.03f, .40f, z), V(.55f, .48f, z));
        Flow(Red, V(.65f, .22f, z), V(.26f, .20f, z), V(.20f, -.35f, z), V(.08f, .05f, z), V(-.02f, .58f, z), V(.34f, .62f, z));
        flow.SetActive(false);
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    GameObject Shape(PrimitiveType type, Color color, string id)
    {
        var g = GameObject.CreatePrimitive(type);
        g.transform.SetParent(transform, false);
        var r = g.GetComponent<Renderer>();
        r.material.color = color;
        if (id != null) { pieces.Add((r, id, color)); Parts[g.GetComponent<Collider>()] = id; }
        return g;
    }

    void Valve(string id, Vector3 pos)
    {
        var t = Shape(PrimitiveType.Sphere, Color.white, id).transform;
        t.localPosition = pos; t.localScale = V(.11f, .05f, .08f);
    }

    void Chamber(string id, Vector3 pos, Vector3 size, float tilt, Color c)
    {
        var t = Shape(PrimitiveType.Sphere, c, id).transform;
        t.localPosition = pos; t.localScale = size;
        t.localRotation = Quaternion.Euler(0, 0, tilt);
    }

    void Vessel(string id, Color c, float width, params Vector3[] p)
    {
        for (int i = 0; i < p.Length - 1; i++)
        {
            var t = Shape(PrimitiveType.Capsule, c, id).transform;
            Vector3 d = p[i + 1] - p[i];
            t.localPosition = (p[i] + p[i + 1]) / 2;
            t.localRotation = Quaternion.FromToRotation(Vector3.up, d);
            t.localScale = V(width, (d.magnitude + width) / 2, width);
        }
    }

    void Flow(Color c, params Vector3[] path)
    {
        for (int i = 0; i < 14; i++)
        {
            var g = Shape(PrimitiveType.Sphere, Color.Lerp(c, Color.white, .35f), null);
            g.GetComponent<Collider>().enabled = false;
            g.transform.localScale = Vector3.one * .045f;
            g.transform.SetParent(flow.transform, false);
            cells.Add((g.transform, path, i / 14f));
        }
    }

    public void OnPartSelected(string id)
    {
        foreach (var p in pieces) p.r.material.color = p.id == id ? Color.yellow : p.c;
    }

    void Update()
    {
        if (playing) time += Time.deltaTime;
        foreach (var (t, path, offset) in cells)
        {
            float s = Mathf.Repeat(time * .15f + offset, 1) * (path.Length - 1);
            int i = Mathf.Min((int)s, path.Length - 2);
            t.localPosition = Vector3.Lerp(path[i], path[i + 1], s - i);
        }
        float beat = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Time.time * 7.5f)), 4); // ~72 bpm
        transform.localScale = Vector3.one * (1 + .04f * beat);
    }
}
