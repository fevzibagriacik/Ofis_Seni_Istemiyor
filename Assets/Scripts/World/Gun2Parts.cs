using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Gun 2 (Bodrum Arsiv) dunya parcalari: itme alanlari, buhar jeti, karanlik bolge, arsiv arabasi, devrilen raf, dusen kutu.

// Oyuncuyu yatayda iten seyler (buhar, ruzgar). Player.FixedUpdate her adimda toplar.
public static class Push
{
    public static readonly List<Func<Vector2, float>> all = new List<Func<Vector2, float>>();
    public static float At(Vector2 p)
    {
        float s = 0;
        for (int i = all.Count - 1; i >= 0; i--) s += all[i](p);
        return s;
    }
}

public partial class Level
{
    // Dunyaya sabit dosenmis (kaymayan) desen: bina cephesi, raf duvari.
    public SpriteRenderer Tiled(string sprite, Vector2 pos, Vector2 size, int order, float alpha = 1)
    {
        var sr = Art.Put(sprite, pos, order, R);
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = size;
        sr.color = new Color(1, 1, 1, alpha);
        return sr;
    }

    // Goz kirpan NPC (0/1 kareleri) + isim etiketi.
    public SpriteRenderer Npc(string baseName, float x, float y, string label, Color? col = null, bool flip = false, int order = 8)
    {
        var sr = Art.Put(baseName + "0", new Vector2(x, y), order, R);
        sr.flipX = flip;
        Blink.Add(sr, baseName);
        if (label != null) Label(sr.gameObject, label, 1.45f, 17, col ?? new Color(.92f, .95f, 1f));
        return sr;
    }
}

// Buhar jeti: borudan yatay ufler, oyuncuyu geri iter (yurume hizindan guclu: gecilemez). Vana bulmacasiyla kapanir.
public class SteamJet : MonoBehaviour
{
    public Vector2 src; public int dir = 1; public float len = 10, strength = 10f, halfH = .75f;   // halfH: dikey etki (ziplayarak gecilmesin)
    public bool off;
    public Action onTouch;
    public Vector2 chimney;
    SpriteRenderer[] puffs; float t, sndT, chimT, fade = 1; bool touched;
    Func<Vector2, float> fn;

    public static SteamJet Add(Transform parent, Vector2 src, int dir, float len)
    {
        var g = new GameObject("BuharJeti"); g.transform.SetParent(parent, false); g.transform.position = src;
        var j = g.AddComponent<SteamJet>(); j.src = src; j.dir = dir; j.len = len;
        var mouth = Art.Put("boru_agiz", src + new Vector2(-dir * .3f, -.5f), 4, g.transform);
        mouth.flipX = dir < 0;
        int n = Mathf.CeilToInt(len / 3f);
        j.puffs = new SpriteRenderer[n];
        for (int i = 0; i < n; i++)
        {
            var sr = Art.Put("buhar_jet0", src + new Vector2(dir * (i * 3f + 1.5f), -.5f), 13, g.transform);
            sr.flipX = dir > 0;
            j.puffs[i] = sr;
        }
        return j;
    }

    void OnEnable() { fn = F; Push.all.Add(fn); }
    void OnDisable() { Push.all.Remove(fn); }

    float F(Vector2 p)
    {
        if (off) return 0;
        float d = (p.x - src.x) * dir;
        if (d < -.2f || d > len) return 0;
        if (p.y + .9f < src.y - .75f || p.y > src.y + halfH) return 0;
        if (!touched) { touched = true; onTouch?.Invoke(); }
        return dir * strength * (1 - .3f * Mathf.Clamp01(d / len));
    }

    public void Stop() { off = true; }

    void Update()
    {
        t += Time.deltaTime;
        fade = Mathf.MoveTowards(fade, off ? 0 : 1, Time.deltaTime * 1.5f);
        for (int i = 0; i < puffs.Length; i++)
        {
            var sr = puffs[i];
            sr.sprite = Art.S("buhar_jet" + (((int)(t * 9) + i) % 3));
            float wob = Mathf.Sin(t * 7 + i) * .04f;
            sr.transform.localScale = new Vector3(1, 1 + wob, 1);
            sr.color = new Color(1, 1, 1, fade * (.8f + .2f * Mathf.Sin(t * 11 + i * 2)));
        }
        var p = Player.I;
        if (!off && p && Game.I.locked == 0)
        {
            sndT -= Time.deltaTime;
            float dist = Vector2.Distance(p.rb.position, src + new Vector2(dir * len * .5f, 0));
            if (sndT <= 0 && dist < 12) { sndT = .62f; Sfx.Play("buhar", Mathf.Lerp(.32f, .05f, dist / 12)); }
        }
        if (off && chimney != Vector2.zero)
        {
            chimT -= Time.deltaTime;
            if (chimT <= 0) { chimT = .18f; Puff.Spawn(chimney, 2, transform.parent, new Color(1, 1, 1, .7f)); }
        }
    }
}

