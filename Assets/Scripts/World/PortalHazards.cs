using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Kariyer Portali engelleri: ucan form, kopya kagit, captcha, CV yukleme pedi, hayalet kart, dusen lamba.

// Ucan tehlike (ret zarfi, yazici kagidi): sola gider, carparsa oldurur; mazeretle vurulabilir.
public class Flyer : MonoBehaviour, IHit
{
    public float minX, speed = 5f, minY = -999; public string msg, title;
    public Vector2 dir = Vector2.left;
    public Vector2 HitPos => (Vector2)transform.position + Vector2.up * .3f;
    public static Flyer Spawn(Transform parent, string sprite, Vector2 p, float speed, float minX, string msg, string title)
    {
        var sr = Art.Put(sprite, p, 9, parent);
        if (sprite == "zarf0") Anim.Add(sr, Art.Frames("zarf", 2), 6);
        var c = sr.gameObject.AddComponent<BoxCollider2D>(); c.isTrigger = true;
        c.size = sr.sprite ? (Vector2)sr.sprite.bounds.size * .8f : new Vector2(.6f, .5f);
        c.offset = new Vector2(0, c.size.y / 2);
        var f = sr.gameObject.AddComponent<Flyer>();
        f.speed = speed; f.minX = minX; f.msg = msg; f.title = title;
        return f;
    }
    // Yukaridan dusen surum (yanlis maas cevabinin zarf yagmuru).
    public static Flyer Drop(Transform parent, string sprite, Vector2 p, float speed, float minY, string msg, string title)
    {
        var f = Spawn(parent, sprite, p, speed, -999, msg, title);
        f.dir = Vector2.down; f.minY = minY;
        return f;
    }
    void OnEnable() { Hits.all.Add(this); }
    void OnDisable() { Hits.all.Remove(this); }
    public bool Hit() { Destroy(gameObject); return true; }
    void Update()
    {
        transform.position += (Vector3)(dir * speed * Time.deltaTime);
        if (transform.position.x < minX || transform.position.y < minY) Destroy(gameObject);
    }
    void OnTriggerEnter2D(Collider2D c)
    {
        var p = c.GetComponent<Player>();
        if (p && !p.dead && Game.I.locked == 0)
        {
            Game.I.Kill(msg, title);
            Destroy(gameObject);
        }
    }
}

// Fotokopiden cikan kagit Deniz: bir sure yurur, Toplanti Davetlerini ustune ceker.
public class Kopya : MonoBehaviour
{
    public static readonly List<Kopya> all = new List<Kopya>();
    float minX, maxX, life = 8f, dir = 1, t;
    SpriteRenderer sr; Sprite[] run;
    public Vector2 Pos => (Vector2)transform.position + Vector2.up * .5f;
    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    public static Kopya Spawn(Transform parent, Vector2 p, float minX, float maxX, int dir)
    {
        var sr = Art.Put("deniz_idle0", p, 9, parent);
        sr.color = new Color(.93f, .93f, .86f, .92f);
        var k = sr.gameObject.AddComponent<Kopya>();
        k.sr = sr; k.minX = minX; k.maxX = maxX; k.dir = dir; k.run = Art.Frames("deniz_run", 4);
        WorldLabel.Add(sr.gameObject, "kopya", new Vector2(0, 1.25f), 16, new Color(.85f, .85f, .8f));
        Puff.Spawn(p, 6, parent, Color.white);
        return k;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt; life -= dt;
        if (life <= 0) { Puff.Spawn(transform.position, 8, transform.parent, Color.white); Sfx.Play("kagit", .4f); Destroy(gameObject); return; }
        if (Game.I.locked > 0) return;
        float x = transform.position.x + dir * 2.4f * dt;
        if (x > maxX) { x = maxX; dir = -1; }
        if (x < minX) { x = minX; dir = 1; }
        transform.position = new Vector2(x, transform.position.y);
        sr.flipX = dir < 0;
        sr.sprite = run[(int)(t * 10) % 4];
        if (life < 1.5f) sr.color = new Color(.93f, .93f, .86f, Mathf.Repeat(t, .2f) < .1f ? .4f : .9f);
    }

