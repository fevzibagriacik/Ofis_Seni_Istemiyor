using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Ekstra jokerler (atasli dolaplardan) ve Demirbas Defteri sayaci.
// Mini Oyun Jokeri: Muhasebe, IK bandi ve Takvim'de ipucu ya da 1 hata affi. Kahve Termosu: C ile ic, 15 sn hiz + ziplama.
// Defter: buyutecle (Q) okunan 8 ana demirbas etiketi; 8/8 olunca son formda "Sirketi Ifsa Et" acilir.
public partial class Game
{
    public int joker, termos;
    public readonly HashSet<string> dolapTaken = new HashSet<string>();   // acilip odulu alinan dolaplar (gun yeniden kurulsa da)
    public const float TermosTime = 15f;

    void ResetJokers() { joker = termos = 0; dolapTaken.Clear(); }

    void SaveJokers()
    {
        PlayerPrefs.SetInt("ofis_joker", joker);
        PlayerPrefs.SetInt("ofis_termos", termos);
        PlayerPrefs.SetString("ofis_dolap", string.Join("|", dolapTaken));
    }

    void LoadJokers()
    {
        joker = PlayerPrefs.GetInt("ofis_joker", 0);
        termos = PlayerPrefs.GetInt("ofis_termos", 0);
        dolapTaken.Clear();
        foreach (var d in PlayerPrefs.GetString("ofis_dolap", "").Split('|')) if (d != "") dolapTaken.Add(d);
    }

    // Ataş harca: yeterliyse dusur ve true don.
    public bool SpendAtas(int n)
    {
        if (atasCep < n) return false;
        atasCep -= n;
        Sfx.Play("atas", .45f);
        return true;
    }

    // Mini Oyun Jokeri harca.
    public bool UseJoker()
    {
        if (joker <= 0) return false;
        joker--;
        return true;
    }

    // Kahve termosu: C tusu ya da cantadan. Kafein (hiz + havada ikinci ziplama) + biraz daha yuksek ziplama.
    public bool DrinkTermos()
    {
        if (termos <= 0 || !Player.I || Player.I.dead || level == null || locked > 0) return false;
        termos--;
        Player.I.kafeinT = Mathf.Max(Player.I.kafeinT, TermosTime);
        Player.I.termosT = TermosTime;
        Sfx.Play("cay", .5f);
        Puff.Spawn(Player.I.rb.position + Vector2.up * 1.2f, 6, level.R, new Color(1f, .85f, .6f));
        UI.I.Toast("Termos: 15 sn hız ve yüksek zıplama!", 2.4f, new Color(.62f, .36f, .18f));
        Debug.Log($"OFIS termos icildi kalan={termos}");
        return true;
    }

    void JokerTick()
    {
        if (!auto && showStats && GameInput.KeyDown(KeyCode.C) && !UI.paused && !UI.InvOpen) DrinkTermos();
    }

    // ---------- Demirbas Defteri ----------
    public static readonly string[] ExtraIds = { "et_0001", "et_0007", "et_0012", "et_sekreter" };
    public int CoreLedgerCount()
    {
        int n = 0;
        foreach (var e in Levels.Ledger) if (clues.Contains("et_" + e.no)) n++;
        return n;
    }
    public static bool IsCoreClue(string id)
    {
        foreach (var e in Levels.Ledger) if (id == "et_" + e.no) return true;
        return false;
    }
}
