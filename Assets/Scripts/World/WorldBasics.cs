using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Kucuk dunya bilesenleri: hareket eden nesne, kare animasyonu, parallax, toz bulutu, gecici nesne, yanip sonme.

// Iki nokta arasinda gidip gelen nesne (zarf, platform).
public class Mover : MonoBehaviour
{
    public Vector2 a, b, vel;
    public float speed = 2, wait;
    public bool paused;
    float t, waitT; int dir = 1;
    Rigidbody2D rb;

    public static Mover Add(GameObject g, Vector2 a, Vector2 b, float speed, float wait = 0, bool solid = false)
    {
        var m = g.AddComponent<Mover>();
        m.a = a; m.b = b; m.speed = speed; m.wait = wait;
        if (solid) { m.rb = g.AddComponent<Rigidbody2D>(); m.rb.bodyType = RigidbodyType2D.Kinematic; m.rb.interpolation = RigidbodyInterpolation2D.Interpolate; }
        g.transform.position = a;
        return m;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (paused) return;
        if (waitT > 0) { waitT -= dt; vel = Vector2.zero; return; }
        float len = Mathf.Max(.01f, (b - a).magnitude);
        t += dir * speed * dt / len;
        if (t >= 1) { t = 1; dir = -1; waitT = wait; }
        if (t <= 0) { t = 0; dir = 1; waitT = wait; }
        Vector2 p = Vector2.Lerp(a, b, t);
        vel = (p - (Vector2)transform.position) / dt;
        if (rb) rb.MovePosition(p); else transform.position = p;
    }
}

public class Anim : MonoBehaviour
{
    public Sprite[] frames; public float fps = 4;
    SpriteRenderer sr; float t;
    public static Anim Add(SpriteRenderer sr, Sprite[] f, float fps) { var a = sr.gameObject.AddComponent<Anim>(); a.frames = f; a.fps = fps; a.sr = sr; return a; }
    void Update() { t += Time.deltaTime; if (frames.Length > 0) sr.sprite = frames[(int)(t * fps) % frames.Length]; }
}

// Arka plan katmani: kamerayla oranli kayar (1 = kameraya yapisik, 0 = dunyaya sabit).
public class Parallax : MonoBehaviour
{
    public Vector2 basePos, factor;
    void LateUpdate()
    {
        var c = View.I.cam.transform.position;
        transform.position = new Vector3(basePos.x + c.x * factor.x, basePos.y + c.y * factor.y, transform.position.z);
    }
}

// Toz bulutu: ziplama / inis / toplama efekti.
public class Puff : MonoBehaviour
{
    Vector2 v; float life, max; SpriteRenderer sr; Color col;
    public static void Spawn(Vector2 p, int n, Transform parent, Color? c = null)
    {
        for (int i = 0; i < n; i++)
        {
            var s = Art.Put("toz", p + new Vector2(UnityEngine.Random.Range(-.25f, .25f), .05f), 11, parent);
            var f = s.gameObject.AddComponent<Puff>();
            f.sr = s; f.col = c ?? new Color(1, 1, 1, .8f); s.color = f.col;
            f.v = new Vector2(UnityEngine.Random.Range(-1.6f, 1.6f), UnityEngine.Random.Range(.4f, 1.8f));
            f.max = UnityEngine.Random.Range(.25f, .45f);
        }
    }
    void Update()
    {
        life += Time.deltaTime;
        transform.position += (Vector3)(v * Time.deltaTime);
        v *= .9f;
        sr.color = new Color(col.r, col.g, col.b, col.a * (1 - life / max));
        if (life > max) Destroy(gameObject);
    }
}

public static class GoExt
{
    public static GameObject AddComponentAndParent(this GameObject g, Transform parent) { g.transform.SetParent(parent, false); return g; }
}

// Sureli nesne: omru bitmeden once yanip soner, sonra yok olur.
public class Temp : MonoBehaviour
{
    public float life; SpriteRenderer sr; float t;
    public static Temp Add(GameObject g, float life) { var x = g.AddComponent<Temp>(); x.life = life; x.sr = g.GetComponent<SpriteRenderer>(); return x; }
    public void Restart(float l) { life = l; t = 0; }
    void Update()
    {
        t += Time.deltaTime;
        if (sr && life - t < .8f) sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, Mathf.Repeat(t, .16f) < .08f ? .35f : 1f);
        if (t >= life) Destroy(gameObject);
    }
}

// Iki kareli goz kirpma: cogu zaman acik, ara ara 0.12 sn kapali.
public class Blink : MonoBehaviour
{
    Sprite a, b; SpriteRenderer sr; float t, next;
    public static Blink Add(SpriteRenderer sr, string baseName)
    {
        var k = sr.gameObject.AddComponent<Blink>();
        k.sr = sr; k.a = Art.S(baseName + "0"); k.b = Art.S(baseName + "1");
        k.next = UnityEngine.Random.Range(1.5f, 3.5f);
        return k;
    }
    public void Set(string baseName) { a = Art.S(baseName + "0"); b = Art.S(baseName + "1"); sr.sprite = a; }
    void Update()
    {
        t += Time.deltaTime;
        if (t > next) { t = 0; next = UnityEngine.Random.Range(2f, 4.5f); }
        sr.sprite = t < .12f ? b : a;
    }
}
