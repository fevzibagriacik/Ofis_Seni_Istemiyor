using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Aile balonu: Kariyer Portali'nda Deniz'i takip eden, mesaj atan, arayan balon. Mazeret ile susturulur.

// Aile balonu (portal): pesinden gelir, her birkac saniyede baska bir sey yapar.
// Iter, mesaj yagdirir, sesli mesaj dalgasi yollar, foto atar, dua eder, arar. Mazeret susturur.
// Hep ekranda kalir; sozleri sol alttaki "Annem" kutusunda okunur (UI.Mom).
public class Aile : MonoBehaviour, IHit
{
    public Rect zone;
    // Gorev 020: ne zaman saldirsin (null = bolgede hep) ve eylem araliklari.
    public Func<bool> when;
    public float firstDelay = .8f, gapMin = 2.2f, gapMax = 3.2f;
    string[] lines;
    int li, lastAct = -1, autoK;
    float t, actT = .8f, stunT, sayT, lastCall = -99;   // ilk eylem hemen gelsin
    bool busy, duaUsed;
    WorldLabel dots;
    SpriteRenderer sr;
    Vector2 hoverOff = new Vector2(-2.2f, 2.6f);

    public Vector2 HitPos => (Vector2)transform.position + Vector2.up * .5f;
    void OnEnable() { Hits.all.Add(this); }
    void OnDisable() { Hits.all.Remove(this); }

    public static Aile Add(Transform parent, Rect zone, string[] lines)
    {
        var sr = Art.Put("aile0", new Vector2(zone.xMin + 2, zone.yMax), 13, parent);
        Anim.Add(sr, Art.Frames("aile", 2), 3);
        var a = sr.gameObject.AddComponent<Aile>();
        a.zone = zone; a.lines = lines; a.sr = sr;
        a.dots = WorldLabel.Add(sr.gameObject, "...", new Vector2(0, 1.2f), 20, new Color(1f, .86f, .92f));
        a.dots.visible = false;
        a.li = UnityEngine.Random.Range(0, lines.Length);
        a.actT = a.firstDelay;
        return a;
    }

    string Line() => lines[li++ % lines.Length];

    // Soz sol alttaki kutuya gider (ekran disina tasmaz). Balonun ustunde yalniz "..." yanip soner.
    void Say(string s, float d = 2.6f, bool pop = true)
    {
        UI.I.Mom(s, Mathf.Max(d + 1f, 3.5f), pop);
        sayT = Mathf.Max(d, 1.5f);
    }

    public bool Hit()
    {
        if (stunT > 0) return false;
        StopAllCoroutines(); busy = false;
        stunT = 6f; actT = 3f;
        Say("Tamam tamam, sustum.", 3f);
        Sfx.Play("sersem", .5f);
        StartCoroutine(Later(3.2f, () => Say("Ama yemeğini ye.", 2.5f)));
        return true;
    }

    IEnumerator Later(float s, Action a) { yield return new WaitForSeconds(s); a(); }

    // Etap basladi: ilk eylem hemen gelsin.
    public void Engage() { actT = firstDelay; }

    // Etap bitti: elindekini birakir, son bir soz soyler.
    public void Bye(string s)
    {
        StopAllCoroutines(); busy = false;
        Say(s, 3f);
    }

    Player P => Player.I;
    bool Ok => P && !P.dead && zone.Contains(P.rb.position) && (when == null || when());

    void Update()
    {
        var p = P;
        if (!p) return;
        float dt = Time.deltaTime;
        t += dt;
        if (sayT > 0) sayT -= dt;
        dots.visible = sayT > 0 && Mathf.Repeat(t, .6f) < .4f;
        Vector2 pp = p.rb.position;
        if (stunT > 0)
        {
            stunT -= dt;
            sr.color = new Color(1, 1, 1, .6f);
            transform.position = Vector2.MoveTowards(transform.position, pp + new Vector2(-4f, 4f), 3f * dt);
            if (stunT <= 0) sr.color = Color.white;
            return;
        }
        if (!Ok)
        {
            if (busy) { StopAllCoroutines(); busy = false; }
            transform.position = Vector2.MoveTowards(transform.position, new Vector2(zone.xMin + 1, zone.yMax), 4f * dt);
            return;
        }
        if (busy || Game.I.locked > 0) return;
        transform.position = Vector2.MoveTowards(transform.position, pp + hoverOff + Vector2.up * Mathf.Sin(t * 1.7f) * .4f, 5f * dt);
        actT -= dt;
        if (actT <= 0) StartCoroutine(Act(Pick()));
    }

