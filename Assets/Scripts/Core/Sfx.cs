using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Muzik ve ses efektleri. Sesler Assets/Resources/Audio altinda (Tasarimlar/kaynak/sesler.py uretir).
public class Sfx : MonoBehaviour
{
    static Sfx I;
    AudioSource mus;
    AudioSource[] pool;
    int pi;
    string cur;
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    // Ses ayari (durdurma menusu): 0-10 adim, PlayerPrefs'te kalici. Egri: kulaga dogrusal gelsin diye us 1.5.
    public static int musicStep = 10, sfxStep = 10;
    float baseVol = .42f; bool fading;
    static float Curve(int s) => Mathf.Pow(Mathf.Clamp(s, 0, 10) / 10f, 1.5f);
    public static float MusicMul => Curve(musicStep);
    public static float SfxMul => Curve(sfxStep);

    public static void SetVolumes(int music, int sfx, bool save = true)
    {
        musicStep = Mathf.Clamp(music, 0, 10); sfxStep = Mathf.Clamp(sfx, 0, 10);
        if (I && I.mus && !I.fading) I.mus.volume = I.baseVol * MusicMul;
        if (save) { PlayerPrefs.SetInt("ofis_muzik", musicStep); PlayerPrefs.SetInt("ofis_efekt", sfxStep); PlayerPrefs.Save(); }
    }

    public static void Create()
    {
        var g = new GameObject("Ses");
        I = g.AddComponent<Sfx>();
        g.AddComponent<AudioListener>();
        I.mus = g.AddComponent<AudioSource>();
        I.mus.loop = true;
        I.pool = new AudioSource[12];
        for (int i = 0; i < I.pool.Length; i++) I.pool[i] = g.AddComponent<AudioSource>();
        musicStep = Mathf.Clamp(PlayerPrefs.GetInt("ofis_muzik", 10), 0, 10);
        sfxStep = Mathf.Clamp(PlayerPrefs.GetInt("ofis_efekt", 10), 0, 10);
    }

    AudioClip Clip(string n)
    {
        if (!clips.TryGetValue(n, out var c))
        {
            c = Resources.Load<AudioClip>("Audio/" + n);
            if (c == null) Debug.LogWarning("Ses yok: " + n);
            clips[n] = c;
        }
        return c;
    }

    public static void Play(string n, float vol = 1f, float pitchVar = 0f)
    {
        if (!I) return;
        var c = I.Clip(n);
        if (!c || sfxStep <= 0) return;
        var s = I.pool[I.pi++ % I.pool.Length];
        s.pitch = 1f + Random.Range(-pitchVar, pitchVar);
        s.PlayOneShot(c, vol * SfxMul);
    }

    public static string Current => I ? I.cur ?? "" : "";

    public static void Music(string n, float vol = .42f)
    {
        if (!I || I.cur == n) return;
        I.cur = n;
        I.baseVol = vol;
        Debug.Log("OFIS muzik " + (string.IsNullOrEmpty(n) ? "-" : n));
        I.StopAllCoroutines();
        I.StartCoroutine(I.Swap(n, vol));
    }

    IEnumerator Swap(string n, float vol)
    {
        fading = true;
        float v0 = mus.volume;
        for (float t = 0; t < .5f && mus.isPlaying; t += Time.unscaledDeltaTime) { mus.volume = Mathf.Lerp(v0, 0, t / .5f); yield return null; }
        mus.Stop();
        if (string.IsNullOrEmpty(n)) { fading = false; yield break; }
        mus.clip = Clip(n);
        mus.volume = 0; mus.Play();
        for (float t = 0; t < .6f; t += Time.unscaledDeltaTime) { mus.volume = Mathf.Lerp(0, vol * MusicMul, t / .6f); yield return null; }
        mus.volume = vol * MusicMul;
        fading = false;
    }
}
