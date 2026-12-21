using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Hareketli dunya parcalari: yuruyen merdiven, yazici, asansor, otomat, Sadik (tekerlekli sandalye).

// Yuruyen merdiven: alttan saga dogru basili tutunca biner. reverseOnce: ilk binisite yarida geri doner.
public class Escalator : MonoBehaviour
{
    public Vector2 a, b;
    public float speed = 3.2f;
    public bool reverseOnce;
    public string reverseMsg;
    bool reversed;
    public float cooldown;
    public Func<bool> blocked;   // v6: biri basamakta oturuyorsa binilmez (Kidemli)
    public Action onBlocked;

    void Update()
    {
        cooldown -= Time.deltaTime;
        var p = Player.I;
        if (!p || p.dead || p.riding || cooldown > 0 || Game.I.locked > 0) return;
        Vector2 pp = p.rb.position;
        bool atStart = Mathf.Abs(pp.x - a.x) < .7f && Mathf.Abs(pp.y - a.y) < .35f;
        bool wants = Player.autoH > 0 || GameInput.KeyHeld(KeyCode.D) || GameInput.KeyHeld(KeyCode.RightArrow) || GameInput.KeyHeld(KeyCode.UpArrow) || GameInput.KeyHeld(KeyCode.W);
        if (atStart && p.grounded && wants)
        {
            if (blocked != null && blocked()) { onBlocked?.Invoke(); return; }
            p.StartRide(this); Sfx.Play("blip", .4f);
        }
    }

    public void Progress(Player p, float t, int dir)
    {
        if (reverseOnce && !reversed && dir > 0 && t > .58f)
        {
            reversed = true;
            p.Reverse();
            Sfx.Play("merdiven_ters", .6f);
            View.I.Shake(.08f, .3f);
            UI.I.Toast(reverseMsg, 4f);
        }
    }

    public void Done(Player p) { cooldown = .6f; }
}

// Sola kagit firlatan yazici.
public class Printer : MonoBehaviour
{
    public float every = 1.8f, minX; float t;
    public bool jammed;
    public static Printer Add(Transform parent, Vector2 pos, float minX)
    {
        var sr = Art.Put("yazici", pos, 6, parent);
        var p = sr.gameObject.AddComponent<Printer>(); p.minX = minX;
        return p;
    }
    void Update()
    {
        if (jammed) return;
        t += Time.deltaTime;
        if (t < every) return;
        t = 0;
        var pl = Player.I;
        if (pl && Mathf.Abs(pl.rb.position.x - transform.position.x) < 11 && Mathf.Abs(pl.rb.position.y - transform.position.y) < 5) Sfx.Play("kagit", .35f, .15f);
        Flyer.Spawn(transform.parent, "kagit", (Vector2)transform.position + new Vector2(-.6f, .3f), 5f, minX,
            "47 sayfalık oryantasyon sunumu. 1. sayfada bayıldın.", "Kâğıt yaralanması");
    }
}

