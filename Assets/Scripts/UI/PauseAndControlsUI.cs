using UnityEngine;
using UnityEngine.UI;

// Durdurma menusu (Esc ya da P): oyun zamani durur (Time.timeScale = 0), muzik ve efekt sesi ayarlanir (kalici).
// Yalniz serbest dolasirken acilir: mini oyunda Esc = vazgec, diyaloglar ve kartlar zaten tus bekler.
// Kontroller paneli (yalniz klavye) hem buradan hem giris ekranindan acilir. Alt-tab'da oyun kendiliginden durur.
public partial class UI
{
    public static bool paused;
    static int pauseFreeFrame = -1;
    // kapatan tus (Space/E) ayni karede karaktere gecmesin
    public static bool PauseBlock => paused || Time.frameCount <= pauseFreeFrame;

    GameObject pauseGo;
    Image[] pRowBg, pMinus, pPlus;
    Text[] pRowT;
    Image[][] pSeg;
    int pSel;
    bool pQuitAsk, pLevelAsk;
    Vector2 pMouse;

    void BuildPause()
    {
        var dim = Box(root, new Color(0, 0, 0, .62f));
        Stretch(dim.rectTransform);
        pauseGo = dim.gameObject;
        var pan = Panel(dim.transform, Navy);
        Place(pan.gameObject, Mid, Mid, new Vector2(0, 10), new Vector2(600, 650));
        var title = Txt(pan.transform, "DURAKLATILDI", 44, Yellow, TextAnchor.UpperCenter, true);
        Stretch(title.rectTransform, 20, 0, 20, 24);
        string[] names = { "Devam", "Müzik", "Efekt", "Kontroller", "Son kontrol noktası", "Bölümü baştan başla", "Oyundan çık" };
        pRowBg = new Image[PRows]; pRowT = new Text[PRows]; pSeg = new Image[PRows][]; pMinus = new Image[PRows]; pPlus = new Image[PRows];
        for (int i = 0; i < PRows; i++)
        {
            float y = 196 - i * 62;
            var row = Panel(pan.transform, new Color(.16f, .18f, .32f));
            Place(row.gameObject, Mid, Mid, new Vector2(0, y), new Vector2(520, 54));
            pRowBg[i] = row;
            bool vol = i == 1 || i == 2;
            var tt = Txt(row.transform, names[i], 28, Color.white, vol ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, true);
            Stretch(tt.rectTransform, 24, 0, 24, 0);
            pRowT[i] = tt;
            if (!vol) continue;
            pMinus[i] = Btn(row.transform, "-", new Color(.30f, .33f, .5f), new Vector2(-70, 0), new Vector2(44, 44), 30);
            pPlus[i] = Btn(row.transform, "+", new Color(.30f, .33f, .5f), new Vector2(220, 0), new Vector2(44, 44), 30);
            pSeg[i] = new Image[10];
            for (int k = 0; k < 10; k++) pSeg[i][k] = Blk(row.transform, Green, new Vector2(-30 + k * 22, 0), new Vector2(16, 30), Mid);
        }
        var ph = Txt(pan.transform, "W/S seç   A/D ayarla   Space onay   Esc devam", 19, new Color(1, 1, 1, .7f), TextAnchor.LowerCenter, true);
        Stretch(ph.rectTransform, 20, 16, 20, 0);
        pauseGo.SetActive(false);
    }

    void PauseRefresh()
    {
        for (int i = 0; i < PRows; i++)
        {
            pRowBg[i].color = i == pSel ? new Color(.30f, .36f, .62f) : new Color(.16f, .18f, .32f);
            pRowT[i].color = i == pSel ? Yellow : Color.white;
        }
        pRowT[PQuit].text = pQuitAsk ? "Emin misin? Tekrar bas" : "Oyundan çık";
        pRowT[PLevel].text = pLevelAsk ? "Emin misin? Tekrar bas" : "Bölümü baştan başla";
        for (int i = 1; i <= 2; i++)
        {
            int st = i == 1 ? Sfx.musicStep : Sfx.sfxStep;
            for (int k = 0; k < 10; k++) pSeg[i][k].color = k < st ? Green : new Color(.25f, .27f, .38f);
        }
    }

    const int PRows = 7, PCtrl = 3, PRestart = 4, PLevel = 5, PQuit = 6;

