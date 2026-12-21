using System.Collections;
using UnityEngine;

// Gun 3 cephesindeki donen guvenlik kamerasi. Kovalamaz: saga sola tarayan bir gorus konisi vardir.
// Oyuncu koninin icinde ve Physics2D.Raycast ile gorus hatti acik ise 0.45 sn "TESPIT!" kilidi, cikamazsa kontrol noktasi.
// Karsi hamleler: mazeret (F) 6 sn kor eder; yanindaki kutuya 2 atas sokmak kamerayi bolum boyunca kapatir.
public class SecurityCamera2D : MonoBehaviour, IHit
{
    public float range = 5.5f, halfAngle = 17f;       // koni uzunlugu (birim) ve yarim acisi (derece)
    public float centerAngle = -90f, sweep = 55f;     // tarama merkezi (-90 = asagi) ve saga-sola genligi
    public float sweepPeriod = 4.6f, lockTime = .45f, blindTime = 6f; // tam salinim, kilitlenme ve mazeretle korluk sureleri

    SpriteRenderer sr; NpcPerception2D eye; WorldLabel tag;   // kamera sprite'i, Raycast2D gorus bileseni, "TESPIT!" yazisi
    Mesh mesh; MeshRenderer coneMr; Material coneMat;         // yari saydam gorus konisinin dinamik 2D ucgen mesh'i
    float t, t0, lockT, blindT, angle;                        // t: anlik faz, t0: respawn baslangic fazi, lockT: kilitlenme, blindT: korluk, angle: anlik aci
    int state;                                                // 0: tarama, 1: kilitleniyor, 2: kor (mazeret), 3: kalici kapali (2 atas)
    const int Segments = 14;                                  // koni yayini cizen ucgen dilim sayisi

    public bool Off => state == 3;
    // test ve hata ayiklama icin: anlik durum ozeti
    public string Info() { var p = Player.I; return $"aci={angle:0} durum={state} gorus={(p ? Sees(p) : false)} los={(p ? eye.CanSee(Lens, p.rb.position + new Vector2(0, .45f), range) : false)} lens={Lens} p={(p ? p.rb.position : Vector2.zero)}"; }
    Vector2 Lens => (Vector2)transform.position + new Vector2(0, .35f);
    public Vector2 HitPos => state >= 2 ? new Vector2(-9999, -9999) : (Vector2)transform.position + new Vector2(0, -.2f);
    void OnEnable() { Hits.all.Add(this); }
    void OnDisable() { Hits.all.Remove(this); }

    // Donen guvenlik kamerasi, Raycast2D gorus bileseni ve dinamik ucgen yelpazesi koni mesh'ini kurar.
    public static SecurityCamera2D Add(Transform parent, Vector2 pos, float phase)
    {
        var sr = Art.Put("kamera0", pos, 12, parent);
        sr.gameObject.name = "Kamera";
        var c = sr.gameObject.AddComponent<SecurityCamera2D>();
        c.sr = sr; c.t = phase; c.t0 = phase;
        c.eye = sr.gameObject.AddComponent<NpcPerception2D>();
        // yari saydam gorus konisi: tek bir ucgen yelpazesi (mesh), her karede yeniden kurulur
        var cg = new GameObject("Koni"); cg.transform.SetParent(parent, false);
        c.mesh = new Mesh { name = "KameraKonisi" };
        cg.AddComponent<MeshFilter>().sharedMesh = c.mesh;
        c.coneMr = cg.AddComponent<MeshRenderer>();
        c.coneMat = new Material(Shader.Find("Sprites/Default"));
        c.coneMr.sharedMaterial = c.coneMat;
        c.coneMr.sortingOrder = 9;
        var lg = new GameObject("Tespit"); lg.transform.SetParent(sr.transform, false);
        c.tag = WorldLabel.Add(lg, "TESPİT!", new Vector2(0, 1.1f), 22, UI.Red);
        c.tag.visible = false;
        return c;
    }

    // ataşla kisa devre: bolum boyunca kapanir
    public void ShortCircuit()
    {
        state = 3; tag.visible = false;
        sr.sprite = Art.S("kamera_kor"); sr.color = new Color(.55f, .55f, .6f);
        coneMr.enabled = false;
        Debug.Log("OFIS kamera kalici kapandi");
    }

    // Mazeret (F) isabet edince kamerayi 6 sn kor eder (koniyi kapatir).
    public bool Hit()
    {
        if (state >= 2) return false;
        state = 2; blindT = blindTime; tag.visible = false;
        sr.sprite = Art.S("kamera_kor");
        Sfx.Play("kivilcim", .55f);
        UI.I.Toast("Mazeret: \"Kamera bakımda.\" 6 sn kör!", 2.4f, new Color(.30f, .40f, .55f));
        Debug.Log("OFIS kamera kor edildi");
        return true;
    }