// Asansor tuzagi: biner, yukari cikar, yarida "yetkisiz kullanim" deyip geri iner.
public class Elevator : MonoBehaviour
{
    public float bottom, stopY;
    Rigidbody2D rb; float stand; bool busy; int dir; Transform cabin;
    public bool Busy => busy;
    public int Dir => dir;            // 1 cikiyor, -1 iniyor, 0 duruyor
    public Transform Cabin => cabin;
    public static Elevator Add(Transform parent, float x, float bottom, float stopY)
    {
        var g = new GameObject("Asansor"); g.transform.SetParent(parent, false);
        g.transform.position = new Vector2(x, bottom);
        var vis = new GameObject("kabin"); vis.transform.SetParent(g.transform, false); vis.transform.localPosition = new Vector3(0, -.25f, 0);
        var sr = vis.AddComponent<SpriteRenderer>(); sr.sprite = Art.S("asansor"); sr.sortingOrder = 4;
        var col = g.AddComponent<BoxCollider2D>(); col.size = new Vector2(2f, .25f); col.offset = new Vector2(0, -.125f);
        var e = g.AddComponent<Elevator>();
        e.cabin = vis.transform;
        e.rb = g.AddComponent<Rigidbody2D>(); e.rb.bodyType = RigidbodyType2D.Kinematic; e.rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var m = g.AddComponent<Mover>(); m.paused = true; m.a = m.b = new Vector2(x, bottom);
        e.bottom = bottom; e.stopY = stopY;
        return e;
    }
    // Kabin gorunumu pixel izgarasina oturur; oyuncu da ayni izgaraya gore hizalanir (Player.LateUpdate).
    void LateUpdate()
    {
        if (Player.legacyPlatform) { cabin.localPosition = new Vector3(0, -.25f, 0); return; }
        Vector3 p = transform.position;
        cabin.position = new Vector3(Mathf.Round(p.x * 16) / 16, Mathf.Round(p.y * 16) / 16 - .25f, p.z);
    }
    void Update()
    {
        var p = Player.I;
        if (busy || !p || p.dead) return;
        bool on = p.grounded && Mathf.Abs(p.rb.position.x - transform.position.x) < 1f && Mathf.Abs(p.rb.position.y - transform.position.y) < .15f;
        stand = on ? stand + Time.deltaTime : 0;
        if (stand > .6f) StartCoroutine(Go());
    }
    IEnumerator Go()
    {
        busy = true;
        Sfx.Play("asansor", .6f);
        yield return Move(stopY, 2.4f);
        yield return new WaitForSeconds(.3f);
        Sfx.Play("dongu", .6f);
        UI.I.Toast("Asansör: \"Yetkisiz kullanım (Madde 4).\"", 3.5f);
        yield return new WaitForSeconds(1.2f);
        UI.I.Toast("Asansör: \"Zemin kata dönülüyor.\"", 3.5f, UI.Blue);
        yield return Move(bottom, 5f);
        yield return new WaitForSeconds(2.5f);
        busy = false; stand = 0;
    }
    // Fizik konumu (rb.position) kullanilir: ara degerli (interpolated) transform okununca son adimda sahte hiz cikiyordu.
    IEnumerator Move(float y, float sp)
    {
        var m = GetComponent<Mover>();
        dir = y > rb.position.y ? 1 : -1;
        Vector2 Pos() => Player.legacyPlatform ? (Vector2)transform.position : rb.position;
        while (Mathf.Abs(Pos().y - y) > .01f)
        {
            Vector2 p = Pos();
            Vector2 n = Vector2.MoveTowards(p, new Vector2(p.x, y), sp * Time.fixedDeltaTime);
            m.vel = (n - p) / Time.fixedDeltaTime;
            rb.MovePosition(n);
            yield return new WaitForFixedUpdate();
        }
        m.vel = Vector2.zero;
        dir = 0;
    }
}

// Atistirmalik otomati: para at -> cikolata takilir -> sallama mini oyunu (UI.OtomatGame).
// Dogru anda sallarsan cikolata raf raf iner; yanlis anda sallarsan otomat egilir, ucuncude devrilir.
public class Otomat : MonoBehaviour
{
    bool paid, dropped;
    Pickup choc;
    Level L;

    public static Otomat Add(Level L, float x)
    {
        var sr = L.Deco("otomat", x, 2, 2);
        var o = sr.gameObject.AddComponent<Otomat>(); o.L = L;
        Interact.Add(sr.gameObject, "Kullan", o.Use, 2.3f);
        L.onRespawn += o.ResetTilt;
        return o;
    }

