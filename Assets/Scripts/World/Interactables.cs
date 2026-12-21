using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// E ile kullanilan nesneler ve tetik bolgeleri: Interact, Zone, Pickup, Gate, muzik bolgesi, Psst, ihtiyac balonu.

// E ile kullanilan nesne. Ustunde tus/etiket yazisi CIKMAZ: oyuncu yanina gidip E'ye basarak kesfeder.
// prompt / promptFn yalniz kod icinde ad olarak kalir (test ve okunurluk icin).
public class Interact : MonoBehaviour
{
    static readonly List<Interact> all = new List<Interact>();
    public string prompt = "Kullan";
    public float radius = 1.3f;
    public Func<IEnumerator> act;
    public bool once;
    public Vector2 labelOffset = new Vector2(0, 1.7f);
    public Func<string> promptFn;   // duruma gore degisen ad (gosterilmez)
    bool used;
    SpriteRenderer glint;
    float glintT;

    public static Interact Add(GameObject g, string prompt, Func<IEnumerator> act, float labelY = 1.7f, bool once = false)
    {
        var i = g.AddComponent<Interact>();
        i.prompt = prompt; i.act = act; i.once = once; i.labelOffset = new Vector2(0, labelY);
        return i;
    }

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); if (glint) glint.gameObject.SetActive(false); }

    // Yazisiz zarif gorsel parilti: oyuncu yaklasinca nesnenin ustunde minik piksel yildizi parlar.
    public void Highlight(bool on)
    {
        bool show = on && !used && act != null;
        if (!show) { if (glint && glint.gameObject.activeSelf) glint.gameObject.SetActive(false); return; }
        if (!glint)
        {
            var sr = GetComponent<SpriteRenderer>();
            float h = sr && sr.sprite ? sr.sprite.bounds.size.y : 1f;
            glint = Art.Put("parilti0", Vector2.zero, 45, transform);
            glint.transform.localPosition = new Vector3(0, h + .22f, 0);
        }
        if (!glint.gameObject.activeSelf) glint.gameObject.SetActive(true);
    }

    void LateUpdate()
    {
        if (!glint || !glint.gameObject.activeSelf) return;
        glintT += Time.deltaTime;
        var sr = GetComponent<SpriteRenderer>();
        float h = sr && sr.sprite ? sr.sprite.bounds.size.y : 1f;
        glint.transform.localPosition = new Vector3(0, h + .22f + Mathf.Sin(glintT * 5.5f) * .08f, 0);
        glint.sprite = Art.S(((int)(glintT * 5f) % 2 == 0) ? "parilti0" : "parilti1");
    }

    public static Interact Nearest(Vector2 p)
    {
        Interact best = null; float bd = 999;
        foreach (var i in all)
        {
            if (i.used || i.act == null) continue;
            float d = Vector2.Distance(p, (Vector2)i.transform.position + Vector2.up * .5f);
            if (d < i.radius && d < bd) { bd = d; best = i; }
        }
        return best;
    }

    public void Run()
    {
        if (once) used = true;
        Game.I.StartCoroutine(Game.I.Lock(act()));
    }
}

// Tetik alani: oyuncu girince / icindeyken cagrilir.
public class Zone : MonoBehaviour
{
    public Action<Player> enter, stay;
    public bool once;
    bool done;

    public static Zone Make(Transform parent, Rect r, string name = "Zone")
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = r.center;
        var c = g.AddComponent<BoxCollider2D>(); c.isTrigger = true; c.size = r.size;
        return g.AddComponent<Zone>();
    }

    public static Zone Hazard(Transform parent, Rect r, string msg)
    {
        var z = Make(parent, r, "Tehlike");
        z.enter = p => { if (Game.I.locked == 0) Game.I.Kill(msg); };
        return z;
    }

    void OnTriggerEnter2D(Collider2D c)
    {
        var p = c.GetComponent<Player>();
        if (!p || p.dead || (once && done)) return;
        done = true;
        enter?.Invoke(p);
    }

    void OnTriggerStay2D(Collider2D c)
    {
        var p = c.GetComponent<Player>();
        if (p && !p.dead) stay?.Invoke(p);
    }
}

// Toplanabilir nesne (ataş, şifre parçası, mazeret paketi). Yukari asagi salinir.
// can false donerse alinmaz (or. mazeret cebi dolu). GlideFrom: bir noktadan suzulerek gelir. Glow: arkasinda isilti.
public class Pickup : MonoBehaviour
{
    public Action onGet; public string sound = "parca";
    public Func<bool> can;
    Vector2 home, from; float t, glideT, glideDur, deny;
    SpriteRenderer glow;
    public static Pickup Add(Transform parent, string sprite, Vector2 pos, Action onGet, string sound = "parca")
    {
        var sr = Art.Put(sprite, pos, 9, parent);
        var p = sr.gameObject.AddComponent<Pickup>();
        p.home = pos; p.onGet = onGet; p.sound = sound;
        p.t = pos.x;
        return p;
    }
    public Pickup GlideFrom(Vector2 start, float dur)
    {
        from = start; glideDur = dur; glideT = 0;
        transform.position = start;
        return this;
    }
    public Pickup Glow(string sprite)
    {
        var g = Art.Put(sprite, Vector2.zero, 8, transform);
        g.transform.localPosition = new Vector3(0, -.19f, 0);
        glow = g;
        return this;
    }
    void Update()
    {
        t += Time.deltaTime;
        deny -= Time.deltaTime;
        if (glow)
        {
            float k = .5f + .5f * Mathf.Sin(t * 4f);
            glow.color = new Color(1, 1, 1, .45f + .45f * k);
            glow.transform.localScale = Vector3.one * (1f + .18f * k);
        }
        if (glideT < glideDur)
        {
            glideT += Time.deltaTime;
            float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(glideT / glideDur));
            transform.position = Vector2.Lerp(from, home, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 1.2f;
            return;
        }
        transform.position = home + Vector2.up * (Mathf.Round(Mathf.Sin(t * 3f) * 2.5f) / 16f);
        var pl = Player.I;
        if (!pl || pl.dead) return;
        if (Vector2.Distance(pl.rb.position + Vector2.up * .5f, home) < .8f)
        {
            if (can != null && !can())
            {
                // v8: ses yok (eskiden bildirim sesi "toplama" gibi duyuluyordu); esyanin ustunde kisa "Cep dolu"
                if (deny <= 0)
                {
                    deny = 2.5f;
                    var g = new GameObject("Dolu"); g.transform.SetParent(transform, false);
                    WorldLabel.Add(g, "Cep dolu", new Vector2(0, .9f), 15, new Color(.8f, .85f, 1f, .9f));
                    Destroy(g, 1.2f);
                }
                return;
            }
            Sfx.Play(sound, .55f, .05f);
            Puff.Spawn(home, 6, transform.parent, UI.Yellow);
            onGet?.Invoke();
            Destroy(gameObject);
        }
    }
}