    public void Taken()
    {
        UI.I.Toast("Kopyan toplantıya alındı. Sunum yapıyor.", 3f, UI.Blue);
        Puff.Spawn(transform.position, 8, transform.parent, Color.white);
        Destroy(gameObject);
    }
}

// "Ben robot degilim" kutusu: oyuncudan kacar, sikisinca ustunden atlar. Yakalayinca kapi acilir.
public class Captcha : MonoBehaviour, IHit
{
    public float minX, maxX, groundY;
    public Action onCaught;
    SpriteRenderer sr; WorldLabel lbl;
    float stunT, hopT = -1, hopFrom, hopTo, speed = 4.6f, t;
    int hops; bool caught;

    public Vector2 HitPos => (Vector2)transform.position + Vector2.up * .4f;
    void OnEnable() { Hits.all.Add(this); }
    void OnDisable() { Hits.all.Remove(this); }

    public static Captcha Add(Transform parent, float x, float y, float minX, float maxX, Action onCaught)
    {
        var sr = Art.Put("captcha0", new Vector2(x, y), 9, parent);
        Anim.Add(sr, Art.Frames("captcha", 2), 8);
        var c = sr.gameObject.AddComponent<Captcha>();
        c.sr = sr; c.minX = minX; c.maxX = maxX; c.groundY = y; c.onCaught = onCaught;
        c.lbl = WorldLabel.Add(sr.gameObject, "Ben robot değilim", new Vector2(0, 1.1f), 18, Color.white);
        return c;
    }

    public bool Hit()
    {
        if (caught) return false;
        stunT = 2.2f; hopT = -1;
        transform.position = new Vector2(transform.position.x, groundY);
        lbl.text.text = "@#!? (sersem)";
        Sfx.Play("sersem", .5f);
        return true;
    }

    void Update()
    {
        if (caught) return;
        var p = Player.I;
        t += Time.deltaTime;
        Vector2 pos = transform.position;
        if (hopT >= 0)
        {
            hopT += Time.deltaTime / .55f;
            float k = Mathf.Clamp01(hopT);
            transform.position = new Vector2(Mathf.Lerp(hopFrom, hopTo, k), groundY + Mathf.Sin(k * Mathf.PI) * 2.4f);
            if (hopT >= 1) hopT = -1;
            return;
        }
        if (stunT > 0)
        {
            stunT -= Time.deltaTime;
            sr.color = Mathf.Repeat(t, .2f) < .1f ? new Color(.7f, .7f, .7f) : Color.white;
            if (stunT <= 0) { sr.color = Color.white; lbl.text.text = hops >= 2 ? "Ben robot değilim (yoruldum)" : "Ben robot değilim"; }
        }
        if (!p || p.dead || Game.I.locked > 0) return;
        Vector2 pc = p.rb.position + Vector2.up * .5f;
        if (Vector2.Distance(pc, pos + Vector2.up * .4f) < .75f)
        {
            caught = true;
            sr.color = UI.Green;
            lbl.text.text = "Doğrulandı: insansın (galiba)";
            Sfx.Play("kontrol", .6f);
            Puff.Spawn(pos, 8, transform.parent, UI.Green);
            onCaught?.Invoke();
            return;
        }
        if (stunT > 0) return;
        float dx = pos.x - p.rb.position.x;
        if (Mathf.Abs(dx) < 3.4f)
        {
            float dir = Mathf.Sign(dx == 0 ? 1 : dx);
            float nx = Mathf.Clamp(pos.x + dir * speed * Time.deltaTime, minX, maxX);
            bool cornered = (nx <= minX + .01f || nx >= maxX - .01f) && Mathf.Abs(dx) < 1.5f;
            if (cornered && hops < 2)
            {
                hops++;
                hopFrom = pos.x; hopTo = Mathf.Clamp(p.rb.position.x - dir * 2.6f, minX, maxX); hopT = 0;
                Sfx.Play("ziplama", .4f, .2f);
                if (hops == 2) { speed = 3.4f; lbl.text.text = "Ben robot değilim (yoruldum)"; }
                return;
            }
            transform.position = new Vector2(nx, groundY);
            sr.flipX = dir < 0;
        }
    }
}

