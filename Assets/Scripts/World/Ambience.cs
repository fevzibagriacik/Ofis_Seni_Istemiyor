using System.Collections.Generic;
using UnityEngine;

// Bolum atmosferi, yasayan arka plan detaylari, buhar/toz parcaciklari ve istege bagli kucuk kesif nesneleri.
// Mevcut bolum mantigini, carpismalari ve otomatik test koordinatlarini bozmadan dunyayi zenginlestirir.
public static class Ambience
{
    public static void Decorate(Level L)
    {
        if (L == null || L.root == null) return;
        switch (L.name)
        {
            case "Oda": DecorateOda(L); break;
            case "Portal": DecoratePortal(L); break;
            case "Gun1": DecorateGun1(L); break;
            case "Gun2": DecorateGun2(L); break;
            case "Gun3": DecorateGun3(L); break;
            case "Final": DecorateFinal(L); break;
        }
    }

    static SpriteRenderer PutAnim(Level L, string prefix, int frames, float fps, float x, float y, int order)
    {
        var sr = L.Deco(prefix + "0", x, y, order);
        Anim.Add(sr, Art.Frames(prefix, frames), fps);
        return sr;
    }

    static void AddSteam(Level L, float x, float y, int order = 6, float alpha = .7f)
    {
        var sr = PutAnim(L, "buhar_ince", 2, 2.2f, x, y, order);
        var w = sr.gameObject.AddComponent<SteamWisp>();
        w.origin = new Vector2(x, y);
        w.baseAlpha = alpha;
    }

    static void DecorateOda(Level L)
    {
        // Kitaplik (istege bagli espri) + abajur + kedi takvimi + asma bitki
        var shelf = L.Deco("kitaplik_oda", 10.7f, 2, -2);
        Interact.Add(shelf.gameObject, "İncele", () => UI.I.Talk(
            "Kitaplık|\"Mülakatta 100 Altın Kural\".",
            "Kitaplık|1. kural: \"Kendin ol.\" 2. kural: \"Ama çok da değil.\"",
            "Deniz|Üçüncü sayfa boş."), 1.9f).radius = 1.15f;

        var lamp = PutAnim(L, "abajur_oda", 2, 1.5f, 19.2f, 2, -2);
        lamp.gameObject.AddComponent<SoftPulse>().Setup(.92f, 1f, 2.0f);

        L.Deco("kedi_takvim", 18.0f, 4.7f, -7);
        L.Deco("bitki_asma", 5.2f, 6.2f, -4);
        L.Deco("fincan_yigin", 17.2f, 2, 2);

        // Pencere disinda gece yildizlari + odada sicak toz zerreleri
        PutAnim(L, "yildiz_gece", 2, 1.4f, 7.6f, 5.4f, -7);
        PutAnim(L, "yildiz_gece", 2, 1.1f, 8.6f, 5.1f, -7);
        AmbientMotes.Add(L.R, new Rect(1, 2.2f, 20, 6), 14, new Color(1f, .92f, .72f, .35f), new Vector2(.18f, .12f), 5);
    }

    static void DecoratePortal(Level L)
    {
        // Dijital atmosfer: havada suzulen hafif mavi/beyaz piksel zerrecikleri
        AmbientMotes.Add(L.R, new Rect(2, 3.5f, 92, 11), 36, new Color(.62f, .82f, 1f, .32f), new Vector2(-.35f, .18f), -50);
        // Spam klasorunde kucuk arka plan koli yigini
        L.Deco("kutu_koli_yigin", 90.8f, 4, -4);
        L.Deco("kutu_koli_yigin", 96.0f, 4, -4);
    }