    // Oyuncu bolgedeyken balon kameranin icinde kalir (yazisi zaten kutuda).
    void LateUpdate()
    {
        if (!Ok || !View.I || !View.I.cam) return;
        Vector2 c = View.I.cam.transform.position;
        var pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, c.x - View.HalfW + 1.2f, c.x + View.HalfW - 1.2f);
        pos.y = Mathf.Clamp(pos.y, c.y - View.HalfH + 2.5f, c.y + View.HalfH - 1.6f);
        transform.position = pos;
    }

    // Dua yalniz bir kez ve cep neredeyse bosken: mazeret biriktirilemez.
    bool DuaOk => !duaUsed && Game.I.ammo < 2;

    // 0 it, 1 yaziyor, 2 sesli mesaj, 3 foto, 4 dua, 5 arama
    int Pick()
    {
        if (Game.auto)
        {
            for (int k = 0; k < 6; k++)
            {
                int a = new[] { 1, 4, 2, 3, 0, 5 }[autoK++ % 6];
                if (a != 4 || DuaOk) return a;
            }
            return 0;
        }
        int[] w = { 25, 20, 18, 12, 10, 15 };
        for (int tries = 0; tries < 20; tries++)
        {
            int r = UnityEngine.Random.Range(0, 100), a = 0;
            while (r >= w[a]) { r -= w[a]; a++; }
            if (a == lastAct) continue;
            if (a == 5 && Time.time - lastCall < 18) continue;
            if (a == 4 && !DuaOk) continue;
            return a;
        }
        return 0;
    }

    IEnumerator Act(int a)
    {
        busy = true; lastAct = a;
        Debug.Log("OFIS aile " + a);
        switch (a)
        {
            case 0: yield return Push(Line()); break;
            case 1: yield return Typing(); break;
            case 2: yield return Voice(); break;
            case 3: yield return Photo(); break;
            case 4: yield return Dua(); break;
            default: yield return Call(); break;
        }
        actT = UnityEngine.Random.Range(gapMin, gapMax);
        busy = false;
    }

    IEnumerator Push(string line)
    {
        Say(line, 2.8f);
        float k = 0;
        while (k < 1.4f && Ok)
        {
            k += Time.deltaTime;
            Vector2 goal = P.rb.position + Vector2.up * .8f;
            transform.position = Vector2.MoveTowards(transform.position, goal, 6.5f * Time.deltaTime);
            if (Game.I.locked == 0 && Vector2.Distance(transform.position, goal) < .7f)
            {
                P.Knock(new Vector2(-7f, 6f));   // aile hep geri ceker
                Sfx.Play("yay", .4f);
                break;
            }
            yield return null;
        }
        yield return Hover(.6f);
    }

    IEnumerator Hover(float d)
    {
        for (float k = 0; k < d && Ok; k += Time.deltaTime)
        {
            transform.position = Vector2.MoveTowards(transform.position, P.rb.position + hoverOff, 5f * Time.deltaTime);
            yield return null;
        }
    }

    IEnumerator Typing()
    {
        Say("yazıyor.", 1f);
        for (int i = 1; i < 6; i++) { yield return Hover(.25f); Say("yazıyor" + new string('.', 1 + i % 3), 1f, false); }
        yield return Hover(.25f);
        string[] w = Line().Split(' ');
        string s = "";
        foreach (var x in w)
        {
            s += (s == "" ? "" : " ") + x;
            Say(s, 3f, false);
            Sfx.Play("mesaj", .4f, .1f);
            yield return Hover(.32f);
        }
        Say(s + " ???", 3f, false);
        Sfx.Play("mesaj", .45f, .1f);
        yield return Hover(.8f);
    }

    // Zemine inen sesli mesaj dalgasi oyuncuya dogru kayar; degerse iter. Ustunden atla.
    IEnumerator Voice()
    {
        Say("Sesli mesaj (4:37)", 3f);
        Sfx.Play("sesli", .5f);
        float gy = Ground(transform.position.x, transform.position.y);
        var w = Art.Put("ses_dalgasi", new Vector2(transform.position.x, gy), 9, transform.parent);
        WorldLabel.Add(w.gameObject, "4:37", new Vector2(0, .9f), 16, Color.white);
        Temp.Add(w.gameObject, 4.5f);
        float dir = Mathf.Sign(P.rb.position.x - transform.position.x), trav = 0;
        bool hit = false;
        while (trav < 13 && Ok && w)
        {
            float step = 4.2f * Time.deltaTime;
            trav += step;
            float nx = w.transform.position.x + dir * step, ny = Ground(nx, gy + 1.5f);
            if (ny < gy - 2.5f) break;
            w.transform.position = new Vector2(nx, ny);
            w.transform.localScale = new Vector3(1, 1 + .15f * Mathf.Sin(t * 20), 1);
            Vector2 d = P.rb.position - (Vector2)w.transform.position;
            if (!hit && Game.I.locked == 0 && Mathf.Abs(d.x) < .55f && d.y < .6f && d.y > -.3f)
            {
                hit = true;
                P.Knock(new Vector2(dir * 4f, 7f));
                Sfx.Play("sesli", .6f);
                Say("...ve sonra teyzen dedi ki...", 2.5f);
                break;
            }
            yield return null;
        }
        if (w) { Puff.Spawn(w.transform.position, 5, transform.parent, new Color(.6f, 1f, .7f)); Destroy(w.gameObject); }
        yield return Hover(.4f);
    }

    // Foto: oyuncunun onune duser, 3 sn kisa bir platform olur.
    IEnumerator Photo()
    {
        Say("Komşunun oğlu! NASA'da!", 3f);
        float x = P.rb.position.x + (P.Face > 0 ? 1.8f : -1.8f);
        float y = transform.position.y + .5f, gy = Ground(x, P.rb.position.y + 3f);
        var f = Art.Put("foto", new Vector2(x, y), 8, transform.parent);
        Temp.Add(f.gameObject, 6f);
        WorldLabel.Add(f.gameObject, "NASA", new Vector2(0, 1.1f), 16, UI.Yellow);
        float v = 0, fy = y;
        bool landed = false;
        while (!landed)
        {
            v += 25 * Time.deltaTime;
            fy -= v * Time.deltaTime;
            if (fy <= gy) { fy = gy; landed = true; }
            f.transform.position = new Vector2(x, fy);
            if (P && !P.dead && Game.I.locked == 0 && Vector2.Distance(f.transform.position, P.rb.position + Vector2.up * .6f) < .6f)
            {
                P.Knock(new Vector2(P.Face > 0 ? -3f : 3f, 3f));
                Sfx.Play("inis", .6f);
            }
            yield return null;
        }
        Sfx.Play("inis", .5f);
        var c = f.gameObject.AddComponent<BoxCollider2D>(); c.size = new Vector2(.95f, .2f); c.offset = new Vector2(0, .9f); c.usedByEffector = true;
        var e = f.gameObject.AddComponent<PlatformEffector2D>(); e.useOneWay = true; e.surfaceArc = 170;
        f.GetComponent<Temp>().Restart(3f);
        yield return Hover(.5f);
    }

    // Dua: balondan isikli bir dua suzulur, oyuncunun onune iner. Bolgede bir kez; alinmazsa 9 sn sonra soner.
    IEnumerator Dua()
    {
        duaUsed = true;
        Say("Sana dua ettim. İletildi mi?", 3f);
        Sfx.Play("dua", .5f);
        float x = P.rb.position.x + (P.Face > 0 ? 2.2f : -2.2f);
        float gy = Ground(x, P.rb.position.y + 3f);
        var target = new Vector2(x, gy + .7f);
        var du = Pickup.Add(transform.parent, "dua", target, () =>
        {
            Game.I.AddAmmo(1);
            UI.I.Toast("Annem dua etti. +1 mazeret", 2.5f, new Color(.70f, .30f, .48f));
            UI.I.Mom("İki mavi tik. Gördüm.", 3f);
        }, "dua");
        du.can = () => Game.I.ammo < Game.MaxAmmo;
        du.transform.localScale = new Vector3(1.6f, 1.6f, 1);
        du.Glow("dua_isik").GlideFrom((Vector2)transform.position + Vector2.up * .4f, 1.1f);
        Temp.Add(du.gameObject, 9f);
        yield return Hover(1.2f);
        if (du) Puff.Spawn(target + Vector2.up * .3f, 8, transform.parent, new Color(1f, .93f, .6f));
        yield return Hover(.4f);
    }

    // Arama: 2 sn calar. Uzaklasmazsan "acarsin": 45 dakika sonra kontrol noktasindasin.
    IEnumerator Call()
    {
        lastCall = Time.time;
        var ph = Art.Put("telefon", (Vector2)transform.position + new Vector2(0, 1.6f), 14, transform);
        Temp.Add(ph.gameObject, 2.6f);
        float k = 0;
        Say("Annem arıyor... (uzaklaş!)", 2.4f);
        while (k < 2.2f && Ok)
        {
            k += Time.deltaTime;
            ph.transform.localPosition = new Vector3(Mathf.Sin(k * 50) * .06f, 1.6f, 0);
            if (Mathf.Repeat(k, .9f) < Time.deltaTime) Sfx.Play("telefon", .45f);
            yield return null;
        }
        if (ph) Destroy(ph.gameObject);
        if (!Ok) yield break;
        if (Vector2.Distance(transform.position, P.rb.position) < 5f)
        {
            UI.I.MomHide();
            Game.I.StartCoroutine(Game.I.Lock(Answered()));
            yield return new WaitForSeconds(.5f);
        }
        else
        {
            Say("Neden açmıyorsun?!", 2f);
            yield return Push("Neden açmıyorsun?!");
        }
    }

    IEnumerator Answered()
    {
        yield return UI.I.Talk("Annem|Alo? Yemek yedin mi? Bir de şu staj...", "Anlatıcı|45 dakika sonra...");
        yield return UI.I.Fade(1, .3f);
        if (P) P.Teleport(Game.I.checkpoint);
        yield return UI.I.Fade(0, .4f);
    }

    // x'te, y'nin altindaki ilk kati zemin
    static readonly RaycastHit2D[] rh = new RaycastHit2D[8];
    public static float Ground(float x, float fromY)
    {
        int n = Physics2D.RaycastNonAlloc(new Vector2(x, fromY), Vector2.down, rh, 30f);
        float best = fromY - 30;
        for (int i = 0; i < n; i++)
        {
            var c = rh[i].collider;
            if (c.isTrigger || c.GetComponent<Player>() || rh[i].normal.y < .5f) continue;
            if (rh[i].point.y > best) best = rh[i].point.y;
        }
        return best;
    }
}
