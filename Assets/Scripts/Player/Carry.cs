using UnityEngine;

// v6: Deniz'in kucagindakiler. Ayri pencere yok, dunyada oynanir.
// Koli (Game.koli): 1.204 ret mektubu; yavaslatir, az zipla. Cop kutusuna atilinca biter.
// Cay (Game.cay): ziplamak, sert inmek, itilmek, islak zeminde kaymak dokur; zamanla sogur.
// Yarisindan azi kalirsa ya da soguyunca elden gider (yeniden demlenir).
public class Carry : MonoBehaviour
{
    public static Carry I;
    public const float CoolTime = 50f, MinLevel = .45f;
    Player p;
    SpriteRenderer koli, glass;
    readonly SpriteRenderer[] steam = new SpriteRenderer[3];
    float t;

    public static void Attach(Player p)
    {
        var c = p.gameObject.AddComponent<Carry>();
        c.p = p; I = c;
        c.koli = Make("koli", p.Vis, 11);
        c.glass = Make("cayE1_7", p.Vis, 11);
        for (int i = 0; i < 3; i++) c.steam[i] = Make("buhar", c.glass.transform, 12);
    }

    static SpriteRenderer Make(string s, Transform parent, int order)
    {
        var go = new GameObject("tasinan_" + s);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Art.S(s); sr.sortingOrder = order; sr.enabled = false;
        return sr;
    }

    void LateUpdate()
    {
        var g = Game.I;
        if (g == null) return;
        t += Time.deltaTime;
        int f = p.Face;
        if (p.dead && g.cay) g.cay = false;   // olunce cay gider (koli kalir)
        koli.enabled = g.koli && !p.dead;
        if (koli.enabled) koli.transform.localPosition = new Vector2(f * 4f / 16, 5f / 16);
        glass.enabled = g.cay;
        if (!glass.enabled) { foreach (var s in steam) s.enabled = false; return; }
        // dokulme / soguma: yalniz oyun akarken (diyalog, mini oyun, durdurma sirasinda zaman donar)
        if (g.locked == 0 && !UI.PauseBlock)
        {
            g.cayHeat -= Time.deltaTime / CoolTime;
            if (p.slipT > 0 && p.grounded && Mathf.Abs(p.rb.linearVelocity.x) > 1f) g.cayLevel -= .3f * Time.deltaTime;
        }
        int n = Mathf.Clamp(Mathf.CeilToInt(g.cayLevel * 7 - .01f), 0, 7);
        glass.sprite = Art.S($"cayE{g.cayKind}_{n}");
        glass.transform.localPosition = new Vector2(f * 6f / 16, 6f / 16);
        int wisps = g.cayHeat > .66f ? 3 : g.cayHeat > .33f ? 2 : g.cayHeat > 0 ? 1 : 0;
        for (int i = 0; i < 3; i++)
        {
            steam[i].enabled = i < wisps;
            float y = Mathf.Repeat(t * .9f + i * .33f, 1f);
            steam[i].transform.localPosition = new Vector2((i - 1) * 2f / 16, Mathf.Round(9 + y * 6) / 16f);
            steam[i].color = new Color(1, 1, 1, 1 - y);
        }
        if (g.cayLevel < MinLevel) Lose("Çay döküldü.");
        else if (g.cayHeat <= 0) Lose("Çay soğudu.");
    }

    void Lose(string msg)
    {
        Game.I.cay = false;
        UI.I.Toast(msg, 2.5f, new Color(.62f, .22f, .14f));
        Sfx.Play("hata", .45f);
        Debug.Log("OFIS cay kayip: " + msg);
    }

    void Spill(float a)
    {
        var g = Game.I;
        if (!g.cay || a <= 0) return;
        g.cayLevel -= a;
        Puff.Spawn((Vector2)glass.transform.position + Vector2.up * .3f, 4, p.transform.parent, Kind(g.cayKind));
        Sfx.Play("su", .35f, .2f);
        Debug.Log($"OFIS cay dokuldu: -{a:0.00} kalan={g.cayLevel:0.00}");
    }

    public static Color Kind(int k) => k == 0 ? new Color(.88f, .63f, .29f) : k == 1 ? new Color(.72f, .25f, .12f) : new Color(.23f, .10f, .05f);
    public void Jumped() => Spill(.2f);
    public void Landed(float vy) { if (vy < -9f) Spill(Mathf.Clamp01((-vy - 9f) / 8f) * .35f); }
    public void Knocked() => Spill(.4f);
}