    static void DecorateGun1(Level L)
    {
        // ---------- Zemin Lobi ----------
        var ayin = L.Deco("cerceve_ayin", 6.5f, 4.1f, -2);
        Interact.Add(ayin.gameObject, "İncele", () => UI.I.Talk(
            "Çerçeve|\"AYIN STAJYERİ\". İsim yeri boş.",
            "Deniz|Altında küçük bir not var: \"3 iş günü içinde asılacak.\""), 1.6f).radius = 1.05f;

        PutAnim(L, "saat_ofis", 2, 1f, 18.0f, 5.5f, -2);
        var ex1 = PutAnim(L, "exit_tabela", 2, 1.4f, 20.0f, 6.3f, -2);
        ex1.gameObject.AddComponent<SoftPulse>().Setup(.84f, 1f, 3.2f);
        L.Deco("yangin_tupu", 1.9f, 2, -2);
        L.Deco("bitki_asma", 5.2f, 6.7f, -4);
        L.Deco("bitki_asma", 7.8f, 6.7f, -4);

        // ---------- 2. Kat Ofis ----------
        PutAnim(L, "masaustu_pc", 2, 1.2f, 29.2f, 9, -4);
        PutAnim(L, "masaustu_pc", 2, .9f, 33.2f, 9, -4);
        var board = L.Deco("tahta_grafik", 35.6f, 10.7f, -3);
        Interact.Add(board.gameObject, "İncele", () => UI.I.Talk(
            "Beyaz Tahta|Başlık: \"Q4 SİNERJİ HEDEFİ: %400\".",
            "Beyaz Tahta|Kırmızı çizgi dümdüz yere çakılmış.",
            "Deniz|Altına biri kurşun kalemle \"Nasıl?\" yazmış."), 1.9f).radius = 1.15f;

        PutAnim(L, "saat_ofis", 2, 1f, 25.5f, 13.2f, -2);
        L.Deco("fincan_yigin", 23.75f, 9, 2);
        L.Deco("bitki_asma", 21.8f, 13.8f, -4);
        L.Deco("yangin_tupu", 19.3f, 9, -2);
        AddSteam(L, 22.9f, 10.35f, 6, .75f);   // kahve makinesi buhari
        AddSteam(L, 24.7f, 10.15f, 6, .85f);   // cay ocagi buhari

        // ---------- Alt Kat Mutfak ----------
        var cat = L.Deco("kedi_takvim", 35.6f, 4.3f, -3);
        Interact.Add(cat.gameObject, "İncele", () => UI.I.Talk(
            "Takvim|Dala tutunan kedi: \"DAYAN!\"",
            "Deniz|Sayfa hâlâ Mart 2021'de. Kimse çevirmemiş."), 1.5f).radius = 1.05f;

        PutAnim(L, "saat_ofis", 2, 1f, 33.9f, 5.6f, -2);
        L.Deco("kutu_koli_yigin", 42.6f, 2, -4);
        L.Deco("kutu_koli_yigin", 47.4f, 2, -4);
        L.Deco("yangin_tupu", 54.4f, 2, -2);
        L.Deco("fincan_yigin", 31.9f, 2.94f, -3);
        Kitchen(L);
        AddSteam(L, 33.9f, 3.65f, 6, .6f);     // mikrodalga ustu ince buhar

        // ---------- 3. Kat ----------
        PutAnim(L, "masaustu_pc", 2, 1.1f, 51.8f, 16, -4);
        PutAnim(L, "saat_ofis", 2, 1f, 48.6f, 18.8f, -2);
        var ex3 = PutAnim(L, "exit_tabela", 2, 1.3f, 46.8f, 19.4f, -2);
        ex3.gameObject.AddComponent<SoftPulse>().Setup(.84f, 1f, 3.0f);
        L.Deco("cerceve_ayin", 59.8f, 18.2f, -3);

        // Gun isigi toz zerrecikleri + cam disinda uzak sehir kuslari
        AmbientMotes.Add(L.R, new Rect(2, 2.5f, 60, 18), 32, new Color(1f, .96f, .82f, .34f), new Vector2(.15f, .10f), 12);
        SkyBird.SpawnFlock(L.R, new Rect(-2, 7, 68, 13), 5, -85);
    }

