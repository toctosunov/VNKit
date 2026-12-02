using System;
using UnityEngine;
using UnityEngine.Events;

namespace VNKit
{
    /// <summary>A UnityEvent carrying the slot number a save/load/delete just happened on.</summary>
    [Serializable]
    public class VNSaveSlotEvent : UnityEvent<int> { }

    /// <summary>
    /// Thin UI-facing wrapper around <see cref="VNSaveSystem"/>: exactly the methods a save/load
    /// screen's buttons need. Doesn't build any UI itself - wire a Button's onClick to
    /// SaveSlot(int)/LoadSlot(int)/DeleteSlot(int) (Unity lets a persistent listener bind the int
    /// argument per button in the Inspector), or call them directly from your own code. See
    /// docs/features/save-load-controller.md.
    /// </summary>
    [RequireComponent(typeof(VNPlayer))]
    public class VNSaveLoadController : MonoBehaviour
    {
        [Tooltip("Story LoadSlot() loads into. Leave empty to fall back to the VNPlayer's own currently-assigned story at call time.")]
        public VNStory story;

        [Tooltip("Raised after a successful SaveSlot(int), with the slot number.")]
        public VNSaveSlotEvent onSaved;
        [Tooltip("Raised after a successful LoadSlot(int), with the slot number.")]
        public VNSaveSlotEvent onLoaded;
        [Tooltip("Raised when LoadSlot(int) couldn't load (empty/corrupt slot, or no story available).")]
        public VNSaveSlotEvent onLoadFailed;
        [Tooltip("Raised after DeleteSlot(int), with the slot number.")]
        public VNSaveSlotEvent onDeleted;

        VNPlayer player;

        VNStory EffectiveStory => story != null ? story : player != null ? player.story : null;

        void Awake()
        {
            player = GetComponent<VNPlayer>();
        }

        /// <summary>Writes the player's current frame and variables to a slot, overwriting whatever was there.</summary>
        public void SaveSlot(int slot)
        {
            if (player == null) player = GetComponent<VNPlayer>();
            if (player == null)
            {
                Debug.LogWarning("VNSaveLoadController: no VNPlayer on this GameObject.", this);
                return;
            }
            VNSaveSystem.Save(player, slot);
            onSaved?.Invoke(slot);
        }

        /// <summary>Loads a slot into EffectiveStory and applies it to the player.</summary>
        public void LoadSlot(int slot)
        {
            if (player == null) player = GetComponent<VNPlayer>();
            var target = EffectiveStory;
            if (player == null || target == null)
            {
                Debug.LogWarning("VNSaveLoadController: no VNPlayer or no story to load into.", this);
                onLoadFailed?.Invoke(slot);
                return;
            }
            bool ok = VNSaveSystem.Load(player, target, slot);
            if (ok) onLoaded?.Invoke(slot);
            else onLoadFailed?.Invoke(slot);
        }

        /// <summary>Deletes a slot, if it exists.</summary>
        public void DeleteSlot(int slot)
        {
            VNSaveSystem.DeleteSave(slot);
            onDeleted?.Invoke(slot);
        }

        public bool HasSave(int slot) => VNSaveSystem.HasSave(slot);

        /// <summary>A slot's metadata for a slot-list UI, without that UI needing to touch VNSaveData/JSON.</summary>
        public VNSaveSlotInfo GetSlotInfo(int slot)
        {
            if (!VNSaveSystem.TryReadMeta(slot, out var data) || data == null)
                return new VNSaveSlotInfo { slot = slot, hasSave = false };

            DateTime savedAt = default;
            if (!string.IsNullOrEmpty(data.savedAtIso))
                DateTime.TryParse(data.savedAtIso, null, System.Globalization.DateTimeStyles.RoundtripKind, out savedAt);

            return new VNSaveSlotInfo
            {
                slot = slot,
                hasSave = true,
                savedAt = savedAt,
                nodeId = data.currentNodeId
            };
        }
    }
}
