using System;
using UnityEngine;

namespace OfisChibi.Gameplay
{
    // What the player carries. Every change raises an event, so the HUD updates only when something changes.
    public class PlayerInventory : MonoBehaviour
    {
        [SerializeField] PlayerAbilityConfig config;

        public int Caffeine { get; private set; }
        public int Excuses { get; private set; }
        public bool HasForm { get; private set; }

        public event Action<int> CaffeineChanged;
        public event Action<int> ExcusesChanged;
        public event Action FormCollected;
        public event Action<PickupKind> ItemAdded; // any pickup, for sound and effects

        public bool AddCaffeine()
        {
            if (Caffeine >= config.maxCaffeine) return false; // pocket full: leave the cup on the floor
            CaffeineChanged?.Invoke(++Caffeine);
            ItemAdded?.Invoke(PickupKind.Caffeine);
            return true;
        }

        public bool UseCaffeine()
        {
            if (Caffeine <= 0) return false;
            CaffeineChanged?.Invoke(--Caffeine);
            return true;
        }

        public bool AddExcuse()
        {
            if (Excuses >= config.maxExcuses) return false;
            ExcusesChanged?.Invoke(++Excuses);
            ItemAdded?.Invoke(PickupKind.Excuse);
            return true;
        }

        public bool UseExcuse()
        {
            if (Excuses <= 0) return false;
            ExcusesChanged?.Invoke(--Excuses);
            return true;
        }

        public void CollectForm()
        {
            if (HasForm) return;
            HasForm = true;
            FormCollected?.Invoke();
            ItemAdded?.Invoke(PickupKind.Form);
        }
    }
}
