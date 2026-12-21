using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Imza formunun degisen soru havuzu (5 tur). Turu, yanlis cevabin dunyadaki sonucunu belirler.

public partial class UI
{
    // ---------- imza talep formu: iki degisen soru satiri ----------
    // Sorular her formda havuzdan secilir, formda herhangi bir yanlis olunca ikisi de degisir. Turu (slot) yanlis cevabin sonucunu belirler:
    // 0 kisiler -> kapi carpar, 1 sayilar -> kafein testi, 2 adlar -> masraf kesintisi, 3 bilmece -> Madde 7.3, 4 oruntu -> toplanti.
    // Cevaplarin cogu zorunlu yolda ogrenilir (Muhasebe, Kidemli, kupa, Ekip Lideri, turnike, annem).
    public class FQv { public string q, shout; public string[] o; public Func<int> right; }
    static int KahveR() => Mathf.Clamp(Game.I.kahve, 0, 2);
    public static readonly FQv[][] Pool = {
        new[] {
            new FQv { q = "Ekip Lideri'nin adı", o = new[] { "Bora", "Burcu", "Bülent", "Berk" }, right = () => 1, shout = "Adım BURCU! Kupamda yazıyor!" },
            new FQv { q = "Kıdemli kaç yıldır stajyer?", o = new[] { "1", "3", "5", "Kadrolu" }, right = () => 1, shout = "ÜÇ yıl! Kıdemli'yi tanımıyor musun?" },
            new FQv { q = "Resepsiyonist kaç yıldır o masada?", o = new[] { "3", "9", "12", "Yeni" }, right = () => 1, shout = "DOKUZ yıl! Çayı götürdün, dinlemedin mi?" },
            new FQv { q = "Sadık nedir?", o = new[] { "Stajyer", "Sandalye", "Kedi", "Yazıcı" }, right = () => 1, shout = "Sadık bir SANDALYE! ...Şimdilik." },
            new FQv { q = "Muhasebe hangi fişi onaylar?", o = new[] { "Ofis gideri", "Yönetici yemeği", "Golf sahası", "Hepsini" }, right = () => 0, shout = "OFİS GİDERİNİ! Fişleri sen ayıkladın!" },
            new FQv { q = "Resepsiyonist telefonda kiminle?", o = new[] { "Annesi", "Genel Müdür", "Müşteri", "Kimse" }, right = () => 0, shout = "ANNESİYLE! Dokuz yıldır aynı telefon!" },
        },
        new[] {
            new FQv { q = "Bugün kaç kahve içtin?", o = new[] { "0", "1", "2+" }, right = KahveR },
            new FQv { q = "Merdivenin bakımı ne zaman biter?", o = new[] { "Yarın", "3 iş günü", "Bitti" }, right = () => 1 },
            new FQv { q = "Annem kaç dolma koymuş?", o = new[] { "12", "40", "Saymadım" }, right = () => 1 },
            new FQv { q = "Turnike sana ne dedi?", o = new[] { "Hoş geldin", "Bip", "Geç" }, right = () => 1 },
            new FQv { q = "Stajyer kartı ne kadar geçerli?", o = new[] { "1 gün", "3 iş günü", "Süresiz" }, right = () => 1 },
            new FQv { q = "Bu formda kaç satır var?", o = new[] { "4", "6", "Sayamadım" }, right = () => 1 },
        },
        new[] {
            new FQv { q = "Muhasebe'nin kedisinin adı", o = new[] { "Excel", "Pamuk", "Word" }, right = () => 0, shout = "KEDİMİN ADINI BİLMİYOR MUSUN?!" },
            new FQv { q = "Kıdemli'nin sandalyesinin adı", o = new[] { "Rıza", "Sadık", "Berk" }, right = () => 1, shout = "SADIK'I UNUTTUN MU?! Kıdemli ağlıyor." },
            new FQv { q = "Yazıcı Ekip Lideri'ne...", o = new[] { "Âşık", "Borçlu", "Küs" }, right = () => 2, shout = "Yazıcı KÜS! Bunu herkes bilir!" },
            new FQv { q = "Otomatın huyu", o = new[] { "Çikolatayı tutar", "Para üstü verir", "Şarkı söyler" }, right = () => 0, shout = "ÇİKOLATAYI TUTAR! Sallamadın mı?" },
            new FQv { q = "Yazıcının toner durumu", o = new[] { "%3", "%50", "Dolu" }, right = () => 0, shout = "YÜZDE ÜÇ! Sabrı da sıfır!" },
        },
        new[] {
            new FQv { q = "Bilmece: Okunmadan imzalanır, imzalanınca unutulur.", o = new[] { "Sözleşme", "Kartpostal", "Menü" }, right = () => 0 },
            new FQv { q = "Bilmece: Ayağı var, yürümez. Tekerleği var, kaçar.", o = new[] { "Sandalye", "Masa", "Stajyer" }, right = () => 0 },
            new FQv { q = "Bilmece: Bir saat sürer, bir cümleyle anlatılır.", o = new[] { "Toplantı", "Film", "Mail" }, right = () => 0 },
            new FQv { q = "Bilmece: Herkes yanıtlar, kimse okumaz.", o = new[] { "Tümünü yanıtla", "Anket", "Dilekçe" }, right = () => 0 },
            new FQv { q = "Bilmece: Kâğıttandır, her şeyi kurtarır, F ile fırlatılır.", o = new[] { "Mazeret", "Uçak", "Fatura" }, right = () => 0 },
            new FQv { q = "Bilmece: Her gün gelir, hiç okunmaz, hep \"ACİL\" yazar.", o = new[] { "Mail", "Maaş", "Zam" }, right = () => 0 },
        },
        new[] {
            new FQv { q = "Örüntü:\n09:00 · 09:30 · 10:30 · 12:00 · ?", o = new[] { "13:00", "13:30", "14:00", "Bitmez" }, right = () => 2 },
            new FQv { q = "Örüntü:\nPzt · Çrş · Cum · ?", o = new[] { "Cmt", "Paz", "Pzt", "İzin" }, right = () => 1 },
            new FQv { q = "Örüntü (Tümünü yanıtla):\n1 · 2 · 4 · 8 · ?", o = new[] { "10", "12", "16", "Herkes" }, right = () => 2 },
            new FQv { q = "Örüntü (mesai bitişi):\n17:00 · 18:00 · 19:00 · ?", o = new[] { "18:00", "20:00", "Eve gitmek", "Hafta sonu" }, right = () => 1 },
            new FQv { q = "Örüntü (cevap süresi):\nYarın · Haftaya · 3 iş günü · ?", o = new[] { "Bugün", "1 ay", "Hiç", "Yarın" }, right = () => 2 },
        },
    };
    static readonly int[] lastSlots = { -1, -1 };   // yeni oyunda ve yeni denemede bir onceki turler tekrar gelmez
    // Gorev 019: iki soru. Turleri birbirinden farkli; yenilenince bir onceki iki turden de farkli (5 turden 3'u bos).
    public static void FormRoll(FormState fs)
    {
        if (fs.qSlot[0] >= 0 && !fs.qChange) return;
        var prev = new[] { fs.qSlot[0] >= 0 ? fs.qSlot[0] : lastSlots[0], fs.qSlot[1] >= 0 ? fs.qSlot[1] : lastSlots[1] };
        var free = new List<int>();
        for (int i = 0; i < Pool.Length; i++) if (Array.IndexOf(prev, i) < 0) free.Add(i);
        for (int q = 0; q < 2; q++)
        {
            int k = UnityEngine.Random.Range(0, free.Count);
            fs.qSlot[q] = free[k]; free.RemoveAt(k);
            lastSlots[q] = fs.qSlot[q];
            fs.qNo[q] = UnityEngine.Random.Range(0, Pool[fs.qSlot[q]].Length);
            fs.pick[q] = -1;
            int n = Pool[fs.qSlot[q]][fs.qNo[q]].o.Length;
            fs.order[q] = new int[n];
            for (int i = 0; i < n; i++) fs.order[q][i] = i;
            if (fs.qSlot[q] == 2 || fs.qSlot[q] == 3)   // sozcuklu cevaplarin yeri de degisir
                for (int i = n - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (fs.order[q][i], fs.order[q][j]) = (fs.order[q][j], fs.order[q][i]); }
        }
        fs.qChange = false;
        Debug.Log($"OFIS form sorulari: rev={fs.rev} #1 tur={fs.qSlot[0]} no={fs.qNo[0]} | #2 tur={fs.qSlot[1]} no={fs.qNo[1]}");
    }
    public static FQv FormQ(FormState fs, int q) => Pool[fs.qSlot[q]][fs.qNo[q]];
}
