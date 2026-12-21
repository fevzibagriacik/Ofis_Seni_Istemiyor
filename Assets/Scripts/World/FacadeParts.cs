using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Gun 3 dis cephe ve son gun parcalari: ruzgar (Gust), cam silme sepeti (Gondola), muhur presi (Crusher).

// Ruzgar: sakin -> uyari (cizgiler, ses) -> esinti (iter). Karsi yone yuruyen yerinde kalir.
public class Gust : MonoBehaviour
{
    public Rect r; public int dir = -1; public float strength = 4.6f, calm = 2.6f, warn = 1.0f, blow = 1.6f;
    float t; int state;
    readonly List<SpriteRenderer> streaks = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> papers = new List<SpriteRenderer>();   // ruzgar yonunde ucusan ofis kagitlari
    Func<Vector2, float> fn;
    public bool Blowing => state == 2;

    public static Gust Add(Transform parent, Rect r, int dir, float phase)
    {
        var g = new GameObject("Ruzgar"); g.transform.SetParent(parent, false);
        var w = g.AddComponent<Gust>(); w.r = r; w.dir = dir; w.t = phase;
        for (int i = 0; i < 9; i++)
        {
            var sr = Art.Put("ruzgar", r.center, 14, g.transform);
            sr.enabled = false; w.streaks.Add(sr);
        }
        for (int i = 0; i < 7; i++)
        {
            var sr = Art.Put("kagit", r.center, 14, g.transform);
            sr.enabled = false; w.papers.Add(sr);
        }
        return w;
    }

    void OnEnable() { fn = F; Push.all.Add(fn); }
    void OnDisable() { Push.all.Remove(fn); }
    float F(Vector2 p) => state == 2 && r.Contains(p + Vector2.up * .5f) ? dir * strength : 0;

    void Update()
    {
        if (Game.I.locked > 0 || UI.PauseBlock) return;
        float dt = Time.deltaTime;
        t += dt;
        float len = state == 0 ? calm : state == 1 ? warn : blow;
        if (t >= len)
        {
            t = 0; state = (state + 1) % 3;
            var p = Player.I;
            if (state == 1 && p && r.Contains(p.rb.position + Vector2.up * .5f)) Sfx.Play("ruzgar", .55f);
        }
        for (int i = 0; i < streaks.Count; i++)
        {
            var sr = streaks[i];
            bool on = state > 0;
            sr.enabled = on;
            if (!on) continue;
            float sp = state == 2 ? 16 : 6;
            float k = Mathf.Repeat(t * sp / r.width + i * .37f, 1);
            float x = dir > 0 ? r.xMin + k * r.width : r.xMax - k * r.width;
            float y = r.yMin + Mathf.Repeat(i * .618f, 1) * r.height;
            sr.transform.position = new Vector2(x, y);
            sr.color = new Color(1, 1, 1, state == 2 ? .85f : .4f);
        }
        // kagit parcaciklari: uyari aninda 2 tanesi yavasca kipirdar, esintide hepsi ruzgar yonunde ucar ve doner
        for (int i = 0; i < papers.Count; i++)
        {
            var sr = papers[i];
            bool on = state == 2 || (state == 1 && i < 2);
            sr.enabled = on;
            if (!on) continue;
            float sp = state == 2 ? 11 : 2.5f;
            float k = Mathf.Repeat(t * sp / (r.width + 2) + i * .29f, 1);
            float x = dir > 0 ? r.xMin - 1 + k * (r.width + 2) : r.xMax + 1 - k * (r.width + 2);
            float y = r.yMin + .3f + Mathf.Repeat(i * .43f, 1) * (r.height - .4f) + Mathf.Sin(t * 7 + i * 1.7f) * .25f;
            sr.transform.position = new Vector2(x, y);
            sr.transform.rotation = Quaternion.Euler(0, 0, (t * 420 + i * 60) * -dir);
            sr.color = new Color(1, 1, 1, Mathf.Clamp01(Mathf.Min(k, 1 - k) * 6) * (state == 2 ? 1f : .6f));
        }
    }
}

// Cam temizlik sepeti: tek yonlu, uzerinde durulur. Hareketliyse Mover (iki nokta arasi), degilse vinçle tasinir.
public class Gondola : MonoBehaviour
{
    public Rigidbody2D rb; public Mover m;
    public bool Busy { get; private set; }
    float ropeTop; readonly List<SpriteRenderer> ropes = new List<SpriteRenderer>();
    public static Gondola Add(Transform parent, Vector2 pos, float ropeTop)
    {
        var g = new GameObject("Sepet"); g.transform.SetParent(parent, false); g.transform.position = pos;
        var vis = Art.Put("sepet", Vector2.zero, 11, g.transform);
        vis.transform.localPosition = new Vector3(0, -.25f, 0);
        var col = g.AddComponent<BoxCollider2D>(); col.size = new Vector2(2.9f, .25f); col.offset = new Vector2(0, -.125f);
        col.usedByEffector = true;
        var e = g.AddComponent<PlatformEffector2D>(); e.useOneWay = true; e.surfaceArc = 170;
        var gd = g.AddComponent<Gondola>();
        gd.rb = g.AddComponent<Rigidbody2D>(); gd.rb.bodyType = RigidbodyType2D.Kinematic; gd.rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        gd.m = g.AddComponent<Mover>(); gd.m.paused = true; gd.m.a = gd.m.b = pos;
        gd.ropeTop = ropeTop;
        if (ropeTop > pos.y)
            foreach (float dx in new[] { -1.35f, 1.35f })
            {
                var rope = Art.Put("halat", new Vector2(dx, .5f), 3, g.transform);
                rope.drawMode = SpriteDrawMode.Tiled; rope.size = new Vector2(.125f, 40);
                rope.transform.localPosition = new Vector3(dx, .5f, 0);
                gd.ropes.Add(rope);
            }
        gd.LateUpdate();
        return gd;
    }