    // Gun 1 alt kat: sehir manzarasi yerine fayansli mutfak. Yalniz gorunum; carpisma yok, yol acik.
    static void Kitchen(Level L)
    {
        const float x0 = 20.5f, x1 = 45f;
        void Wall(string s, float y, float h)
        {
            var sr = L.Deco(s, x0, y, -60);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(x1 - x0, h);
        }
        Wall("t_fayans", 2, 6);
        Wall("t_fayans_bordur", 4, 1);
        L.Deco("mutfak_kolon", x0, 2, -59);
        L.Deco("mutfak_kolon", x1, 2, -59);
        L.Deco("buzdolabi", 25.8f, 2, -5);
        L.Deco("mutfak_tezgah", 30.6f, 2, -5);
        L.Deco("mutfak_dolap", 28.4f, 5.3f, -5);
        L.Deco("yemek_masasi", 40.2f, 2, -5);
    }

    static void DecorateGun2(Level L)
    {
        // B1 arsiv: koli yiginlari, yangin tupu, parlayan yesil cikis tabelasi
        L.Deco("yangin_tupu", 2.7f, 16, -2);
        L.Deco("kutu_koli_yigin", 14.5f, 16, -4);
        L.Deco("kutu_koli_yigin", 39.2f, 16, -4);
        var exB1 = PutAnim(L, "exit_tabela", 2, 1.6f, 55.3f, 19.4f, -2);
        exB1.gameObject.AddComponent<SoftPulse>().Setup(.72f, 1f, 4.2f);

        // B2 buhar koridoru & Murat'in kampi
        L.Deco("kutu_koli_yigin", 60.6f, 9, -4);
        L.Deco("fincan_yigin", 57.2f, 9, 2);
        L.Deco("kedi_takvim", 58.6f, 11.4f, -3);
        var exB2 = PutAnim(L, "exit_tabela", 2, 1.4f, 7.6f, 12.2f, -2);
        exB2.gameObject.AddComponent<SoftPulse>().Setup(.72f, 1f, 3.8f);
        AddSteam(L, 47.8f, 10.6f, 6, .65f);    // vana ustu ince buhar
        AddSteam(L, 20.6f, 14.8f, 6, .75f);    // baca ustu buhar

        // B3 sunucu kati & IK
        L.Deco("yangin_tupu", 4.5f, 2, -2);
        PutAnim(L, "saat_ofis", 2, 1f, 52.8f, 5.2f, -2);
        AddSteam(L, 9.6f, 3.35f, 6, .6f);      // 1998 kahve makinesi buhari
        L.Deco("cerceve_ayin", 59.0f, 4.6f, -3);

        // Bodrum tozlari
        AmbientMotes.Add(L.R, new Rect(2, 2.5f, 60, 20), 34, new Color(.78f, .80f, .70f, .28f), new Vector2(.10f, -.08f), 12);
    }

    static void DecorateGun3(Level L)
    {
        // Lobi
        L.Deco("cerceve_ayin", 3.3f, 4.2f, -2);
        PutAnim(L, "saat_ofis", 2, 1f, 9.8f, 5.4f, -2);
        L.Deco("yangin_tupu", 10.8f, 2, -2);
        L.Deco("kutu_koli_yigin", 15.2f, 2, -4);

        // Yonetim kati (y=44)
        PutAnim(L, "saat_ofis", 2, 1f, 12.0f, 47.6f, -3);
        PutAnim(L, "masaustu_pc", 2, 1.1f, 22.5f, 44, -4);
        var exY = PutAnim(L, "exit_tabela", 2, 1.3f, 27.6f, 48.2f, -3);
        exY.gameObject.AddComponent<SoftPulse>().Setup(.85f, 1f, 2.8f);
        L.Deco("bitki_asma", 6.8f, 48.4f, -4);
        L.Deco("bitki_asma", 18.2f, 48.4f, -4);

        // Cephe disinda ucan sehir kuslari + yuksek irtifa ruzgar parcaciklari
        SkyBird.SpawnFlock(L.R, new Rect(12, 14, 30, 32), 6, -85);
        AmbientMotes.Add(L.R, new Rect(14, 14, 26, 30), 26, new Color(.92f, .96f, 1f, .35f), new Vector2(-1.4f, .05f), 12);
    }

