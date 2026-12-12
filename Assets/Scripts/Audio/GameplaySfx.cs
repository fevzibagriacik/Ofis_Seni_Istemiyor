using OfisChibi.Core;
using OfisChibi.Gameplay;
using UnityEngine;

namespace OfisChibi.Audio
{
    // Listens to gameplay events and plays the matching sound. Gameplay scripts know nothing about audio.
    public class GameplaySfx : MonoBehaviour
    {
        [SerializeField] PlayerInventory inventory;
        [SerializeField] CaffeineDash dash;
        [SerializeField] ExcuseThrower thrower;
        [SerializeField] SuspicionMeter meter;
        [SerializeField] MusicPlayer music;

        [Header("Clips")]
        [SerializeField] AudioClip caffeine;
        [SerializeField] AudioClip excuse;
        [SerializeField] AudioClip form;
        [SerializeField] AudioClip dashClip;
        [SerializeField] AudioClip throwClip;
        [SerializeField] AudioClip spotted;
        [SerializeField] AudioClip caught;
        [SerializeField] AudioClip won;
        [SerializeField] AudioClip lost;
        [SerializeField] AudioClip buttonBeep;
        [SerializeField] AudioClip doorOpen;
        [SerializeField] AudioClip exitUnlocked;

        NoisyDevice[] devices;

        void Start()
        {
            // Devices are found once; each one says itself which clips it uses (NoisyDeviceConfig).
            devices = FindObjectsByType<NoisyDevice>(FindObjectsSortMode.None);
            foreach (var device in devices)
            {
                var d = device;
                d.Started += () => SfxPlayer.Play(d.Config.runSound);
                d.WentOff += _ => SfxPlayer.Play(d.Config.alertSound);
            }
            // Kat 2 objects (absent in Kat 1, then these loops do nothing).
            foreach (var button in FindObjectsByType<SecurityButton>(FindObjectsSortMode.None)) button.Pressed += () => SfxPlayer.Play(buttonBeep);
            foreach (var door in FindObjectsByType<SecurityDoor>(FindObjectsSortMode.None)) door.Opened += () => SfxPlayer.Play(doorOpen);
            foreach (var exit in FindObjectsByType<LevelExit>(FindObjectsSortMode.None)) exit.Unlocked += () => SfxPlayer.Play(exitUnlocked);
        }

        void OnEnable()
        {
            inventory.ItemAdded += OnItem;
            dash.Dashed += OnDash;
            thrower.Thrown += OnThrow;
            meter.ChasingChanged += OnChasing;
            GameEvents.PlayerCaught += OnCaught;
            GameEvents.LevelCompleted += OnWon;
            GameEvents.SuspicionFull += OnLost;
        }

        void OnDisable()
        {
            inventory.ItemAdded -= OnItem;
            dash.Dashed -= OnDash;
            thrower.Thrown -= OnThrow;
            meter.ChasingChanged -= OnChasing;
            GameEvents.PlayerCaught -= OnCaught;
            GameEvents.LevelCompleted -= OnWon;
            GameEvents.SuspicionFull -= OnLost;
        }

        void OnItem(PickupKind kind) =>
            SfxPlayer.Play(kind == PickupKind.Caffeine ? caffeine : kind == PickupKind.Excuse ? excuse : form);

        void OnDash() => SfxPlayer.Play(dashClip);
        void OnThrow() => SfxPlayer.Play(throwClip);

        void OnChasing(bool chasing)
        {
            if (chasing) SfxPlayer.Play(spotted);
            music.SetTense(chasing);
        }

        void OnCaught(GameObject npc) => SfxPlayer.Play(caught);
        void OnWon() { music.SetTense(false); SfxPlayer.Play(won); }
        void OnLost() { music.SetTense(false); SfxPlayer.Play(lost); }
    }
}
