using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Một giáp NFT trong túi: mặc/tháo, mint và niêm yết lên chợ.</summary>
public class InventorySlotUI : MonoBehaviour
{
    [Header("UI Elements")]
    public Image iconImage;
    public Image frameImage;
    public Button actionButton;
    public Button btnEquid;
    public TextMeshProUGUI buttonText;
    public TextMeshProUGUI equipText;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI statsText;

    [Header("Item Data")]
    public ItemData currentItem;
    private string documentId;
    private bool isListed = false;
    private bool busy;
    private string mintedTokenId; // đã là NFT → chỉ cần niêm yết, không mint lại

    private string ReadyButtonText => string.IsNullOrEmpty(mintedTokenId) ? "Mint NFT" : "Bán lên chợ";

    private bool Worn => PlayerGear.Instance != null && PlayerGear.Instance.WearsNft && PlayerGear.Instance.Data.nft.docId == documentId;

    public void Setup(ItemData data, string docId, string tokenId = "")
    {
        currentItem = data;
        documentId = docId;
        mintedTokenId = tokenId;

        iconImage.sprite = currentItem.itemIcon;
        iconImage.enabled = true;
        nameText.text = NameOf(currentItem);
        statsText.text = StatsOf(currentItem);

        actionButton.onClick.RemoveAllListeners();
        actionButton.onClick.AddListener(OnMintButtonClick);
        btnEquid.onClick.RemoveAllListeners();
        btnEquid.onClick.AddListener(OnEquipClick);

        PlayerGear.Changed += Refresh;
        Refresh();
    }

    private void OnDestroy() => PlayerGear.Changed -= Refresh;

    public static string NameOf(ItemData item) => string.IsNullOrEmpty(item.itemName) ? "Giáp cổ" : item.itemName;

    public static string StatsOf(ItemData item) =>
        $"Tấn công +{Value(item.attack)}  Giáp +{Value(item.armor)}\nMáu +{Value(item.hp)}  Mana +{Value(item.mana)}";

    private static string Value(string number) => Firestore.ParseFloat(number).ToString("0");

    private void Refresh()
    {
        if (busy || isListed) return;
        bool worn = Worn;
        equipText.text = worn ? "Tháo ra" : "Mặc";
        buttonText.text = ReadyButtonText;
        btnEquid.interactable = true;
        actionButton.interactable = !worn && !string.IsNullOrEmpty(currentItem.basePrice); // đang mặc thì phải tháo ra mới bán được
        if (frameImage != null) frameImage.enabled = worn;
    }

    private void OnEquipClick()
    {
        if (PlayerGear.Instance == null || busy || isListed) return;
        if (Worn) PlayerGear.Instance.Unequip(GearKind.Armor);
        else PlayerGear.Instance.EquipNft(documentId, currentItem);
    }

    public async void OnMintButtonClick()
    {
        string wallet = ShowWalletAddress.CurrentWallet;
        if (wallet == "" || Worn) return;

        busy = true;
        actionButton.interactable = btnEquid.interactable = false; // không cho trang bị vật phẩm đang mint dở

        try
        {
            if (string.IsNullOrEmpty(mintedTokenId))
            {
                buttonText.text = "Đang mint...";
                string tokenId = await Web3Manager.Instance.MintNFT(wallet, currentItem);

                if (tokenId == "failed")
                {
                    Failed("Mint không thành công, vật phẩm vẫn còn trong túi");
                    return;
                }

                mintedTokenId = tokenId;
                FirestoreManager.Instance.SetInventoryTokenId(wallet, documentId, tokenId);
            }

            // Slot có thể đã bị hủy nếu người chơi mở lại inventory trong lúc chờ giao dịch
            if (this != null) buttonText.text = "Đang bán...";

            // Chỉ đưa lên Marketplace và xóa khỏi inventory khi đã niêm yết thành công trên blockchain
            string listResult = await Web3Manager.Instance.ListNFT(mintedTokenId, currentItem.basePrice);
            if (listResult != "success")
            {
                Failed("Chưa niêm yết được, bấm lại để thử tiếp");
                return;
            }

            isListed = true;
            if (this != null) buttonText.text = "Đã lên chợ";
            FirestoreManager.Instance.AddToMarketplace(wallet, currentItem, mintedTokenId, posted =>
            {
                if (!posted)
                {
                    // Vẫn giữ trong inventory để bấm bán lại, nếu xóa thì vật phẩm biến mất ở cả hai nơi
                    isListed = false;
                    Failed("Chưa đưa lên chợ được, bấm lại để thử tiếp");
                    return;
                }
                FirestoreManager.Instance.DeleteInventoryItem(wallet, documentId, _ =>
                {
                    if (this != null) Destroy(gameObject);
                });
            });
        }
        catch (System.Exception e)
        {
            Debug.LogError("Mint/List lỗi: " + e);
            Failed("Giao dịch lỗi, vật phẩm vẫn còn trong túi");
        }
    }

    private void Failed(string message)
    {
        Toast.Show(message, Toast.Bad);
        busy = false;
        if (this != null) Refresh();
    }
}
