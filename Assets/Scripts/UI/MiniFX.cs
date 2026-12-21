using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Mini oyunlar icin ortak gorsel efekt yardimcilari (parcacik, dalga, ziplama, ucan yazi).
// Tamami Time.unscaledDeltaTime ile calisir; oyun duraklatilsa ya da kilitli olsa bile akici oynar.
public partial class UI
{
    public void UiBurst(Transform parent, Vector2 pos, Color col, int count = 8, string sprite = "ui_yildiz", float speed = 180f, float size = 18f)
    {
        if (!parent) return;
        for (int i = 0; i < count; i++)
        {
            float ang = (i * (360f / count) + UnityEngine.Random.Range(-22f, 22f)) * Mathf.Deg2Rad;
            float sp = speed * UnityEngine.Random.Range(.55f, 1.15f);
            Vector2 v = new Vector2(Mathf.Cos(ang) * sp, Mathf.Sin(ang) * sp + 40f);
            float sz = size * UnityEngine.Random.Range(.75f, 1.25f);
            var im = Spr(parent, sprite, pos, new Vector2(sz, sz));
            im.color = col;
            im.raycastTarget = false;
            StartCoroutine(UiParticleCo(im, v, UnityEngine.Random.Range(.32f, .55f)));
        }
    }

    IEnumerator UiParticleCo(Image im, Vector2 v, float dur)
    {
        if (!im) yield break;
        Color c0 = im.color;
        float t = 0, rot = UnityEngine.Random.Range(-260f, 260f);
        while (t < dur && im)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            v.y -= 420f * dt;
            im.rectTransform.anchoredPosition += v * dt;
            im.rectTransform.localRotation = Quaternion.Euler(0, 0, t * rot);
            float k = 1f - Mathf.Clamp01(t / dur);
            im.color = new Color(c0.r, c0.g, c0.b, c0.a * k);
            im.rectTransform.localScale = Vector3.one * (.4f + .6f * k);
            yield return null;
        }
        if (im) Destroy(im.gameObject);
    }

    public void UiRipple(Transform parent, Vector2 pos, Color col, float fromSz = 36f, float toSz = 165f, float dur = .36f)
    {
        if (!parent) return;
        var im = Spr(parent, "ui_dalga", pos, new Vector2(fromSz, fromSz));
        im.color = col;
        im.raycastTarget = false;
        StartCoroutine(UiRippleCo(im, fromSz, toSz, dur));
    }

    IEnumerator UiRippleCo(Image im, float fromSz, float toSz, float dur)
    {
        if (!im) yield break;
        Color c0 = im.color;
        float t = 0;
        while (t < dur && im)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / dur);
            float s = Mathf.Lerp(fromSz, toSz, 1f - (1f - k) * (1f - k));
            im.rectTransform.sizeDelta = new Vector2(s, s);
            im.color = new Color(c0.r, c0.g, c0.b, c0.a * (1f - k));
            yield return null;
        }
        if (im) Destroy(im.gameObject);
    }

    public void UiFloatText(Transform parent, Vector2 pos, string text, Color col, int fs = 24)
    {
        if (!parent) return;
        var t = Lbl(parent, text, fs, col, pos, new Vector2(260, 42), TextAnchor.MiddleCenter, true);
        t.raycastTarget = false;
        StartCoroutine(UiFloatCo(t, pos, .65f));
    }

    IEnumerator UiFloatCo(Text tx, Vector2 start, float dur)
    {
        if (!tx) yield break;
        Color c0 = tx.color;
        float t = 0;
        while (t < dur && tx)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / dur);
            tx.rectTransform.anchoredPosition = start + new Vector2(0, k * 48f);
            float a = k < .65f ? 1f : 1f - (k - .65f) / .35f;
            tx.color = new Color(c0.r, c0.g, c0.b, a);
            yield return null;
        }
        if (tx) Destroy(tx.gameObject);
    }

    public void UiSquash(Transform tr, float sx = 1.18f, float sy = .84f, float dur = .18f)
    {
        if (tr) StartCoroutine(UiSquashCo(tr, sx, sy, dur));
    }

    IEnumerator UiSquashCo(Transform tr, float sx, float sy, float dur)
    {
        float t = 0;
        while (t < dur && tr)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / dur);
            float e = Mathf.Sin(k * Mathf.PI);
            tr.localScale = new Vector3(Mathf.Lerp(1f, sx, e), Mathf.Lerp(1f, sy, e), 1f);
            yield return null;
        }
        if (tr) tr.localScale = Vector3.one;
    }

    readonly System.Collections.Generic.HashSet<RectTransform> shaking = new System.Collections.Generic.HashSet<RectTransform>();

    public void UiShake(RectTransform rt, float amp = 8f, float dur = .22f)
    {
        // ust uste iki sarsinti baslangic yerini kaydirmasin
        shaking.RemoveWhere(r => !r);
        if (rt && shaking.Add(rt)) StartCoroutine(UiShakeCo(rt, amp, dur));
    }

    IEnumerator UiShakeCo(RectTransform rt, float amp, float dur)
    {
        Vector2 p0 = rt.anchoredPosition;
        float t = 0;
        while (t < dur && rt)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - Mathf.Clamp01(t / dur);
            rt.anchoredPosition = p0 + new Vector2(Mathf.Sin(t * 72f) * amp * k, Mathf.Cos(t * 58f) * amp * .45f * k);
            yield return null;
        }
        if (rt) rt.anchoredPosition = p0;
        shaking.Remove(rt);
    }
}