    IEnumerator Use()
    {
        if (dropped)
        {
            yield return UI.I.Talk(Game.I.cikolata || !choc ? "Otomat|(Boş. Sana küs.)" : "Otomat|(Çikolata yerde. Seni bekliyor.)");
            yield break;
        }
        if (!paid)
        {
            paid = true;
            Sfx.Play("otomat", .6f);
            yield return UI.I.Talk("Deniz|Son 1 liram.", "Otomat|Tık. (Çikolata takıldı.)", "Deniz|Sallamak serbest mi? Değil. Ama.");
        }
        int r = 2;
        yield return UI.I.OtomatGame(x => r = x);
        Debug.Log("OFIS otomat oyun=" + r);
        if (r == 0)
        {
            dropped = true;
            Sfx.Play("otomat", .6f);
            choc = Pickup.Add(L.R, "cikolata", (Vector2)transform.position + new Vector2(-1.3f, .45f), () =>
            {
                Game.I.cikolata = true;
                UI.I.Toast("+ Çikolata", 2f, new Color(.42f, .25f, .55f));
            }, "parca");
            yield return UI.I.Talk("Deniz|Düştü! Adalet var.");
        }
        else if (r == 1)
        {
            Sfx.Play("dusme", .7f);
            float a1 = Dir() * 88f;
            for (float t = 0; t < .25f; t += Time.deltaTime) { transform.rotation = Quaternion.Euler(0, 0, Mathf.Lerp(0, a1, t * t / .0625f)); yield return null; }
            transform.rotation = Quaternion.Euler(0, 0, a1);
            View.I.Shake(.2f, .3f);
            Game.I.Kill("Otomat sana sarıldı. Ölümcül bir sarılmaydı.", "Otomat devrildi");
        }
    }

    float Dir() => Player.I && Player.I.rb.position.x < transform.position.x ? 1f : -1f;

    void ResetTilt()
    {
        StopAllCoroutines();
        transform.rotation = Quaternion.identity;
    }
}

// v6: Sadik, Kidemli'nin kacak tekerlekli sandalyesi. Ayri pencere yok: oyuncu yuruyerek iter,
// birakinca sandalye kayar ve yavaslar (curling gibi). dock(x, vx) true donerse Kidemli yakalamistir.
public class Sadik : MonoBehaviour
{
    public float vx, minX = .8f, maxX = 18.4f, decel = 3.2f, pushSpeed = 4.6f;
    public Func<float, float, bool> dock;
    public Func<bool> canPush;   // v8: elin doluyken (koli) itilmez
    public Action onDeny;
    public bool pushing, home;
    public Rigidbody2D rb;
    public BoxCollider2D col;
    float y0, squeak;

    public static Sadik Add(SpriteRenderer sr)
    {
        var s = sr.gameObject.AddComponent<Sadik>();
        s.y0 = sr.transform.position.y;
        s.rb = sr.gameObject.AddComponent<Rigidbody2D>();
        s.rb.bodyType = RigidbodyType2D.Kinematic;
        s.rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        s.col = sr.gameObject.AddComponent<BoxCollider2D>();
        s.col.size = new Vector2(.62f, .95f); s.col.offset = new Vector2(0, .48f);
        return s;
    }

    void FixedUpdate()
    {
        if (home) return;
        float dt = Time.fixedDeltaTime;
        var p = Player.I;
        pushing = false;
        if (p && !p.dead && !p.riding && Game.I.locked == 0 && p.grounded)
        {
            float px = p.rb.position.x, cx = rb.position.x;
            float gap = Mathf.Abs(px - cx) - (p.box.size.x / 2 + col.size.x / 2);
            float dir = Mathf.Sign(cx - px);
            if (Mathf.Abs(p.rb.position.y - y0) < .4f && gap < .1f && p.H != 0 && Mathf.Sign(p.H) == dir)
            {
                if (canPush != null && !canPush()) onDeny?.Invoke();
                else
                {
                    pushing = true;
                    vx = Mathf.MoveTowards(vx, dir * pushSpeed, 30 * dt);
                }
            }
        }
        if (!pushing) vx = Mathf.MoveTowards(vx, 0, decel * dt);
        float x = rb.position.x + vx * dt;
        if (x < minX || x > maxX)
        {
            x = Mathf.Clamp(x, minX, maxX);
            vx = -vx * .3f;
            Sfx.Play("dusme", .3f);
        }
        rb.MovePosition(new Vector2(x, y0));
        squeak -= dt;
        if (Mathf.Abs(vx) > .6f && squeak <= 0) { squeak = .32f; Sfx.Play("tekerlek", .22f, .15f); }
        if (dock != null && dock(x, vx)) { home = true; vx = 0; }
    }
}
