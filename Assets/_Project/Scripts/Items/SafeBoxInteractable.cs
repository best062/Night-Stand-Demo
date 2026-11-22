using NightStand.Core;
using NightStand.UI;
using UnityEngine;

namespace NightStand.Items
{
    /// <summary>
    /// ตู้เซฟรหัส 4 หลักในป้อมยาม (รหัส 4829 ซ่อนอยู่ใต้อุปกรณ์ 3 ชิ้นเมื่อกด F หมุนดู 360 องศา)
    /// </summary>
    public class SafeBoxInteractable : MonoBehaviour, IInteractable
    {
        [Header("Safe Settings")]
        [SerializeField] private string correctPasscode = "4829";
        [SerializeField] private Transform safeDoorPivot;
        [SerializeField] private Vector3 closedDoorEuler = Vector3.zero;
        [SerializeField] private Vector3 openDoorEuler = new Vector3(0f, -105f, 0f);
        [SerializeField] private float doorOpenSpeed = 200f;

        [Header("Audio (Optional)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip unlockClip;
        [SerializeField] private AudioClip wrongCodeClip;

        public string CorrectPasscode => correctPasscode;
        public bool IsUnlocked { get; private set; }
        public bool IsDoorOpen { get; private set; }

        public string InteractionPrompt
        {
            get
            {
                if (!IsUnlocked)
                {
                    return "Enter Safe Passcode (Hint: Press [F] to inspect underside of gear 1-2-3)";
                }

                return IsDoorOpen ? "Close Safe Door (Empty - Test Mode)" : "Open Safe Door (Empty - Test Mode)";
            }
        }

        private void Update()
        {
            if (safeDoorPivot == null)
            {
                return;
            }

            Quaternion targetRot = Quaternion.Euler(IsDoorOpen ? openDoorEuler : closedDoorEuler);
            safeDoorPivot.localRotation = Quaternion.RotateTowards(
                safeDoorPivot.localRotation,
                targetRot,
                doorOpenSpeed * Time.deltaTime
            );
        }

        public void Interact(GameObject interactor)
        {
            if (!IsUnlocked)
            {
                if (SafeKeypadUI.Instance != null)
                {
                    SafeKeypadUI.Instance.OpenKeypad(this);
                }
                else
                {
                    Debug.LogWarning("[SafeBoxInteractable] SafeKeypadUI.Instance is missing in scene.");
                }
                return;
            }

            IsDoorOpen = !IsDoorOpen;
            if (IsDoorOpen)
            {
                AIPartnerManager.Instance?.ShowSystemNotice("Safe Box opened. (Currently empty in Greybox Test Mode)");
            }
        }

        public bool TrySubmitCode(string enteredCode)
        {
            if (IsUnlocked)
            {
                return true;
            }

            if (string.Equals(enteredCode?.Trim(), correctPasscode?.Trim()))
            {
                IsUnlocked = true;
                IsDoorOpen = true;
                if (audioSource != null && unlockClip != null)
                {
                    audioSource.PlayOneShot(unlockClip);
                }

                AIPartnerManager.Instance?.ShowSystemNotice("Safe Box UNLOCKED (Code: 4829)! The safe is currently empty (Test Mode).");
                return true;
            }

            if (audioSource != null && wrongCodeClip != null)
            {
                audioSource.PlayOneShot(wrongCodeClip);
            }

            return false;
        }
    }
}