    static void DecorateFinal(Level L)
    {
        // Gece lobisinde yildizlar, parlayan yesil cikis tabelasi, duvar saati, yangin tupu ve gece tozlari
        PutAnim(L, "saat_ofis", 2, .7f, 18.0f, 5.5f, -2);
        var ex = PutAnim(L, "exit_tabela", 2, 1.8f, 20.6f, 6.2f, 62);   // karanligi delen yesil neon isigi
        ex.gameObject.AddComponent<SoftPulse>().Setup(.65f, 1f, 3.6f);
        L.Deco("cerceve_ayin", 6.5f, 4.1f, -2);
        L.Deco("yangin_tupu", 1.8f, 2, -2);
        L.Deco("fincan_yigin", 23.75f, 9, 2);
        PutAnim(L, "masaustu_pc", 2, .8f, 33.8f, 9, -4);

        // Cam arkasinda parildayan gece yildizlari
        float[,] stars = { { 4.5f, 12.2f }, { 11.2f, 13.6f }, { 18.8f, 11.8f }, { 25.4f, 13.9f }, { 32.6f, 12.5f }, { 37.2f, 13.4f } };
        for (int i = 0; i < stars.GetLength(0); i++)
            PutAnim(L, "yildiz_gece", 2, .9f + (i % 3) * .35f, stars[i, 0], stars[i, 1], -82);

        // Gece isiginda suzulen soluk altin tozlar
        AmbientMotes.Add(L.R, new Rect(1, 2.2f, 38, 12), 24, new Color(.85f, .92f, 1f, .36f), new Vector2(.10f, .14f), 25);
    }
}

// Hafif havuzlu 2B piksel toz / ruzgar zerrecikleri
public class AmbientMotes : MonoBehaviour
{
    Rect area;
    Vector2 drift;
    Color baseCol;
    readonly List<Transform> trs = new List<Transform>();
    readonly List<SpriteRenderer> srs = new List<SpriteRenderer>();
    readonly List<float> phase = new List<float>();
    readonly List<float> speed = new List<float>();

    public static AmbientMotes Add(Transform parent, Rect area, int count, Color color, Vector2 drift, int order)
    {
        var go = new GameObject("AmbientMotes");
        go.transform.SetParent(parent, false);
        var am = go.AddComponent<AmbientMotes>();
        am.area = area;
        am.drift = drift;
        am.baseCol = color;
        Sprite px = Art.S("px");
        var rng = new System.Random(area.width.GetHashCode() ^ count);
        for (int i = 0; i < count; i++)
        {
            var m = new GameObject("M");
            m.transform.SetParent(go.transform, false);
            float x = area.xMin + (float)rng.NextDouble() * area.width;
            float y = area.yMin + (float)rng.NextDouble() * area.height;
            m.transform.position = new Vector2(x, y);
            int sz = (i % 4 == 0) ? 2 : 1;
            m.transform.localScale = new Vector3(sz, sz, 1);
            var sr = m.AddComponent<SpriteRenderer>();
            sr.sprite = px;
            sr.color = color;
            sr.sortingOrder = order;
            am.trs.Add(m.transform);
            am.srs.Add(sr);
            am.phase.Add((float)rng.NextDouble() * 6.28f);
            am.speed.Add(.7f + (float)rng.NextDouble() * .8f);
        }
        return am;
    }