// CV yukleme pedi: ustunde durdukca cubuk dolar; o sirada kapidan ret zarflari ucar (ziplayarak kac).
public class UploadPad : MonoBehaviour
{
    public float x0, x1, y, gateX;
    public Action onDone;
    SpriteRenderer fill; WorldLabel pct;
    float prog, spawnT; bool hiccup, done; int tries;
    const float W = 3f;
    public float Progress => prog;
    public bool Done => done;
    static readonly string[] Hiccups = {
        "Hata: CV PDF olmalı. (PDF'ti.)",
        "Hata: Dosya adı 'CV_son_SON2.pdf' olamaz.",
        "Hata: Vesikalık fotoğraf gülümsüyor.",
        "Hata: Sunucu yoğun. Biz de.",
    };

    // Olunce yukleme bastan baslar (yarim yukleme kalmaz); takilma esprisi her denemede degisir.
    public void ResetUpload()
    {
        if (done) return;
        if (prog > 0) tries++;
        prog = 0; hiccup = false; spawnT = 0;
        fill.size = new Vector2(.01f, .5f);
        pct.text.text = "CV yükle";
    }

    public static UploadPad Add(Level L, float x0, float x1, float y, float gateX, Action onDone)
    {
        var g = new GameObject("CVPed"); g.transform.SetParent(L.R, false); g.transform.position = new Vector2((x0 + x1) / 2, y);
        var u = g.AddComponent<UploadPad>();
        u.x0 = x0; u.x1 = x1; u.y = y; u.gateX = gateX; u.onDone = onDone;
        var pad = L.Deco("t_yukleme", x0, y - .25f, 3); pad.drawMode = SpriteDrawMode.Tiled; pad.size = new Vector2(x1 - x0, .5f);
        float bx = (x0 + x1) / 2 - W / 2;
        var bg = L.Deco("t_yukleme_bos", bx, y + 2.3f, 6); bg.drawMode = SpriteDrawMode.Tiled; bg.size = new Vector2(W, .5f);
        u.fill = L.Deco("t_yukleme", bx, y + 2.3f, 7); u.fill.drawMode = SpriteDrawMode.Tiled; u.fill.size = new Vector2(.01f, .5f);
        u.pct = WorldLabel.Add(g, "CV yükle", new Vector2(0, 2.9f), 19, Color.white);
        return u;
    }

    void Update()
    {
        if (done) return;
        var p = Player.I;
        if (!p || p.dead || Game.I.locked > 0) return;
        Vector2 pp = p.rb.position;
        bool on = p.grounded && pp.x > x0 - .2f && pp.x < x1 + .2f && Mathf.Abs(pp.y - y) < .25f;
        if (on) prog += Time.deltaTime / 6f;
        if (prog > 0 && pp.x > x0 - 3 && pp.x < gateX)
        {
            spawnT -= Time.deltaTime;
            if (spawnT <= 0)
            {
                spawnT = UnityEngine.Random.Range(1.3f, 1.9f);
                Flyer.Spawn(transform.parent, "zarf0", new Vector2(gateX - .6f, y + .1f), 4.2f, x0 - 4,
                    "Ret zarfı: \"Sizi havuzda tutacağız.\"", "Başvurunuz olumsuz sonuçlandı");
            }
        }
        if (!hiccup && prog >= .95f)
        {
            hiccup = true; prog = .55f;
            Sfx.Play("dongu", .6f);
            UI.I.Toast(Hiccups[tries % Hiccups.Length], 3f);
        }
        fill.size = new Vector2(Mathf.Max(.01f, W * Mathf.Clamp01(prog)), .5f);
        pct.text.text = prog <= 0 ? "CV yükle" : $"CV yükleniyor %{Mathf.FloorToInt(Mathf.Clamp01(prog) * 100)}" + (on ? "" : "  (dur!)");
        if (prog >= 1)
        {
            done = true;
            pct.text.text = "CV yüklendi!";
            Sfx.Play("kontrol", .6f);
            foreach (var f in transform.parent.GetComponentsInChildren<Flyer>()) Destroy(f.gameObject);
            onDone?.Invoke();
        }
    }
}

