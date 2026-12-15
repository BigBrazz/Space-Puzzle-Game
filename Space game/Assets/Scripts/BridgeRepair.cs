using UnityEngine;
using UnityEngine.Events;

// Attach next to an Interactable component on a broken bridge object.
// Wire the Interactable's "On Triggered" event to this script's Repair method.
//
// Feedback is shown through GameUI's banner (GameUI.Instance.ShowNotice), so BridgeRepair
// works in any scene without needing its own dialogue UI wired up.
public class BridgeRepair : MonoBehaviour
{
    [Header("Repair Requirement")]
    [Tooltip("Item needed to fix the bridge.")]
    [SerializeField] private ItemData requiredItem;
    [SerializeField, Min(1)] private int requiredAmount = 2;

    [Header("Feedback")]
    [SerializeField] private string missingLine = "Need {0} more {1} to fix this bridge";
    [SerializeField] private string repairedLine = "Bridge repaired!";
    [SerializeField] private string alreadyRepairedLine = "Bridge already repaired";

    [Header("Bridge State")]
    [Tooltip("Disabled once the bridge is repaired (e.g. the broken half of the model).")]
    [SerializeField] private GameObject brokenVisual;
    [Tooltip("Enabled once the bridge is repaired. Can be left empty.")]
    [SerializeField] private GameObject repairedVisual;
    [Tooltip("Collider blocking the gap. Disabled once repaired so the player can walk across.")]
    [SerializeField] private Collider blockingCollider;

    [Header("Events")]
    [SerializeField] private UnityEvent onRepaired;

    private bool isRepaired = false;

    public bool IsRepaired => isRepaired;

    public void Repair(GameObject player)
    {
        if (isRepaired)
        {
            ShowMessage(alreadyRepairedLine);
            return;
        }

        PlayerInventory inventory = player.GetComponent<PlayerInventory>()
            ?? PlayerInventory.Instance;

        string itemLabel = requiredItem != null ? requiredItem.ItemName : "parts";

        if (inventory == null || requiredItem == null ||
            !inventory.RemoveFromInventory(requiredItem.Key, requiredAmount))
        {
            int have = (inventory != null && requiredItem != null)
                ? inventory.GetItemCount(requiredItem.Key)
                : 0;
            int missing = Mathf.Max(0, requiredAmount - have);
            AudioManager.Play(Sfx.Error);
            ShowMessage(string.Format(missingLine, missing, itemLabel));
            return;
        }

        CompleteRepair();
    }

    private void CompleteRepair()
    {
        isRepaired = true;

        if (brokenVisual != null) brokenVisual.SetActive(false);
        if (repairedVisual != null) repairedVisual.SetActive(true);
        if (blockingCollider != null) blockingCollider.enabled = false;

        AudioManager.Play(Sfx.BridgeRepair);
        ShowMessage(repairedLine);
        onRepaired?.Invoke();
    }

    private void ShowMessage(string message)
    {
        if (GameUI.Instance != null)
        {
            GameUI.Instance.ShowNotice(message);
        }
        else
        {
            Debug.Log(message);
        }
    }
}