// Karanlik bolge: isik yokken ustunu siyah orter; Light() ile titreyip acilir, ampuller yanar.
public class DarkZone : MonoBehaviour
{
    readonly List<SpriteRenderer> parts = new List<SpriteRenderer>();
    readonly List<float> partA = new List<float>();
    readonly List<SpriteRenderer> bulbs = new List<SpriteRenderer>(), cones = new List<SpriteRenderer>();
    public bool lit;

    public static DarkZone Add(Transform parent, Rect r)
    {
        var g = new GameObject("Karanlik"); g.transform.SetParent(parent, false);
        var z = g.AddComponent<DarkZone>();
        // yumusak kenar: 3 serit (soldan saga koyulasir), sonra tam siyah
        float[] aa = { .35f, .6f, .82f };
        for (int i = 0; i < 3; i++) z.Rect(new Rect(r.x + i * .5f, r.y, .5f, r.height), aa[i]);
        z.Rect(new Rect(r.x + 1.5f, r.y, r.width - 1.5f, r.height), .97f);
        return z;
    }

    void Rect(Rect r, float a)
    {
        var sr = Art.Put("px", new Vector2(r.center.x, r.y), 60, transform);
        sr.transform.localScale = new Vector3(r.width * 16, r.height * 16, 1);
        sr.color = new Color(.02f, .02f, .05f, a);
        parts.Add(sr); partA.Add(a);
    }

    public void Bulb(SpriteRenderer b, SpriteRenderer cone) { bulbs.Add(b); cones.Add(cone); if (cone) cone.enabled = false; }

    public void Light() { if (lit) return; lit = true; StartCoroutine(On()); }

    void SetA(float k) { for (int i = 0; i < parts.Count; i++) parts[i].color = new Color(.02f, .02f, .05f, partA[i] * k); }

    IEnumerator On()
    {
        Sfx.Play("sigorta", .7f);
        float[] seq = { .2f, 1, .1f, 1, .35f, .9f, 0 };
        foreach (var k in seq)
        {
            SetA(k);
            foreach (var b in bulbs) b.sprite = Art.S(k < .5f ? "ampul1" : "ampul0");
            foreach (var c in cones) if (c) c.enabled = k < .5f;
            yield return new WaitForSeconds(k < .5f ? .09f : .13f);
        }
        SetA(0);
        foreach (var b in bulbs) b.sprite = Art.S("ampul1");
        foreach (var c in cones) if (c) c.enabled = true;
        foreach (var p in parts) p.enabled = false;
    }
}

// Arsiv arabasi: rafin onunde gidip gelir, carpinca iter (oldurmez).
public class Cart : MonoBehaviour
{
    float minX, maxX, speed, dir = 1, cool, sndT;
    SpriteRenderer sr;
    public static Cart Add(Transform parent, float minX, float maxX, float y, float speed)
    {
        var sr = Art.Put("arsiv_araba", new Vector2(minX, y), 7, parent);
        var c = sr.gameObject.AddComponent<Cart>();
        c.sr = sr; c.minX = minX; c.maxX = maxX; c.speed = speed;
        return c;
    }
    void Update()
    {
        if (Game.I.locked > 0 || UI.PauseBlock) return;
        float dt = Time.deltaTime;
        cool -= dt; sndT -= dt;
        var pos = (Vector2)transform.position;
        pos.x += dir * speed * dt;
        if (pos.x > maxX) { pos.x = maxX; dir = -1; }
        if (pos.x < minX) { pos.x = minX; dir = 1; }
        transform.position = pos;
        sr.flipX = dir < 0;
        var p = Player.I;
        if (!p || p.dead) return;
        Vector2 d = p.rb.position - pos;
        if (sndT <= 0 && Mathf.Abs(d.x) < 7 && Mathf.Abs(d.y) < 2) { sndT = .55f; Sfx.Play("tekerlek", .12f); }
        if (cool <= 0 && Mathf.Abs(d.x) < .85f && d.y > -.5f && d.y < .7f)
        {
            cool = .9f;
            p.Knock(new Vector2((d.x >= 0 ? 1 : -1) * 8, 6));
            Sfx.Play("vurulma", .4f);
            Puff.Spawn(p.rb.position + Vector2.up * .5f, 5, transform.parent, new Color(1, 1, 1, .8f));
        }
    }
}

