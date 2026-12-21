using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// v8 "Demirbas" durumu. Hikaye: ofisteki isimli esyalar (Sadik, bitkiler, cop kutusu, kahve makinesi...) bir zamanlar
// calisandi; kadroya gecince demirbas oldular. Ipuclari buyutecle okunan etiketlerde, dolaplarda, arsivde.
// Son gece (sayim) hepsi birlesir; Kadroya Gecis Formu aslinda demirbas kayit formudur.
public partial class Game
{
    public bool buyutec, bardak, muhFed, dolmaYarim, muratFed, defterSayfa, defter, atasTip;
    public int atasCep, ikTries;
    public readonly HashSet<string> clues = new HashSet<string>();

    void ResetV8()
    {
        buyutec = bardak = muhFed = dolmaYarim = muratFed = defterSayfa = defter = atasTip = false;
        atasCep = 0; ikTries = 0;
        clues.Clear();
        ResetJokers();
    }

    void SaveV8()
    {
        PlayerPrefs.SetInt("ofis_buyutec", buyutec ? 1 : 0);
        PlayerPrefs.SetInt("ofis_dolma", dolmaYarim ? 1 : 0);
        PlayerPrefs.SetInt("ofis_atascep", atasCep);
        PlayerPrefs.SetInt("ofis_murat", muratFed ? 1 : 0);
        PlayerPrefs.SetInt("ofis_sayfa", defterSayfa ? 1 : 0);
        PlayerPrefs.SetString("ofis_ipucu", string.Join(",", clues));
        SaveJokers();
    }

    void LoadV8()
    {
        buyutec = true;   // Gun 1 bitmeden gun 2'ye gecilmez; buyutec Muhasebe'den zorunlu gelir
        dolmaYarim = PlayerPrefs.GetInt("ofis_dolma", 0) == 1;
        atasCep = PlayerPrefs.GetInt("ofis_atascep", 0);
        muratFed = PlayerPrefs.GetInt("ofis_murat", 0) == 1;
        defterSayfa = PlayerPrefs.GetInt("ofis_sayfa", 0) == 1;
        clues.Clear();
        foreach (var c in PlayerPrefs.GetString("ofis_ipucu", "").Split(',')) if (c != "") clues.Add(c);
        LoadJokers();
    }

    // Ataş alindi: harcanabilir cep + ilk seferde ne ise yaradigi
    public void GotAtas()
    {
        atasCep++;
        if (!atasTip)
        {
            atasTip = true;
            UI.I.Toast("Ataş: kilit, reset deliği, sıkışan tel... Ofiste her şey ataşla çözülür.", 3.4f, new Color(.30f, .40f, .55f));
        }
    }

    public int ClueCount(string prefix)
    {
        int n = 0;
        foreach (var c in clues) if (c.StartsWith(prefix)) n++;
        return n;
    }
}