    void Update()
    {
        float dt = Time.deltaTime, t = Time.time;
        for (int i = 0; i < trs.Count; i++)
        {
            var tr = trs[i];
            if (!tr) continue;
            float sp = speed[i], ph = phase[i];
            Vector3 p = tr.position;
            p.x += (drift.x * sp + Mathf.Sin(t * .9f + ph) * .08f) * dt;
            p.y += (drift.y * sp + Mathf.Cos(t * 1.1f + ph) * .06f) * dt;
            if (p.x < area.xMin) p.x = area.xMax; else if (p.x > area.xMax) p.x = area.xMin;
            if (p.y < area.yMin) p.y = area.yMax; else if (p.y > area.yMax) p.y = area.yMin;
            tr.position = p;
            float a = baseCol.a * (.55f + .45f * Mathf.Sin(t * 1.8f + ph));
            srs[i].color = new Color(baseCol.r, baseCol.g, baseCol.b, a);
        }
    }
}

// Cam arkasinda suzulen uzak sehir kuslari
public class SkyBird : MonoBehaviour
{
    Rect bounds;
    float vx, bobAmp, bobFreq, ph;

    public static void SpawnFlock(Transform parent, Rect bounds, int count, int order)
    {
        var frames = Art.Frames("kus_uc", 2);
        var rng = new System.Random(bounds.height.GetHashCode() + count * 17);
        for (int i = 0; i < count; i++)
        {
            var sr = Art.Put("kus_uc0", new Vector2(bounds.xMin + (float)rng.NextDouble() * bounds.width,
                                                    bounds.yMin + (float)rng.NextDouble() * bounds.height), order, parent);
            sr.color = new Color(.25f, .30f, .38f, .65f);
            bool right = i % 2 == 0;
            sr.flipX = !right;
            Anim.Add(sr, frames, 3.2f + (float)rng.NextDouble() * 1.4f);
            var b = sr.gameObject.AddComponent<SkyBird>();
            b.bounds = bounds;
            b.vx = (right ? 1 : -1) * (1.2f + (float)rng.NextDouble() * 1.1f);
            b.bobAmp = .12f + (float)rng.NextDouble() * .15f;
            b.bobFreq = 1.6f + (float)rng.NextDouble() * .9f;
            b.ph = (float)rng.NextDouble() * 6.28f;
        }
    }

    void Update()
    {
        Vector3 p = transform.position;
        p.x += vx * Time.deltaTime;
        p.y += Mathf.Sin(Time.time * bobFreq + ph) * bobAmp * Time.deltaTime;
        if (vx > 0 && p.x > bounds.xMax) p.x = bounds.xMin;
        else if (vx < 0 && p.x < bounds.xMin) p.x = bounds.xMax;
        transform.position = p;
    }
}

// Sicak nefes alan isik / neon pariltisi
public class SoftPulse : MonoBehaviour
{
    SpriteRenderer sr;
    float minA = .8f, maxA = 1f, speed = 2.5f;
    public void Setup(float minA, float maxA, float speed) { this.minA = minA; this.maxA = maxA; this.speed = speed; }
    void Awake() { sr = GetComponent<SpriteRenderer>(); }
    void Update()
    {
        if (!sr) return;
        Color c = sr.color;
        c.a = Mathf.Lerp(minA, maxA, .5f + .5f * Mathf.Sin(Time.time * speed));
        sr.color = c;
    }
}

// Kahve, cay ve mikrodalga ustunde hafifce yukselip kaybolan piksel buhar
public class SteamWisp : MonoBehaviour
{
    public Vector2 origin;
    public float baseAlpha = .7f;
    SpriteRenderer sr;
    float ph;
    void Awake() { sr = GetComponent<SpriteRenderer>(); ph = Random.value * 2f; }
    void Update()
    {
        if (!sr) return;
        float k = Mathf.Repeat(Time.time * .48f + ph, 1f);
        transform.position = origin + new Vector2(Mathf.Sin((Time.time + ph) * 3f) * .06f, k * .48f);
        float a = Mathf.Sin(k * Mathf.PI) * baseAlpha;
        sr.color = new Color(1, 1, 1, a);
    }
}