    bool CanPause()
    {
        var g = Game.I;
        return !Game.auto && g != null && g.level != null && g.showStats && g.locked == 0 && !g.level.done
            && Player.I && !Player.I.dead && !card.activeSelf && !dlg.activeSelf;
    }

    public void SetPause(bool on)
    {
        if (paused == on) return;
        paused = on;
        if (!pauseGo) BuildPause();
        pauseGo.SetActive(on);
        if (on)
        {
            pauseGo.transform.SetAsLastSibling();
            pSel = 0; pQuitAsk = pLevelAsk = false; pMouse = GameInput.MousePos();
            PauseRefresh();
            StartCoroutine(Pop(pauseGo.transform.GetChild(0)));
        }
        else pauseFreeFrame = Time.frameCount + 1;
        GameStateManager.SetState(on ? GameState.Paused : GameState.Playing);
        Time.timeScale = on ? 0 : 1;
        Sfx.Play("sec", .35f);
        Debug.Log("OFIS durdur " + (on ? "acik" : "kapali"));
    }

    public void PauseAdjust(int row, int d)
    {
        if (row == 1) Sfx.SetVolumes(Sfx.musicStep + d, Sfx.sfxStep);
        else if (row == 2) Sfx.SetVolumes(Sfx.musicStep, Sfx.sfxStep + d);
        else return;
        Sfx.Play("blip", .5f);
        if (pauseGo) PauseRefresh();
    }

    public void PauseRun(int row) => PauseActivate(row);   // otomatik test icin
    void PauseActivate(int row)
    {
        if (row == 0) SetPause(false);
        else if (row == PCtrl) { Sfx.Play("sec", .4f); ShowControls(true); }
        else if (row == PRestart)
        {
            SetPause(false);
            if (Player.I && Game.I) { Player.I.Respawn(Game.I.checkpoint); Toast("Son kontrol noktasından devam edildi.", 2.2f, Blue); }
        }
        else if (row == PLevel)
        {
            // cift onay: yanlislikla bolum basina donulmesin
            if (!pLevelAsk) { pLevelAsk = true; Sfx.Play("bildirim", .4f); PauseRefresh(); return; }
            SetPause(false);
            if (Game.I) { Game.I.RestartLevelFromStart(); Toast("Bölüm başından yeniden başlandı.", 2.2f, Yellow); }
        }
        else if (row == PQuit)
        {
            if (!pQuitAsk) { pQuitAsk = true; Sfx.Play("bildirim", .4f); PauseRefresh(); }
            else { Debug.Log("OFIS cikis"); Application.Quit(); }
        }
    }

    void PauseTick()
    {
        if (ControlsOpen) { ControlsTick(); return; }
        bool key = GameInput.PausePressed();
        if (!paused)
        {
            if (key && CanPause()) SetPause(true);
            return;
        }
        if (key) { SetPause(false); return; }
        int prev = pSel;
        if (GameInput.KeyDown(KeyCode.W) || GameInput.KeyDown(KeyCode.UpArrow)) pSel = (pSel + PRows - 1) % PRows;
        if (GameInput.KeyDown(KeyCode.S) || GameInput.KeyDown(KeyCode.DownArrow)) pSel = (pSel + 1) % PRows;
        if (GameInput.KeyDown(KeyCode.A) || GameInput.KeyDown(KeyCode.LeftArrow)) PauseAdjust(pSel, -1);
        if (GameInput.KeyDown(KeyCode.D) || GameInput.KeyDown(KeyCode.RightArrow)) PauseAdjust(pSel, 1);
        // fare: uzerine gelinen satir secilir; - / + ya da cubuga tikla
        bool moved = (GameInput.MousePos() - pMouse).sqrMagnitude > 1;
        pMouse = GameInput.MousePos();
        if (moved) for (int i = 0; i < PRows; i++) if (Over(pRowBg[i].rectTransform)) pSel = i;
        if (GameInput.MouseDown(0))
        {
            for (int i = 1; i <= 2; i++)
            {
                if (Over(pMinus[i].rectTransform, 4)) { pSel = i; PauseAdjust(i, -1); }
                else if (Over(pPlus[i].rectTransform, 4)) { pSel = i; PauseAdjust(i, 1); }
                else
                    for (int k = 0; k < 10; k++)
                        if (Over(pSeg[i][k].rectTransform, 3)) { pSel = i; PauseAdjust(i, k + 1 - (i == 1 ? Sfx.musicStep : Sfx.sfxStep)); }
            }
            foreach (int i in new[] { 0, PCtrl, PRestart, PLevel, PQuit })
                if (Over(pRowBg[i].rectTransform)) { pSel = i; PauseActivate(i); return; }
        }
        if (GameInput.SubmitPressed())
        {
            PauseActivate(pSel);
            if (!paused) return;
        }
        if (pSel != prev) { if (pSel != PQuit) pQuitAsk = false; if (pSel != PLevel) pLevelAsk = false; Sfx.Play("blip", .25f); PauseRefresh(); }
    }