// "Yeni Hesap Olustur" duvari: kosulu saglaninca yukari kalkar.
public class Gate : MonoBehaviour
{
    WorldLabel lbl; bool open;
    public static Gate Add(Level L, float x, string label)
    {
        var sr = L.Deco("duvar_hesap", x, 4, 4);
        var col = sr.gameObject.AddComponent<BoxCollider2D>(); col.size = new Vector2(.75f, 6f); col.offset = new Vector2(0, 3f);
        sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(.75f, 6f);
        var g = sr.gameObject.AddComponent<Gate>();
        g.lbl = WorldLabel.Add(sr.gameObject, label, new Vector2(0, 5.0f), 20, Color.white);
        return g;
    }
    public void Text(string s) { if (lbl) lbl.text.text = s; }
    public void Open()
    {
        if (open) return;
        open = true;
        Sfx.Play("kapi_acil", .6f);
        StartCoroutine(Rise());
    }
    IEnumerator Rise()
    {
        float t = 0; Vector3 p0 = transform.position;
        while (t < .6f) { t += Time.deltaTime; transform.position = p0 + Vector3.up * t * t * 30; yield return null; }
        gameObject.SetActive(false);
    }
}

// Bolgeye gore muzik: lobi / ofis / patron kapisi. Mini oyunlar bitince kendiliginden geri doner.
public class MusicZone : MonoBehaviour
{
    public Func<Vector2, string> pick;
    float hold;
    void Update()
    {
        var p = Player.I;
        hold -= Time.deltaTime;
        if (!p || p.dead || Game.I.locked > 0 || pick == null || hold > 0) return;
        if (Game.I.level == null || Game.I.level.done) return;   // gun sonu kartinda bolge muzigi geri gelmesin
        string m = pick(p.rb.position);
        if (m != Sfx.Current) { Sfx.Music(m); hold = 1.5f; }
    }
}

// Yakina gelince yanip sonen kucuk balon ("Pşşt!").
public class Psst : MonoBehaviour
{
    WorldLabel l; float range;
    public static Psst Add(GameObject owner, string text, float range)
    {
        var g = new GameObject("psst"); g.transform.SetParent(owner.transform, false);
        var p = g.AddComponent<Psst>();
        p.l = WorldLabel.Add(g, text, new Vector2(.5f, 1.85f), 18, Color.white);
        p.range = range;
        return p;
    }
    void Update()
    {
        var p = Player.I;
        float d = p ? Vector2.Distance(p.rb.position, transform.position) : 99;
        bool near = p && !p.dead && d < range && d > 1.7f;
        l.visible = near && Game.I.locked == 0 && Mathf.Repeat(Time.time, 2.4f) < 1.1f;
    }
}

// v6: Ihtiyac balonu. NPC'nin basinda istedigi seyin simgesi (yazi yok). show false olunca gizlenir.
public class NeedBubble : MonoBehaviour
{
    public Func<bool> show;
    SpriteRenderer bub, icon;
    Vector2 basePos;
    float t;

    public static NeedBubble Add(Transform owner, string iconName, Vector2 offset, Func<bool> show)
    {
        var g = new GameObject("Balon");
        g.transform.SetParent(owner, false);
        g.transform.localPosition = offset;
        var nb = g.AddComponent<NeedBubble>();
        nb.show = show; nb.basePos = offset;
        nb.bub = g.AddComponent<SpriteRenderer>(); nb.bub.sprite = Art.S("balon"); nb.bub.sortingOrder = 20;
        var ig = new GameObject("Simge");
        ig.transform.SetParent(g.transform, false);
        ig.transform.localPosition = new Vector2(0, 4f / 16);   // balon govdesinin icinde
        nb.icon = ig.AddComponent<SpriteRenderer>(); nb.icon.sprite = Art.S(iconName); nb.icon.sortingOrder = 21;
        return nb;
    }

    void Update()
    {
        bool on = show == null || show();
        if (bub.enabled != on) { bub.enabled = on; icon.enabled = on; }
        if (!on) return;
        t += Time.deltaTime;
        transform.localPosition = basePos + Vector2.up * Mathf.Round(Mathf.Sin(t * 3f) * 1.5f) / 16f;
    }
}