    // Tarama acisini sallar; oyuncuyu gorunce 0.45 sn kilitlenip kontrol noktasina gonderir.
    void Update()
    {
        var g = Game.I;
        if (state == 3) return;
        bool frozen = g.locked > 0 || UI.PauseBlock;
        var p = Player.I;
        if (frozen)
        {
            // olum karti ya da diyalog: kilit iptal, sahne yeniden basladiginda tarama devam eder
            if (state == 1) { state = 0; tag.visible = false; }
            Draw();
            return;
        }
        float dt = Time.deltaTime;
        if (state == 2)
        {
            blindT -= dt;
            coneMr.enabled = false;
            sr.transform.localPosition = Vector3.zero;
            if (blindT <= 0) { state = 0; sr.sprite = Art.S("kamera0"); }
            return;
        }
        coneMr.enabled = true;
        if (state == 0)
        {
            t += dt;
            // uclarda kisa duraklamali yumusak tarama
            float k = Mathf.Sin(t / sweepPeriod * Mathf.PI * 2);
            angle = centerAngle + sweep * Mathf.Clamp(k * 1.15f, -1, 1);
            sr.sprite = Art.S(Mathf.Repeat(t, 1f) < .5f ? "kamera0" : "kamera1");
            sr.flipX = Mathf.Cos(angle * Mathf.Deg2Rad) < 0;
            if (p && !p.dead && Time.time >= Player.respawnGraceUntil && Sees(p))
            {
                state = 1; lockT = lockTime; tag.visible = true;
                Sfx.Play("alarm", .45f);
                Debug.Log("OFIS kamera tespit");
            }
        }
        else if (state == 1)
        {
            lockT -= dt;
            tag.visible = Mathf.Repeat(lockT, .16f) < .1f;
            if (!p || p.dead || !Sees(p)) { state = 0; tag.visible = false; }
            else if (lockT <= 0)
            {
                state = 0; tag.visible = false;
                g.Kill("Güvenlik kamerası yakaladı: İzinsiz tırmanış!", "Kameraya yakalandın");
            }
        }
        Draw();
    }

    // oyuncunun gogsu ya da basi konide mi ve duvar arkasinda degil mi
    // Oyuncunun koni acisi + menzil icinde ve Physics2D.Raycast ile duvar arkasinda olmadigini denetler.
    bool Sees(Player p)
    {
        foreach (float dy in new[] { .45f, 1.15f })
        {
            Vector2 pt = p.rb.position + new Vector2(0, dy);
            Vector2 d = pt - Lens;
            if (d.magnitude > range) continue;
            float a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            if (Mathf.Abs(Mathf.DeltaAngle(a, angle)) > halfAngle) continue;
            if (eye.CanSee(Lens, pt, range)) return true;
        }
        return false;
    }

    // Anlik tarama acisina gore yari saydam gorus konisinin 2D mesh ucgenlerini yeniden cizer.
    void Draw()
    {
        if (!coneMr.enabled) return;
        var v = new Vector3[Segments + 2];
        var c = new Color[Segments + 2];
        var tri = new int[Segments * 3];
        Color col = state == 1 ? new Color(1f, .2f, .15f, .38f) : new Color(1f, .92f, .35f, .2f);
        Color edge = new Color(col.r, col.g, col.b, col.a * .35f);
        v[0] = Lens; c[0] = col;
        for (int i = 0; i <= Segments; i++)
        {
            float a = (angle - halfAngle + 2 * halfAngle * i / Segments) * Mathf.Deg2Rad;
            v[i + 1] = Lens + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * range;
            c[i + 1] = edge;
        }
        for (int i = 0; i < Segments; i++) { tri[i * 3] = 0; tri[i * 3 + 1] = i + 2; tri[i * 3 + 2] = i + 1; }
        mesh.Clear(); mesh.vertices = v; mesh.colors = c; mesh.triangles = tri;
        mesh.RecalculateBounds();
    }

    // Oyuncu yeniden dogunca: kilit iptal, tarama baslangic fazina doner. Kor ya da kalici kapali kamera oyle kalir.
    public void ResetForRespawn()
    {
        if (state == 3 || state == 2) return;
        state = 0; lockT = 0; tag.visible = false;
        t = t0;
    }

    void OnDestroy()
    {
        if (coneMr) Destroy(coneMr.gameObject);
        if (coneMat) Destroy(coneMat);
        if (mesh) Destroy(mesh);
    }

    // Kameranin yanindaki reset kutusu: E + 2 atas -> kamera kalici kapanir.
    public static void AddBox(Level L, SecurityCamera2D cam, float x, float y)
    {
        var box = L.Deco("kamera_kutu", x, y, 6);
        bool used = false;
        Interact.Add(box.gameObject, "Ataşla Kısa Devre — 2 Ataş", () => BoxUse(box, cam, () => used, () => used = true), 1.3f);
    }

    static IEnumerator BoxUse(SpriteRenderer box, SecurityCamera2D cam, System.Func<bool> used, System.Action setUsed)
    {
        var g = Game.I;
        if (used() || !cam || cam.Off) { yield return UI.I.Talk("Deniz|Kutu yandı. Kamera da."); yield break; }
        if (!g.SpendAtas(2))
        {
            yield return UI.I.Talk($"Deniz|Reset deliği iki tane. Ataşım {g.atasCep}.", "Deniz|Kısa devre de emek ister.");
            yield break;
        }
        setUsed();
        box.sprite = Art.S("kamera_kutu_kapali");
        Sfx.Play("kivilcim", .6f);
        Puff.Spawn((Vector2)box.transform.position + Vector2.up * .5f, 6, box.transform.parent, new Color(1f, .9f, .5f));
        cam.ShortCircuit();
        UI.I.Toast("Kısa devre! Kamera bölüm boyunca kapalı.", 2.6f, UI.Green);
        yield return UI.I.Talk("Deniz|Bir ataş kilit açar. İki ataş güvenlik sistemini.");
    }
}
