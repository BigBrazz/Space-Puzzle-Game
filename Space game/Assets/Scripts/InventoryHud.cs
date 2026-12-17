using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The HUD's inventory panel (ship parts and other items the player carries)
// and the popup that names each item as it is picked up.
public class InventoryHud : MonoBehaviour
{
    private const float RowHeight = 30f;
    private const float PopupY = 150f;
    private const float PopupHold = 2.2f;
    private const float FadeTime = 0.3f;

    private static readonly Color SlotColour = new Color(1f, 1f, 1f, 0.05f);
    private static readonly Color EmptyColour = new Color(1f, 1f, 1f, 0.3f);

    private RectTransform partList;
    private RectTransform itemList;
    private GameObject itemsHeader;

    private CanvasGroup popup;
    private RectTransform popupRect;
    private TMP_Text popupHeader;
    private TMP_Text popupName;
    private readonly Queue<KeyValuePair<string, string>> popupQueue = new Queue<KeyValuePair<string, string>>();
    private Coroutine popupRoutine;

    private PlayerInventory trackedInventory;
    private int shownInstalled = -1;
    private string highlightKey;

    public void Build(Transform column, Transform hud)
    {
        BuildPanel(column);
        BuildPopup(hud);
    }

    private void Update()
    {
        // The player may load after the UI, so keep listening to whichever inventory is current.
        if (trackedInventory != PlayerInventory.Instance)
        {
            if (trackedInventory != null)
                trackedInventory.InventoryChanged -= OnInventoryChanged;

            trackedInventory = PlayerInventory.Instance;
            if (trackedInventory != null)
                trackedInventory.InventoryChanged += OnInventoryChanged;

            Refresh();
        }

        int installed = ShipRepair.Instance != null ? ShipRepair.Instance.InstalledCount : 0;
        if (installed != shownInstalled)
        {
            shownInstalled = installed;
            Refresh();
        }
    }

    private void OnDestroy()
    {
        if (trackedInventory != null)
            trackedInventory.InventoryChanged -= OnInventoryChanged;
    }

    private void OnInventoryChanged(ItemData item, int amount)
    {
        if (amount > 0)
        {
            highlightKey = item.Key;
            string header = item.Category == ItemCategory.SpaceshipPart ? "SHIP PART FOUND" : "NEW ITEM";
            ShowPopup(header, amount > 1 ? item.ItemName + "  x" + amount : item.ItemName);
        }

        Refresh();
    }

    // ---------------------------------------------------------------- Panel

    private void BuildPanel(Transform column)
    {
        Image card = UIFactory.CreateImage("Inventory", column, UIFactory.PanelColor);
        UIFactory.AddColumn(card.gameObject, 4f, new RectOffset(26, 22, 18, 20), TextAnchor.UpperLeft);
        UIFactory.AddAccentStrip(card.rectTransform, top: false);

        TMP_Text title = UIFactory.CreateText("Header", card.transform, "INVENTORY", 16f, UIFactory.AccentColor, style: FontStyles.Bold, spacing: 8f);
        UIFactory.SetHeight(title, 30f);

        partList = CreateList("Parts", card.transform);

        TMP_Text items = UIFactory.CreateText("Items Header", card.transform, "ITEMS", 14f, UIFactory.MutedColor, TextAlignmentOptions.BottomLeft, FontStyles.Bold, 6f);
        UIFactory.SetHeight(items, 32f);
        itemsHeader = items.gameObject;

        itemList = CreateList("Items", card.transform);
    }

    private static RectTransform CreateList(string name, Transform parent)
    {
        RectTransform list = UIFactory.CreateRect(name, parent);
        UIFactory.AddColumn(list.gameObject, 4f, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft);
        return list;
    }

    private void Refresh()
    {
        if (partList == null)
            return;

        Clear(partList);
        Clear(itemList);

        PlayerInventory inventory = PlayerInventory.Instance;
        ShipRepair ship = ShipRepair.Instance;
        int missing = 0;

        // Parts the player has come first, then an empty slot for each one still out there.
        if (ItemDatabase.Instance != null)
        {
            foreach (ItemData item in ItemDatabase.Instance.Items)
            {
                if (!(item is SpaceshipPartData part))
                    continue;

                if (ship != null && ship.IsInstalled(part))
                    AddRow(partList, part.Key, part.ItemName, "INSTALLED", UIFactory.MutedColor, UIFactory.AccentColor);
                else if (inventory != null && inventory.HasItem(part))
                    AddRow(partList, part.Key, part.ItemName, "TO INSTALL", UIFactory.TextColor, UIFactory.WarningColor);
                else
                    missing++;
            }
        }

        for (int i = 0; i < missing; i++)
            AddRow(partList, null, "Unknown part", "", EmptyColour, EmptyColour);

        bool hasItems = false;
        if (inventory != null)
        {
            foreach (PlayerInventory.InventoryEntry entry in inventory.GetAllItems())
            {
                if (entry.Item.Category == ItemCategory.SpaceshipPart)
                    continue;

                AddRow(itemList, entry.Item.Key, entry.Item.ItemName, "x" + entry.Count, UIFactory.TextColor, UIFactory.MutedColor);
                hasItems = true;
            }
        }

        itemsHeader.SetActive(hasItems);
        itemList.gameObject.SetActive(hasItems);
        highlightKey = null;
    }