// Ustune basinca bir sure sonra dusen "Kolay Basvur" karti.
public class GhostCard : MonoBehaviour
{
    public Vector2 home; SpriteRenderer sr; Collider2D col;
    bool falling; float stood;
    public static GhostCard Add(GameObject g) { var c = g.AddComponent<GhostCard>(); c.home = g.transform.position; c.sr = g.GetComponent<SpriteRenderer>(); c.col = g.GetComponent<Collider2D>(); return c; }
    void Update()
    {
        var p = Player.I;
        if (falling) return;
        sr.color = new Color(1, 1, 1, .75f + .25f * Mathf.Sin(Time.time * 9f));
        if (p && p.grounded && Mathf.Abs(p.rb.position.x - transform.position.x) < 1.7f && Mathf.Abs(p.rb.position.y - (transform.position.y + .75f)) < .2f)
        {
            stood += Time.deltaTime;
            sr.color = Mathf.Repeat(Time.time, .1f) < .05f ? new Color(1f, .5f, .5f) : Color.white;
        }
        if (stood > .5f) StartCoroutine(Fall());
    }
    IEnumerator Fall()
    {
        falling = true;
        col.enabled = false;
        Sfx.Play("kagit", .5f);
        float v = 0;
        while (transform.position.y > home.y - 6) { v += 20 * Time.deltaTime; transform.position += Vector3.down * v * Time.deltaTime; sr.color = new Color(1, 1, 1, .5f); yield return null; }
        yield return new WaitForSeconds(1.5f);
        transform.position = home; col.enabled = true; stood = 0; falling = false;
    }
}

// Titreyen, altindan gecince dusen tavan lambasi.
public class Lamp : MonoBehaviour
{
    SpriteRenderer sr; bool fallen; Vector2 home; LineRenderer cable;
    public static Lamp Add(Transform parent, Vector2 pos, float ceilY)
    {
        var sr = Art.Put("lamba", pos, 6, parent);
        var l = sr.gameObject.AddComponent<Lamp>(); l.sr = sr; l.home = pos;
        var cg = new GameObject("kablo"); cg.transform.SetParent(parent, false);
        var lr = cg.AddComponent<LineRenderer>();
        lr.positionCount = 2; lr.SetPosition(0, new Vector3(pos.x, ceilY)); lr.SetPosition(1, new Vector3(pos.x, pos.y + .5f));
        lr.startWidth = lr.endWidth = 1f / 16f; lr.material = new Material(Shader.Find("Sprites/Default")); lr.startColor = lr.endColor = new Color(.23f, .27f, .31f); lr.sortingOrder = 5;
        l.cable = lr;
        var z = Zone.Make(parent, new Rect(pos.x - .7f, pos.y - 6.5f, 1.4f, 2f), "LambaTetik");
        z.once = false;
        z.enter = p => l.Trigger();
        return l;
    }
    void Update() { if (!fallen) sr.color = Mathf.PerlinNoise(Time.time * 6f, 0) > .62f ? new Color(.6f, .6f, .6f) : Color.white; }
    void Trigger() { if (!fallen) StartCoroutine(Fall()); }
    IEnumerator Fall()
    {
        fallen = true;
        float t = 0;
        Sfx.Play("lamba", .3f);
        while (t < .35f) { t += Time.deltaTime; transform.position = home + new Vector2(Mathf.Sin(t * 80) * .06f, 0); yield return null; }
        cable.enabled = false;
        float v = 0; bool hit = false;
        var p = Player.I;
        while (transform.position.y > home.y - 6.4f)
        {
            v += 30 * Time.deltaTime;
            transform.position += Vector3.down * v * Time.deltaTime;
            if (!hit && p && !p.dead && Vector2.Distance(transform.position, p.rb.position + Vector2.up * .6f) < .7f)
            {
                hit = true;
                Game.I.Kill("Lamba titreyerek uyarmıştı.", "Tavan seni seçti");
            }
            yield return null;
        }
        Sfx.Play("lamba", .6f);
        View.I.Shake(.1f, .2f);
        transform.position = new Vector2(home.x, home.y - 6.45f);
        sr.color = new Color(.55f, .55f, .55f);
        transform.rotation = Quaternion.Euler(0, 0, 18);
    }
    public void ResetLamp()
    {
        StopAllCoroutines();
        fallen = false; transform.position = home; transform.rotation = Quaternion.identity; cable.enabled = true;
    }
}
