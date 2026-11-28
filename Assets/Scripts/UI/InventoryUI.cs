using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

/// <summary>
/// The satchel and journal screen (Tab): the inventory with lore descriptions, plus the journal/codex of story
/// discoveries that the assignment brief's UI features ask for.
/// </summary>
/// <remarks>
/// <para><b>Three pages.</b> <i>Satchel</i>: potions and elemental tomes, with the Wubucks purse. <i>Journal</i>: every
/// memory and found page (Abe's ledger, the Tallyman rhyme, fragments of Wulang's own past). <i>Guide</i>: every
/// one-time tip from <see cref="Tutorials"/>. Selecting an icon shows its title and its lore text from the item's
/// <see cref="ItemData"/> asset, so items carry the story as well as the mechanics.</para>
/// <para><b>Story role (GDD section 6).</b> The journal is where backstory and clues accumulate at the player's own
/// pace; Abe's memories and Wulang's own fragments sit side by side and don't agree, so the player can piece the twist
/// together before the Sanctum.</para>
/// <para>Opening it pauses the player and frees the cursor; Tab closes it. It won't open over a cutscene or a
/// conversation.</para>
/// </remarks>
public class InventoryUI : MonoBehaviour
{
    private Canvas canvas;
    private RectTransform list;
    private TMP_Text title, detailName, detailText, purseCount;
    private RectTransform purse;
    private enum Page { Satchel, Journal, Guide }
    private Page page;

    // Builds the screen in code (title, page tabs, icon list, lore panel, purse), hidden until Tab.
    private void Start()
    {
        canvas = UIKit.Canvas("Inventory", 320);
        canvas.transform.SetParent(transform, false);
        var center = new Vector2(0.5f, 0.5f);
        UIKit.Fill(UIKit.Stretch(canvas.transform, "Dim"), new Color(0f, 0f, 0f, 0.6f));
        var panel = UIKit.Rect(canvas.transform, "Panel", new Vector2(1100f, 680f), Vector2.zero, center);
        FantasyUI.Panel(panel);
        var top = new Vector2(0.5f, 1f);
        title = UIKit.Text(panel, "Title", "", 38f, new Vector2(1000f, 50f), new Vector2(0f, -22f), top, FantasyUI.Gold, TextAlignmentOptions.Center);
        UIKit.Button(panel, "Satchel", new Vector2(200f, 50f), new Vector2(-220f, -80f), top, () => Show(Page.Satchel));
        UIKit.Button(panel, "Journal", new Vector2(200f, 50f), new Vector2(0f, -80f), top, () => Show(Page.Journal));
        UIKit.Button(panel, "Guide", new Vector2(200f, 50f), new Vector2(220f, -80f), top, () => Show(Page.Guide));
        list = UIKit.Rect(panel, "List", new Vector2(420f, 500f), new Vector2(40f, -150f), new Vector2(0f, 1f));
        var detail = UIKit.Rect(panel, "Detail", new Vector2(560f, 500f), new Vector2(-40f, -150f), Vector2.one);
        UIKit.Fill(detail, new Color(0.08f, 0.055f, 0.04f, 0.85f));
        var left = new Vector2(0f, 1f);
        detailName = UIKit.Text(detail, "Name", "", 30f, new Vector2(520f, 40f), new Vector2(20f, -18f), left, FantasyUI.Gold);
        detailText = UIKit.Text(detail, "Lore", "", 22f, new Vector2(520f, 420f), new Vector2(20f, -70f), left, FantasyUI.Parchment);
        detailText.textWrappingMode = TextWrappingModes.Normal;
        // The purse sits in the satchel's corner as a coin and a number.
        purse = UIKit.Rect(panel, "Purse", new Vector2(160f, 32f), new Vector2(40f, -34f), new Vector2(0f, 1f));
        UIKit.Rect(purse, "Coin", new Vector2(28f, 28f), new Vector2(0f, -2f), new Vector2(0f, 1f)).gameObject.AddComponent<CoinIcon>().raycastTarget = false;
        purseCount = UIKit.Text(purse, "Count", "", 24f, new Vector2(120f, 32f), new Vector2(38f, 0f), new Vector2(0f, 1f), FantasyUI.Parchment);
        UIKit.Hint(panel, "Tab", "Close", new Vector2(-24f, 18f), new Vector2(1f, 0f), 16f);
        canvas.enabled = false;
    }

    // Tab toggles the screen; it only opens when nothing else (cutscene, dialogue, pause) holds the player.
    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.tabKey.wasPressedThisFrame) return;
        if (canvas.enabled) Close();
        else if (!PlayerLock.IsLocked) Open();
    }

    private void Open()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
            DontDestroyOnLoad(new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)));
        canvas.enabled = true;
        PlayerLock.Push(showCursor: true);
        Show(page);
    }

    private void Close()
    {
        canvas.enabled = false;
        PlayerLock.Pop(showCursor: true);
    }

    // Fills the list with the chosen page's items (journal: memories and lore; satchel: potions and tomes) and
    // selects the first one.
    private void Show(Page shown)
    {
        page = shown;
        bool journal = page == Page.Journal;
        title.text = page.ToString();
        foreach (Transform child in list) Destroy(child.gameObject);
        purse.gameObject.SetActive(page == Page.Satchel);
        if (page == Page.Guide) { ShowGuide(); return; }
        var inventory = PlayerInventory.Instance;
        var items = inventory == null ? new ItemData[0] : inventory.Items.Where(i =>
            journal ? i.category is ItemCategory.Memory or ItemCategory.Lore : i.category is ItemCategory.Consumable or ItemCategory.Tome).ToArray();
        var coins = FindFirstObjectByType<PlayerCoins>();
        purseCount.text = (coins != null ? coins.Count : 0).ToString();
        detailName.text = "";
        detailText.text = items.Length == 0
            ? (journal ? "Memories and pages you find are written here." : "Your satchel is empty.")
            : "";
        // A grid of icon tiles (4 across); the count badge shows stacks. Selecting a tile reads its lore.
        const float tile = 96f, gap = 12f;
        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            var button = UIKit.Button(list, "", new Vector2(tile, tile),
                new Vector2((i % 4) * (tile + gap), -(i / 4) * (tile + gap)), new Vector2(0f, 1f), () => Select(item));
            UIKit.ItemGlyph(button.transform, item, 52f);
            int count = inventory.Count(item);
            if (count > 1)
                UIKit.Text(button.transform, "Count", count.ToString(), 20f, new Vector2(40f, 24f), new Vector2(-10f, 8f), new Vector2(1f, 0f),
                    FantasyUI.Parchment, TextAlignmentOptions.BottomRight).fontStyle = FontStyles.Bold;
        }
        if (items.Length > 0) Select(items[0]);
    }

    // Every how-to tip (Tutorials), one per row; selecting one reads it in full.
    private void ShowGuide()
    {
        for (int i = 0; i < Tutorials.All.Length; i++)
        {
            var tip = Tutorials.All[i];
            var button = UIKit.Button(list, tip.title, new Vector2(420f, 54f), new Vector2(0f, -i * 64f), new Vector2(0f, 1f), () => SelectTip(tip));
            button.GetComponentInChildren<TMP_Text>().fontSize = 22f;
        }
        SelectTip(Tutorials.All[0]);
    }

    private void SelectTip(Tutorials.Tip tip)
    {
        detailName.text = tip.title;
        detailText.text = Tutorials.Describe(tip);
    }


    // Shows an item's title and lore (both edited on its ItemData asset).
    private void Select(ItemData item)
    {
        detailName.text = item.displayName;
        detailText.text = item.description;
    }
}
