using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class NPCQuest : MonoBehaviour
{
    private enum QuestStage
    {
        NotStarted,
        ItemRequested,
        Completed
    }

    [Header("Dialogue")]
    public GameObject dialoguePanel;
    public TMP_Text dialogueText;
    private InteractionManager interactionManager;

    [Header("Quest Setup")]
    [Tooltip("Item the survivor needs. Defaults to the Energy Cell if left empty.")]
    [SerializeField] private ItemData requiredItem;
    [SerializeField, Min(1)] private int requiredAmount = 1;
    [Tooltip("Spaceship part given as a reward. If empty, the first unowned part in the database is given.")]
    [SerializeField] private SpaceshipPartData rewardPart;

    [Header("Dialogue Lines")]
    [SerializeField, TextArea]
    private string introLine =
        "Survivor: Please, you have to help me!\n\n" +
        "My energy cell is damaged. I need a replacement.\n\n" +
        "Find an energy cell nearby and bring it back to me.";

    [SerializeField, TextArea]
    private string waitingLine =
        "Survivor: Have you found the {0} yet?\n\n" +
        "I think there might be one near the wreckage.";

    [SerializeField, TextArea]
    private string rewardLine =
        "Survivor: You found one! Thank you!\n\n" +
        "I managed to recover a spaceship component earlier.\n\n" +
        "Take it. You might need it to escape this planet.\n\n" +
        "One more thing - the bridge further into the forest is broken. " +
        "You'll need to find something to repair it with if you want to reach what's on the other side.";

    [SerializeField, TextArea]
    private string completedLine =
        "Survivor: Thank you for helping me. Good luck escaping this planet!";

    private QuestStage stage = QuestStage.NotStarted;
    private bool dialogueVisible = false;
    private int dialogueOpenedFrame;

    public void Interact(GameObject player)
    {
        interactionManager = player.GetComponent<InteractionManager>();

        if (interactionManager != null)
        {
            interactionManager.SetDialogueOpen(true);
        }

        dialogueVisible = true;
        dialogueOpenedFrame = Time.frameCount;

        if (stage == QuestStage.Completed)
        {
            ShowDialogue(completedLine);
            return;
        }

        PlayerInventory inventory = player.GetComponent<PlayerInventory>();

        if (inventory == null) { return; }

        // First interaction: give the player the quest
        if (stage == QuestStage.NotStarted)
        {
            stage = QuestStage.ItemRequested;
            ShowDialogue(introLine);
            return;
        }

        // Waiting on the required item - fall back to the Energy Cell for old scenes
        // that didn't set requiredItem explicitly.
        if (requiredItem == null && ItemDatabase.Instance != null)
        {
            requiredItem = ItemDatabase.Instance.Find(QuestItemData.EnergyCellName);
        }

        if (requiredItem != null && inventory.RemoveFromInventory(requiredItem.Key, requiredAmount))
        {
            CompleteQuest(inventory);
        }
        else
        {
            string itemLabel = requiredItem != null ? requiredItem.ItemName : "item";
            ShowDialogue(string.Format(waitingLine, itemLabel));
        }
    }

    private void CompleteQuest(PlayerInventory inventory)
    {
        stage = QuestStage.Completed;

        SpaceshipPartData reward = rewardPart;
        if (reward == null && ItemDatabase.Instance != null)
        {
            reward = ItemDatabase.Instance.Find("thruster_assembly") as SpaceshipPartData;
        }

        if (reward != null && inventory.AddToInventory(reward))
        {
            AudioManager.Play(Sfx.PartPickup);
        }

        ShowDialogue(rewardLine);
    }

    private void Update()
    {
        if (dialogueVisible &&
            Input.GetKeyDown(KeyCode.E) &&
            Time.frameCount > dialogueOpenedFrame)
        {
            CloseDialogue();
        }
    }

    private void ShowDialogue(string message)
    {
        AudioManager.Play(Sfx.Dialogue);
        dialoguePanel.SetActive(true);
        dialogueText.text = message;
    }

    private void CloseDialogue()
    {
        dialoguePanel.SetActive(false);

        dialogueVisible = false;

        if (interactionManager != null)
        {
            interactionManager.SetDialogueOpen(false);
        }
    }
}
