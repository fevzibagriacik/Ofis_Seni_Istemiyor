using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// IK Damga Bandi: insan ozelligini reddet (A), demirbas ozelligini onayla (D). Joker dogru yonu parlatir.

public partial class UI
{
    // =====================================================================================
    // ---------- IK: kisilik envanteri. Aranan profili cevaplardan cikar (her denemede sorular degisir) ----------
    static readonly string[] EnvHint = {
        "Aranan profil: ███████ ████████",
        "Aranan profil: Sessiz. Sabit. Dört ayaklı.",
        "Aranan profil: Ofis s█nd█ly█s█.",
    };

    // ---------- IK: DAMGA BANDI (Insan mi, Demirbas mi?) — coktan secmeli yerine surprizli konveyor refleks oyunu! ----------
    // Banttan ikon kartlari akar: Insan ozelligini KIRMIZI (A) ile reddet, sabit ofis/demirbas ozelligini YESIL (D) ile onayla.
    // Her onayda Deniz'in portresi biraz daha ofis sandalyesine donusur!
    static readonly (string spr, string label, bool want)[] BeltCards = {
        ("sandalye",    "4 AYAK",  true),
        ("cay_bardak",  "MOLA",    false),
        ("dolap",       "SABİT",   true),
        ("deniz_happy", "TATİL",   false),
        ("saat_ofis0",  "MESAİ",   true),
        ("mazeret",     "İTİRAZ",  false),
        ("kahve",       "SESSİZ",  true),
        ("koli_ikon",   "İZİN",    false),
    };

    static void Shuffle(List<int> a)
    {
        for (int i = a.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (a[i], a[j]) = (a[j], a[i]); }
    }

