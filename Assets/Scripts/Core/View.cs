using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Kamera ve pixel gorunum: dunya 320x180 RenderTexture'a cizilir; dunya uzerindeki etiket yazilari (WorldLabel).

// Oyun dunyasi 320x180 RenderTexture'a cizilir (gercek pixel gorunum); yazilar ayri, yuksek cozunurluklu canvas'ta.
public class View : MonoBehaviour
{
    public static View I;
    public const float HalfH = 5.625f, HalfW = 10f;
    public Camera cam, uiCam;
    public RenderTexture rt;
    public RawImage raw;
    public Canvas canvas;
    public RectTransform labels;
    public Transform target;
    public Rect bounds = new Rect(-100, -100, 200, 200);
    Vector3 camPos;

    public static void Create()
    {
        var go = new GameObject("View");
        I = go.AddComponent<View>();
        I.Build();
    }

    void Build()
    {
        rt = new RenderTexture(320, 180, 16) { filterMode = FilterMode.Point };
        rt.Create();
        var cg = new GameObject("WorldCam");
        cam = cg.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = HalfH;
        cam.targetTexture = rt;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.08f, .07f, .11f);
        cam.cullingMask = ~(1 << 5);
        cg.transform.position = new Vector3(0, 0, -10);

        var ug = new GameObject("UICam");
        uiCam = ug.AddComponent<Camera>();
        uiCam.orthographic = true;
        uiCam.clearFlags = CameraClearFlags.SolidColor;
        uiCam.backgroundColor = Color.black;
        uiCam.cullingMask = 1 << 5;
        uiCam.depth = 10;
        ug.transform.position = new Vector3(5000, 0, -10);

        var c = UI.Make("Canvas", null);
        canvas = c.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = uiCam;
        canvas.planeDistance = 5;
        var sc = c.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1280, 720);
        sc.matchWidthOrHeight = 0.5f;
        c.AddComponent<GraphicRaycaster>();
        if (FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var rg = UI.Make("World", c.transform);
        raw = rg.AddComponent<RawImage>();
        raw.texture = rt;
        UI.Stretch(raw.rectTransform);
        var f = rg.AddComponent<AspectRatioFitter>();
        f.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        f.aspectRatio = 16f / 9f;
        labels = UI.Make("Labels", rg.transform).GetComponent<RectTransform>();
        UI.Stretch(labels);
    }

    public void Snap()
    {
        if (target) camPos = target.position + Vector3.up * 1.2f;
        Apply();
    }

    void LateUpdate()
    {
        if (target)
        {
            Vector3 want = target.position + Vector3.up * 1.2f;
            camPos = Vector3.Lerp(camPos, want, 1 - Mathf.Exp(-7f * Time.deltaTime));
        }
        Apply();
    }

    void Apply()
    {
        float x = bounds.width <= HalfW * 2 ? bounds.center.x : Mathf.Clamp(camPos.x, bounds.xMin + HalfW, bounds.xMax - HalfW);
        float y = bounds.height <= HalfH * 2 ? bounds.center.y : Mathf.Clamp(camPos.y, bounds.yMin + HalfH, bounds.yMax - HalfH);
        if (shakeT > 0)
        {
            shakeT -= Time.unscaledDeltaTime;
            x += Random.Range(-shakeA, shakeA); y += Random.Range(-shakeA, shakeA);
        }
        cam.transform.position = new Vector3(Mathf.Round(x * 16) / 16, Mathf.Round(y * 16) / 16, -10);
    }

    float shakeT, shakeA;
    public void Shake(float amount, float dur) { shakeA = amount; shakeT = dur; }

    public Vector2 ToLabel(Vector3 w, out bool onScreen)
    {
        Vector3 v = cam.WorldToViewportPoint(w);
        onScreen = v.x > -0.05f && v.x < 1.05f && v.y > -0.05f && v.y < 1.1f;
        var r = raw.rectTransform.rect;
        return new Vector2((v.x - .5f) * r.width, (v.y - .5f) * r.height);
    }

    // Test icin: dunya + arayuzu 1280x720 PNG olarak kaydeder.
    public void Shot(string path)
    {
        var big = new RenderTexture(1280, 720, 24);
        uiCam.targetTexture = big;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        uiCam.Render();
        RenderTexture.active = big;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        RenderTexture.active = null;
        uiCam.targetTexture = null;
        Destroy(big);
        Destroy(tex);
    }
}

// Dunyadaki bir nesnenin ustunde, net okunan yazi (ekran cozunurlugunde).
public class WorldLabel : MonoBehaviour
{
    public Text text;
    public Vector2 offset;
    public bool visible = true;

    public static WorldLabel Add(GameObject owner, string s, Vector2 offset, int size, Color c)
    {
        var wl = owner.AddComponent<WorldLabel>();
        var g = UI.Make("L_" + owner.name, View.I.labels);
        wl.text = UI.AddText(g, s, Mathf.Max(size, 20), c, TextAnchor.LowerCenter);
        wl.text.horizontalOverflow = HorizontalWrapMode.Overflow;
        wl.text.verticalOverflow = VerticalWrapMode.Overflow;
        UI.Shade(g, 2);
        var rt = (RectTransform)g.transform;
        rt.sizeDelta = new Vector2(400, 40);
        rt.pivot = new Vector2(.5f, 0);
        wl.offset = offset;
        TextPlate.Add(wl.text);   // beyaz sahnede beyaz yazi kaybolmasin
        return wl;
    }

    void LateUpdate()
    {
        if (!text) return;
        var p = View.I.ToLabel((Vector2)transform.position + offset, out bool on);
        text.enabled = visible && on && gameObject.activeInHierarchy;
        text.rectTransform.anchoredPosition = p;
    }

    void OnDisable() { if (text) text.enabled = false; }
    void OnDestroy() { if (text) Destroy(text.gameObject); }
}