// Arsiv rafi: oyuncu yaklasinca titrer (.45 sn), sonra ona dogru devrilir. Altinda kalan: ret.
// Devrilen raf yerde kalir: ustune cikilir (basamak).
public class TipShelf : MonoBehaviour
{
    float floorY, t, x0; int state, dir = 1;
    Rect trig; SpriteRenderer sr; BoxCollider2D lie;
    const float H = 2.75f;
    public static TipShelf Add(Transform parent, float x, float floorY, Rect trigger)
    {
        var sr = Art.Put("raf_dik", new Vector2(x, floorY), 6, parent);
        var s = sr.gameObject.AddComponent<TipShelf>();
        s.sr = sr; s.floorY = floorY; s.trig = trigger; s.x0 = x;
        return s;
    }
    void Update()
    {
        if (Game.I.locked > 0 || UI.PauseBlock) return;
        var p = Player.I;
        float dt = Time.deltaTime;
        float x = x0;
        switch (state)
        {
            case 0:
                if (p && !p.dead && trig.Contains(p.rb.position + Vector2.up * .5f))
                {
                    state = 1; t = 0; dir = p.rb.position.x >= x ? 1 : -1;
                    Sfx.Play("cizim", .6f); Sfx.Play("tekerlek", .4f);
                    Debug.Log("OFIS raf titriyor");
                }
                break;
            case 1:
                t += dt;
                sr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 50) * 3);
                if (Mathf.Repeat(t, .15f) < dt) Puff.Spawn(new Vector2(x, floorY + H), 2, transform.parent, new Color(.8f, .75f, .65f));
                if (t > .45f) { state = 2; t = 0; }
                break;
            case 2:
                t += dt;
                float k = Mathf.Clamp01(t / .3f);
                sr.transform.localRotation = Quaternion.Euler(0, 0, -dir * 90 * k * k);
                // alt koseden devrilir: pivot (alt orta) yukari ve yana kayar, yere gomulmez
                float th = 90 * k * k * Mathf.Deg2Rad;
                sr.transform.position = new Vector2(x + dir * .5f * (1 - Mathf.Cos(th)), floorY + .5f * Mathf.Sin(th));
                if (k >= 1)
                {
                    state = 3;
                    Sfx.Play("cokme", .7f);
                    View.I.Shake(.18f, .3f);
                    for (int i = 0; i < 3; i++) Puff.Spawn(new Vector2(x + dir * (.6f + i * .9f), floorY + .3f), 4, transform.parent, new Color(.85f, .8f, .7f));
                    if (p && !p.dead)
                    {
                        float px = p.rb.position.x, a = Mathf.Min(x, x + dir * (H + .5f)), b = Mathf.Max(x, x + dir * (H + .5f));
                        if (px > a - .2f && px < b + .2f && p.rb.position.y < floorY + 1.3f && p.rb.position.y > floorY - .4f)
                            Game.I.Kill("Raf devrildi. Arşiv seni dosyaladı.", "Raf devrildi");
                    }
                    var g = new GameObject("DevrikRaf"); g.transform.SetParent(transform.parent, false);
                    g.transform.position = new Vector2(x + dir * (.5f + H / 2), floorY + .5f);
                    lie = g.AddComponent<BoxCollider2D>(); lie.size = new Vector2(H - .1f, .95f);
                }
                break;
        }
    }
}

// Ustteki raftan dusen kutu: alti karardikca golge buyur (.55 sn), sonra duser. Carparsa ret. Dusunce basamak.
public class FallBox : MonoBehaviour
{
    float floorY, topY, t; int state;
    Rect trig; SpriteRenderer sr, shadow; string msg;
    public static FallBox Add(Transform parent, float x, float floorY, float topY, Rect trigger, string msg)
    {
        var sr = Art.Put("kutu_arsiv", new Vector2(x, topY), 7, parent);
        var f = sr.gameObject.AddComponent<FallBox>();
        f.sr = sr; f.floorY = floorY; f.topY = topY; f.trig = trigger; f.msg = msg;
        f.shadow = Art.Put("golge", new Vector2(x, floorY), 2, parent);
        f.shadow.color = new Color(1, 1, 1, 0);
        return f;
    }
    void Update()
    {
        if (Game.I.locked > 0 || UI.PauseBlock) return;
        var p = Player.I;
        float dt = Time.deltaTime, x = transform.position.x;
        if (state == 0)
        {
            if (p && !p.dead && trig.Contains(p.rb.position + Vector2.up * .5f)) { state = 1; t = 0; Sfx.Play("cizim", .5f); }
        }
        else if (state == 1)
        {
            t += dt;
            shadow.color = new Color(1, 1, 1, Mathf.Clamp01(t / .55f));
            sr.transform.position = new Vector2(x + Mathf.Sin(t * 60) * .04f, topY);
            if (t > .55f) { state = 2; t = 0; }
        }
        else if (state == 2)
        {
            t += dt;
            float y = Mathf.Max(floorY, topY - 18 * t * t * 4);
            sr.transform.position = new Vector2(x, y);
            if (y <= floorY + .001f)
            {
                state = 3; shadow.enabled = false;
                Sfx.Play("dusme", .6f); View.I.Shake(.12f, .2f);
                Puff.Spawn(new Vector2(x, floorY + .2f), 6, transform.parent, new Color(.85f, .8f, .7f));
                if (p && !p.dead && Mathf.Abs(p.rb.position.x - x) < .75f && p.rb.position.y < floorY + 1.2f && p.rb.position.y > floorY - .3f)
                    Game.I.Kill(msg, "Kutu düştü");
                var c = gameObject.AddComponent<BoxCollider2D>(); c.size = new Vector2(.9f, .8f); c.offset = new Vector2(0, .4f);
            }
        }
    }
}