    public IEnumerator Envanter(int tries, Action<int> done)   // 1 gecti, 0 kaldi, -1 birakti
    {
        var pr = Mini("KİŞİLİK ENVANTERİ", "A / Sol: RET    D / Sağ: UYGUN    Esc: bırak", new Color(.42f, .24f, .56f), new Vector2(940, 620), out var bg);
        var p = pr.transform;

        // Konveyor bandi
        Blk(p, new Color(.14f, .15f, .24f, .92f), new Vector2(-110, 42), new Vector2(610, 190), Mid);
        Blk(p, new Color(.22f, .24f, .36f), new Vector2(-110, -40), new Vector2(600, 18), Mid);
        var beltMarks = new Image[8];
        for (int i = 0; i < 8; i++) beltMarks[i] = Blk(p, new Color(.38f, .42f, .58f), new Vector2(-370 + i * 76, -40), new Vector2(22, 10), Mid);

        // Sagda surpriz profil karti: Deniz -> Sandalye donusumu!
        var profBg = Panel(p, new Color(.10f, .11f, .20f, .92f));
        Place(profBg.gameObject, Mid, Mid, new Vector2(315, 42), new Vector2(210, 250));
        Lbl(profBg.transform, "PROFİLİN", 20, Yellow, new Vector2(0, 96), new Vector2(180, 28));
        var profDeniz = Spr(profBg.transform, "por_deniz", new Vector2(0, 8), new Vector2(118, 118));
        var profChair = Spr(profBg.transform, "sandalye_deniz", new Vector2(0, 8), new Vector2(106, 122));
        profChair.color = new Color(1, 1, 1, 0);
        var profPct = Lbl(profBg.transform, "%0", 28, WGrn, new Vector2(0, -88), new Vector2(180, 36), TextAnchor.MiddleCenter, true);

        // Damga butonlari
        var btnRet = Btn(p, "A · RET", Red, new Vector2(-265, -148), new Vector2(270, 68), 24);
        var btnOk  = Btn(p, "D · UYGUN", Green, new Vector2(45, -148), new Vector2(270, 68), 24);
        // gorev 017: Mini Oyun Jokeri -> o kartin dogru damgasini parlatir (kart basina 1 joker)
        var btnJoker = Btn(p, "", new Color(.62f, .48f, .12f), new Vector2(315, -148), new Vector2(200, 68), 20);
        var jokerTx = btnJoker.GetComponentInChildren<Text>();
        void JokerLabel() { jokerTx.text = $"JOKER (H) ×{Game.I.joker}"; btnJoker.gameObject.SetActive(Game.I.joker > 0); }
        JokerLabel();
        var msg = Lbl(p, tries > 0 ? "İK: Biraz daha sabit düşün. Kıpırdamayan..." : "Kart banttan düşmeden damgala!", 22, Yellow, new Vector2(-110, 184), new Vector2(640, 34), TextAnchor.MiddleCenter, true);
        var bar = Blk(p, new Color(.15f, .16f, .24f), new Vector2(0, -230), new Vector2(660, 22), Mid);
        var fill = Blk(p, WGrn, new Vector2(-330, -230), new Vector2(0, 22), new Vector2(0, .5f));

        // 8 karttan dengeli deste: 3 sabit + 3 insan, her denemede yeniden secilir
        var deck = new List<int>();
        foreach (bool want in new[] { true, false })
        {
            var same = new List<int>();
            for (int i = 0; i < BeltCards.Length; i++) if (BeltCards[i].want == want) same.Add(i);
            Shuffle(same);
            deck.AddRange(same.GetRange(0, 3));
        }
        Shuffle(deck);

        int score = 0, res = -2;
        float beltT = 0;
        yield return Release();

        for (int k = 0; k < deck.Count && res == -2; k++)
        {
            var cardData = BeltCards[deck[k]];
            var card = Panel(p, Paper);
            var cardR = Place(card.gameObject, Mid, Mid, new Vector2(-360, 52), new Vector2(150, 168));
            Spr(card.transform, cardData.spr, new Vector2(0, 16), new Vector2(88, 92));
            var cLbl = Txt(card.transform, cardData.label, 22, Ink, TextAnchor.LowerCenter);
            Stretch(cLbl.rectTransform, 6, 10, 6, 0);

            int stamp = -1;   // 0 = RET (false), 1 = UYGUN (true)
            float t = 0, dur = 3.2f;
            bool hinted = false;
            while (t < dur && stamp < 0)
            {
                float dt = Time.unscaledDeltaTime; t += dt; beltT += dt;
                if (QuitKey()) { res = -1; break; }
                for (int i = 0; i < 8; i++)
                    beltMarks[i].rectTransform.anchoredPosition = new Vector2(-385 + Mathf.Repeat(i * 76 + beltT * 140, 608), -40);
                cardR.anchoredPosition = new Vector2(Mathf.Lerp(-340, 120, t / dur), 52 + Mathf.Sin(t * 10f) * 3f);

                if (Game.auto)
                {
                    if (t > .45f)
                    {
                        bool rightVal = cardData.want;
                        bool wantWrong = autoFail || (tries == 0 && k < 3);
                        stamp = (wantWrong ? !rightVal : rightVal) ? 1 : 0;
                    }
                }
                else
                {
                    if (GameInput.KeyDown(KeyCode.A) || GameInput.KeyDown(KeyCode.LeftArrow) || (GameInput.MouseDown(0) && Over(btnRet.rectTransform))) stamp = 0;
                    if (GameInput.KeyDown(KeyCode.D) || GameInput.KeyDown(KeyCode.RightArrow) || (GameInput.MouseDown(0) && Over(btnOk.rectTransform))) stamp = 1;
                    if (!hinted && (GameInput.KeyDown(KeyCode.H) || (GameInput.MouseDown(0) && btnJoker.gameObject.activeSelf && Over(btnJoker.rectTransform))) && Game.I.UseJoker())
                    {
                        hinted = true; Sfx.Play("ding", .4f); JokerLabel();
                        msg.text = "Torpil: doğru damga parlıyor!";
                        Debug.Log("OFIS envanter joker kullanildi");
                    }
                }
                // joker: dogru damga sari yanip soner
                var glow = cardData.want ? btnOk : btnRet;
                glow.color = hinted && Mathf.Repeat(t, .3f) < .18f ? Yellow : (cardData.want ? Green : Red);
                btnRet.transform.localScale = Vector3.one * (Over(btnRet.rectTransform) ? 1.05f : 1f);
                btnOk.transform.localScale  = Vector3.one * (Over(btnOk.rectTransform)  ? 1.05f : 1f);
                yield return null;
            }
            btnOk.color = Green; btnRet.color = Red;
            if (res != -2) { Destroy(card.gameObject); break; }

            bool correct = stamp >= 0 && ((stamp == 1) == cardData.want);
            if (correct)
            {
                score++;
                Sfx.Play("damga", .5f);
                UiBurst(p, cardR.anchoredPosition, stamp == 1 ? Green : Yellow, 9, "ui_yildiz", 180f, 16f);
                UiFloatText(p, cardR.anchoredPosition + new Vector2(0, 60), stamp == 1 ? "UYGUN!" : "RET!", stamp == 1 ? Green : Yellow, 24);
                msg.text = stamp == 1 ? "İK: Harika! Tam kurumsal." : "İK: Aferin, insanlık reddedildi.";
            }
            else
            {
                Sfx.Play("hata", .45f);
                UiShake(cardR, 10f, .2f);
                msg.text = stamp < 0 ? "Kaçtı!" : "İK: Çok fazla insan gibisin!";
            }
            // Deniz'in portresi ilerledikce sandalyeye donusur!
            float morph = Mathf.Clamp01(score / 5f);
            profDeniz.color = new Color(1, 1, 1, 1f - morph * .85f);
            profChair.color = new Color(1, 1, 1, morph);
            profPct.text = $"%{Mathf.RoundToInt(morph * 98)}";
            UiSquash(profBg.transform, 1.08f, .94f, .16f);
            fill.rectTransform.sizeDelta = new Vector2(660 * (k + 1) / (float)deck.Count, 22);
            yield return WaitR(.3f);
            Destroy(card.gameObject);
        }

        if (res == -2)
        {
            int pct = score >= 4 ? 98 : Mathf.Max(5, score * 18);
            bool pass = score >= 4;
            btnRet.gameObject.SetActive(false); btnOk.gameObject.SetActive(false);
            var resCard = Panel(p, new Color(.08f, .09f, .18f, .94f));
            Place(resCard.gameObject, Mid, Mid, new Vector2(-110, 42), new Vector2(590, 230));
            var qT = Lbl(resCard.transform, $"Uyum: %{pct}", 42, pass ? new Color(.6f, 1f, .7f) : new Color(1f, .6f, .55f), new Vector2(0, 48), new Vector2(540, 56), TextAnchor.MiddleCenter, true);
            var hint = Lbl(resCard.transform, pass ? "Aranan profil: OFİS SANDALYESİ.\nTebrikler." : EnvHint[Mathf.Clamp(tries, 0, EnvHint.Length - 1)], 26, Yellow, new Vector2(0, -44), new Vector2(540, 110), TextAnchor.MiddleCenter, true);
            fill.color = pass ? WGrn : WRed;
            fill.rectTransform.sizeDelta = new Vector2(660 * pct / 100f, 22);
            Sfx.Play(pass ? "dogru" : "hata", .5f);
            StartCoroutine(Pop(resCard.transform));
            if (pass) { UiBurst(p, new Vector2(0, 80), Yellow, 12, "ui_yildiz", 210f, 18f); UiRipple(p, new Vector2(0, 80), Green, 40, 260, .42f); }
            else UiShake(pr, 9f, .24f);
            if (Game.auto) Game.I.Shot(pass ? "mini_envanter_gecti" : "mini_envanter_kaldi");
            yield return WaitR(pass ? 2.0f : 1.6f);
            if (!Game.auto) { float w = 0; while (!(w > .3f && Adv())) { w += Time.unscaledDeltaTime; yield return null; } }
            res = pass ? 1 : 0;
            Debug.Log($"OFIS envanter skor={score}/6 sonuc={res}");
        }
        Destroy(bg);
        done(res);
    }
}
