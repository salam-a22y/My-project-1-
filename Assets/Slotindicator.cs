using UnityEngine;

/// <summary>
/// Attach to the same GameObject as SnapZone.
/// Draws a glowing ring around the slot using a procedural mesh + color material.
/// </summary>
public class SlotIndicator : MonoBehaviour
{
    [Header("Ring Settings")]
    public float ringRadius    = 0.15f;
    public float ringThickness = 0.02f;
    public int   ringSegments  = 64;

    [Header("Colors")]
    public Color idleColor  = new Color(0.2f, 0.6f, 1f,  1f);
    public Color readyColor = new Color(0.2f, 1f,  0.4f, 1f);

    [Header("Pulse")]
    public float pulseSpeed  = 2f;
    public float pulseAmount = 0.3f;

    // ── Internal ──────────────────────────────────────────────────────────
    GameObject   _ringGO;
    MeshRenderer _renderer;
    MaterialPropertyBlock _mpb;   // edit material properties without instancing issues
    bool         _glowing = false;
    bool         _ready   = false;

    void Awake()
    {
        BuildRing();
        _mpb = new MaterialPropertyBlock();
        _ringGO.SetActive(false);
    }

    void Update()
    {
        if (!_glowing) return;

        float t     = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
        Color base_ = _ready ? readyColor : idleColor;
        // Pulse between half brightness and full brightness
        Color col   = Color.Lerp(base_ * (1f - pulseAmount), base_, t);

        // MaterialPropertyBlock works on any shader and updates in real time
        _mpb.SetColor("_Color", col);
        _renderer.SetPropertyBlock(_mpb);
    }

    public void ShowIdle()  { _glowing = true;  _ready = false; _ringGO.SetActive(true);  ApplyColor(); }
    public void ShowReady() { _glowing = true;  _ready = true;  _ringGO.SetActive(true);  ApplyColor(); }
    public void Hide()      { _glowing = false; _ready = false; _ringGO.SetActive(false); }

    void ApplyColor()
    {
        if (_mpb == null) _mpb = new MaterialPropertyBlock();
        Color col = _ready ? readyColor : idleColor;
        _mpb.SetColor("_Color", col);
        _renderer.SetPropertyBlock(_mpb);
    }

    void BuildRing()
    {
        _ringGO = new GameObject("_SlotRing");
        _ringGO.transform.SetParent(null, false);   // attach to scene root first
        _ringGO.transform.position = transform.position;
        _ringGO.transform.rotation = transform.rotation;
        _ringGO.transform.localScale = Vector3.one;     // guaranteed clean scale
        _ringGO.transform.SetParent(transform, true);   // now reparent keeping world transform

        MeshFilter mf = _ringGO.AddComponent<MeshFilter>();
        _renderer     = _ringGO.AddComponent<MeshRenderer>();

        // GUI/Unlit color shader — fully controllable color at runtime
        Material mat  = new Material(Shader.Find("Unlit/Color"));
        _renderer.sharedMaterial        = mat;
        _renderer.shadowCastingMode     = UnityEngine.Rendering.ShadowCastingMode.Off;
        _renderer.receiveShadows        = false;

        mf.mesh = BuildRingMesh();
    }

    Mesh BuildRingMesh()
    {
        Mesh      mesh  = new Mesh();
        int       segs  = ringSegments;
        Vector3[] verts = new Vector3[segs * 2];
        int[]     tris  = new int[segs * 6];
        Vector2[] uvs   = new Vector2[segs * 2];

        float inner = ringRadius - ringThickness * 0.5f;
        float outer = ringRadius + ringThickness * 0.5f;

        for (int i = 0; i < segs; i++)
        {
            float a   = (float)i / segs * Mathf.PI * 2f;
            float cos = Mathf.Cos(a);
            float sin = Mathf.Sin(a);

            verts[i * 2]     = new Vector3(cos * inner, 0, sin * inner);
            verts[i * 2 + 1] = new Vector3(cos * outer, 0, sin * outer);
            uvs[i * 2]       = new Vector2((float)i / segs, 0);
            uvs[i * 2 + 1]   = new Vector2((float)i / segs, 1);

            int next = (i + 1) % segs;
            int ti   = i * 6;
            tris[ti]     = i * 2;
            tris[ti + 1] = next * 2;
            tris[ti + 2] = i * 2 + 1;
            tris[ti + 3] = next * 2;
            tris[ti + 4] = next * 2 + 1;
            tris[ti + 5] = i * 2 + 1;
        }

        mesh.vertices  = verts;
        mesh.triangles = tris;
        mesh.uv        = uvs;
        mesh.RecalculateNormals();
        return mesh;
    }
}