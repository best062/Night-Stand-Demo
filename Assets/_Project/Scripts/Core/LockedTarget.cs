using NightStand.UI;
using UnityEngine;
using UnityEngine.Events;

namespace NightStand.Core
{
    /// <summary>
    /// คอมโพเนนต์สำหรับวัตถุที่ล็อกอยู่ (ตู้เอกสารในป้อมยาม หรือท้ายรถ)
    /// กด E เพื่อตรวจสอบสถานะ และใช้ Key คลิกซ้ายเพื่อปลดล็อก
    /// </summary>
    public class LockedTarget : MonoBehaviour, IInteractable, ILockable
    {
        [Header("Lock Settings")]
        [SerializeField] private bool startLocked = true;

        [Tooltip("ปล่อยว่างไว้เพื่อให้ Key ทั่วไปไขได้ หรือระบุรหัสกุญแจเฉพาะ")]
        [SerializeField] private string requiredKeyId;

        [SerializeField] private string lockedPrompt = "Locked (Use Key)";
        [SerializeField] private string unlockedPrompt = "Open / Inspect";

        [Header("Audio (Optional)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip lockedClip;
        [SerializeField] private AudioClip unlockClip;

        [Header("Events")]
        [SerializeField] private UnityEvent onUnlocked = new UnityEvent();
        [SerializeField] private UnityEvent onInteractWhenUnlocked = new UnityEvent();

        public UnityEvent OnUnlockedEvent => onUnlocked ??= new UnityEvent();
        public UnityEvent OnInteractWhenUnlockedEvent => onInteractWhenUnlocked ??= new UnityEvent();

        public bool IsLocked { get; private set; }

        public string InteractionPrompt => IsLocked ? lockedPrompt : unlockedPrompt;

        private void Awake()
        {
            IsLocked = startLocked;
        }

        public void Interact(GameObject interactor)
        {
            if (IsLocked)
            {
                PlayClip(lockedClip);
                PlayerMonologueUI.Speak("It's locked tight. My Cabinet Key in Slot [2] should open this.", 3.6f);
                return;
            }

            PlayerMonologueUI.Speak("Already unlocked—nothing else hidden inside.", 3.0f);
            onInteractWhenUnlocked?.Invoke();
        }

        public bool TryUnlock(GameObject user, string keyId = null)
        {
            if (!IsLocked)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(requiredKeyId) && requiredKeyId != keyId)
            {
                PlayClip(lockedClip);
                PlayerMonologueUI.Speak("Hmm... this key doesn't fit that lock.", 3.2f);
                return false;
            }

            IsLocked = false;
            PlayClip(unlockClip);
            if (name.IndexOf("Cabinet", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                PlayerMonologueUI.Speak("Cabinet lock clicked open! Let's see what's stored inside.", 3.6f);
            }
            onUnlocked?.Invoke();
            return true;
        }

        public void SetLocked(bool locked)
        {
            IsLocked = locked;
        }

        private void PlayClip(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