    // ---------- kontroller paneli: yalniz klavye tuslari, sade tablo ----------
    static readonly string[,] CtrlRows = {
        { "A / D  ya da  ← / →", "Yürü" },
        { "Space  ya da  W", "Zıpla   (S + Space: ince kattan aşağı in)" },
        { "E", "Etkileşim (konuş, kullan, dolap aç)" },
        { "F", "Mazeret fırlat (düşman, kamera, drone)" },
        { "Q", "Büyüteç aç / kapat (demirbaşları incele)" },
        { "C", "Kahve termosu iç (çantada varsa)" },
        { "Tab", "Çanta ve Demirbaş Defteri" },
        { "Esc", "Durdur / Menü" },
    };
    GameObject ctrlGo; Image ctrlClose; int ctrlOpenFrame;
    public bool ControlsOpen => ctrlGo && ctrlGo.activeSelf;

    public void ShowControls(bool on)
    {
        if (!ctrlGo)
        {
            var dim = Box(root, new Color(0, 0, 0, .55f));
            Stretch(dim.rectTransform);
            ctrlGo = dim.gameObject;
            var pan = Panel(dim.transform, Navy);
            Place(pan.gameObject, Mid, Mid, new Vector2(0, 0), new Vector2(820, 620));
            var title = Txt(pan.transform, "KONTROLLER", 42, Yellow, TextAnchor.UpperCenter, true);
            Stretch(title.rectTransform, 20, 0, 20, 22);
            int n = CtrlRows.GetLength(0);
            for (int i = 0; i < n; i++)
            {
                float y = 190 - i * 54;
                var key = Panel(pan.transform, new Color(.22f, .25f, .42f));
                Place(key.gameObject, Mid, Mid, new Vector2(-230, y), new Vector2(290, 44));
                Stretch(Txt(key.transform, CtrlRows[i, 0], 24, Color.white, TextAnchor.MiddleCenter, true).rectTransform, 6, 0, 6, 0);
                var what = Txt(pan.transform, CtrlRows[i, 1], 23, new Color(.92f, .94f, 1f), TextAnchor.MiddleLeft);
                Place(what.gameObject, Mid, Mid, new Vector2(165, y), new Vector2(470, 44));
                what.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            ctrlClose = Btn(pan.transform, "Kapat", new Color(.45f, .47f, .56f), new Vector2(0, -262), new Vector2(200, 52), 24);
        }
        ctrlGo.SetActive(on);
        if (on) { ctrlGo.transform.SetAsLastSibling(); ctrlOpenFrame = Time.frameCount; StartCoroutine(Pop(ctrlGo.transform.GetChild(0))); }
        else Sfx.Play("blip", .3f);
    }

    // Esc / Space / Enter / E ya da Kapat ile kapanir. Acan tus ayni karede kapatmasin.
    void ControlsTick()
    {
        if (!ControlsOpen || Time.frameCount <= ctrlOpenFrame) return;
        if (GameInput.KeyDown(KeyCode.Escape) || GameInput.KeyDown(KeyCode.Space) || GameInput.KeyDown(KeyCode.Return) || GameInput.KeyDown(KeyCode.KeypadEnter)
            || GameInput.KeyDown(KeyCode.E) || GameInput.CancelPressed() || (GameInput.MouseDown(0) && Over(ctrlClose.rectTransform)))
        {
            ShowControls(false);
            pMouse = GameInput.MousePos();
        }
    }

    void OnApplicationFocus(bool focus)
    {
        if (!focus && !paused && CanPause()) SetPause(true);
    }
}