    private void AddRow(Transform list, string key, string label, string tag, Color labelColour, Color tagColour)
    {
        RectTransform row = UIFactory.CreateRect(label, list);
        UIFactory.SetHeight(row, RowHeight);

        Image background = row.gameObject.AddComponent<Image>();
        background.color = SlotColour;
        background.raycastTarget = false;

        Image marker = UIFactory.CreateImage("Marker", row, tagColour == UIFactory.MutedColor ? labelColour : tagColour);
        UIFactory.Place(marker.rectTransform, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(8f, 8f));
        marker.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        marker.rectTransform.anchoredPosition = new Vector2(16f, 0f);
        marker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

        TMP_Text name = UIFactory.CreateText("Name", row, label, 18f, labelColour, TextAlignmentOptions.MidlineLeft);
        UIFactory.Stretch(name.rectTransform);
        name.rectTransform.offsetMin = new Vector2(32f, 0f);
        name.rectTransform.offsetMax = new Vector2(-104f, 0f);
        name.enableWordWrapping = false;
        name.overflowMode = TextOverflowModes.Ellipsis;

        TMP_Text tagText = UIFactory.CreateText("Tag", row, tag, 12f, tagColour, TextAlignmentOptions.MidlineRight, FontStyles.Bold, 4f);
        UIFactory.Stretch(tagText.rectTransform);
        tagText.rectTransform.offsetMax = new Vector2(-10f, 0f);

        if (key != null && key == highlightKey)
            StartCoroutine(Highlight(background));
    }

    private static void Clear(Transform list)
    {
        foreach (Transform child in list)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    // Briefly lights up the row of something that was just picked up.
    private static IEnumerator Highlight(Image background)
    {
        const float duration = 1.6f;
        Color bright = UIFactory.WithAlpha(UIFactory.AccentColor, 0.35f);

        for (float t = 0f; t < duration && background != null; t += Time.unscaledDeltaTime)
        {
            background.color = Color.Lerp(bright, SlotColour, t / duration);
            yield return null;
        }

        if (background != null)
            background.color = SlotColour;
    }

    // ---------------------------------------------------------------- Pickup popup

    private void BuildPopup(Transform hud)
    {
        popupRect = UIFactory.Place(UIFactory.CreateRect("Pickup Popup", hud), new Vector2(0.5f, 0f), new Vector2(0f, PopupY), new Vector2(560f, 96f));
        popup = popupRect.gameObject.AddComponent<CanvasGroup>();
        popup.alpha = 0f;
        popup.blocksRaycasts = false;

        UIFactory.Stretch(UIFactory.CreateImage("Background", popupRect, UIFactory.PanelColor).rectTransform);
        UIFactory.AddAccentStrip(popupRect, top: true);

        popupHeader = UIFactory.CreateText("Header", popupRect, "", 15f, UIFactory.AccentColor, TextAlignmentOptions.Center, FontStyles.Bold, 8f);
        UIFactory.Place(popupHeader.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(520f, 22f));

        popupName = UIFactory.CreateText("Name", popupRect, "", 34f, UIFactory.TextColor, TextAlignmentOptions.Center, FontStyles.Bold, 4f);
        UIFactory.Place(popupName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(520f, 40f));
        popupName.enableWordWrapping = false;
        popupName.enableAutoSizing = true;
        popupName.fontSizeMin = 22f;
        popupName.fontSizeMax = 34f;
    }

    private void ShowPopup(string header, string itemName)
    {
        popupQueue.Enqueue(new KeyValuePair<string, string>(header, itemName.ToUpperInvariant()));
        if (popupRoutine == null)
            popupRoutine = StartCoroutine(RunPopups());
    }

    private IEnumerator RunPopups()
    {
        while (popupQueue.Count > 0)
        {
            KeyValuePair<string, string> next = popupQueue.Dequeue();
            popupHeader.text = next.Key;
            popupName.text = next.Value;

            for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
            {
                SetPopup(t / FadeTime);
                yield return null;
            }
            SetPopup(1f);

            // Move on sooner when more pickups are waiting.
            yield return new WaitForSecondsRealtime(popupQueue.Count > 0 ? 1f : PopupHold);

            for (float t = FadeTime; t > 0f; t -= Time.unscaledDeltaTime)
            {
                SetPopup(t / FadeTime);
                yield return null;
            }
            SetPopup(0f);
        }

        popupRoutine = null;
    }

    private void SetPopup(float amount)
    {
        popup.alpha = amount;
        float eased = 1f - (1f - amount) * (1f - amount);
        popupRect.anchoredPosition = new Vector2(0f, PopupY - 24f * (1f - eased));
    }
}