    // halat sepetle kisalir/uzar: ust ucu hep ropeTop'ta
    void LateUpdate()
    {
        float len = Mathf.Max(.1f, ropeTop - transform.position.y - .5f);
        foreach (var r in ropes) r.size = new Vector2(.125f, len);
    }

    public IEnumerator MoveTo(float y, float sp)
    {
        Busy = true;
        while (Mathf.Abs(rb.position.y - y) > .01f)
        {
            Vector2 p = rb.position;
            Vector2 n = Vector2.MoveTowards(p, new Vector2(p.x, y), sp * Time.fixedDeltaTime);
            m.vel = (n - p) / Time.fixedDeltaTime;
            rb.MovePosition(n);
            yield return new WaitForFixedUpdate();
        }
        m.vel = Vector2.zero;
        Busy = false;
    }
}

// Dev muhur (son gun): bekler, titrer, iner (altinda kalan "REDDEDILDI"), yavasca kalkar. Ustune binilir: asansor gibi tasir.
public class Crusher : MonoBehaviour
{
    float floorY, topY, wait, t; int state;   // 0 yukarida bekle, 1 titre, 2 in, 3 asagida bekle, 4 kalk
    Rigidbody2D rb; Mover m; SpriteRenderer sr, shadow, mark;
    const float HalfW = 1.0f;
    public static Crusher Add(Transform parent, float x, float floorY, float topY, float wait, float phase)
    {
        var g = new GameObject("Muhur"); g.transform.SetParent(parent, false); g.transform.position = new Vector2(x, topY);
        var c = g.AddComponent<Crusher>();
        c.floorY = floorY; c.topY = topY; c.wait = wait; c.t = phase;
        c.sr = Art.Put("muhur", Vector2.zero, 9, g.transform); c.sr.transform.localPosition = Vector3.zero;
        var col = g.AddComponent<BoxCollider2D>(); col.size = new Vector2(2f, 1.8f); col.offset = new Vector2(0, .9f);
        c.rb = g.AddComponent<Rigidbody2D>(); c.rb.bodyType = RigidbodyType2D.Kinematic; c.rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        c.m = g.AddComponent<Mover>(); c.m.paused = true; c.m.a = c.m.b = new Vector2(x, topY);
        c.shadow = Art.Put("golge", new Vector2(x, floorY), 2, parent);
        c.mark = Art.Put("muhur_iz", new Vector2(x, floorY - .02f), 1, parent); c.mark.enabled = false;
        return c;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (Game.I.locked > 0 || UI.PauseBlock) { m.vel = Vector2.zero; return; }
        t += dt;
        Vector2 p = rb.position, n = p;
        switch (state)
        {
            case 0: if (t > wait) { t = 0; state = 1; } break;
            case 1:
                n = new Vector2(p.x, topY);
                sr.transform.localPosition = new Vector3(Mathf.Round(Mathf.Sin(t * 60) * 1.5f) / 16f, 0, 0);
                if (t > .5f) { t = 0; state = 2; sr.transform.localPosition = Vector3.zero; }
                break;
            case 2:
                n = Vector2.MoveTowards(p, new Vector2(p.x, floorY), 20 * dt);
                Squash(n.y);
                if (n.y <= floorY + .001f) { t = 0; state = 3; Sfx.Play("ezilme", .55f); mark.enabled = true; View.I.Shake(.12f, .18f); }
                break;
            case 3: if (t > .7f) { t = 0; state = 4; } break;
            case 4:
                n = Vector2.MoveTowards(p, new Vector2(p.x, topY), 2.4f * dt);
                if (n.y >= topY - .001f) { t = 0; state = 0; }
                break;
        }
        m.vel = (n - p) / dt;
        rb.MovePosition(n);
        float k = Mathf.InverseLerp(topY, floorY, n.y);
        shadow.color = new Color(1, 1, 1, .25f + .75f * k);
        shadow.transform.localScale = new Vector3(.6f + .4f * k, 1, 1);
    }

    void Squash(float bottom)
    {
        var pl = Player.I;
        if (!pl || pl.dead) return;
        Vector2 pp = pl.rb.position;
        if (Mathf.Abs(pp.x - rb.position.x) < HalfW + .15f && pp.y > floorY - .3f && pp.y < bottom && bottom - pp.y < 1.15f)
            Game.I.Kill("Dev mühür indi: REDDEDİLDİ.", "Damgalandın");
    }
}
