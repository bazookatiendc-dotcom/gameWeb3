using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopSlotUI : MonoBehaviour
{
    public Image iconImage;
    public TextMeshProUGUI priceText;
    public TextMeshProUGUI buttonText;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI statsText;
    public Button actionButton;

    private ItemData itemData;
    private string marketDocId;
    private string priceETH;
    private string tokenId;

    public void Setup(ItemData data, string price, string seller, string docId, string token)
    {
        itemData = data;
        priceETH = price;
        marketDocId = docId;
        tokenId = token;

        iconImage.sprite = data.itemIcon;
        priceText.text = price + " ETH";
        nameText.text = InventorySlotUI.NameOf(data);
        statsText.text = InventorySlotUI.StatsOf(data);

        // Địa chỉ ví có thể khác nhau về chữ hoa/thường
        bool isMine = string.Equals(seller.Trim(), ShowWalletAddress.CurrentWallet, System.StringComparison.OrdinalIgnoreCase);
        actionButton.onClick.RemoveAllListeners();
        if (isMine) actionButton.onClick.AddListener(OnReturnClick);
        else actionButton.onClick.AddListener(OnBuyClick);
        SetReady(isMine ? "Thu hồi" : "Mua");
    }

    private void SetReady(string text)
    {
        if (this == null) return;
        actionButton.interactable = true;
        buttonText.text = text;
    }

    public async void OnBuyClick()
    {
        string wallet = ShowWalletAddress.CurrentWallet;
        if (wallet == "")
        {
            Toast.Show("Cần kết nối ví để mua bằng ETH", Toast.Bad);
            return;
        }

        actionButton.interactable = false;
        buttonText.text = "Đang mua...";
        string result = await Web3Manager.Instance.BuyNFT(tokenId, priceETH);

        if (result == "success") MoveToInventory(wallet, "Nhận");
        else SetReady("Mua");
    }

    private void OnReturnClick()
    {
        string wallet = ShowWalletAddress.CurrentWallet;
        if (wallet == "") return;

        actionButton.interactable = false;
        MoveToInventory(wallet, "Thu hồi");
    }

    // Thêm vào inventory trước rồi mới xóa khỏi chợ, để lỗi mạng giữa chừng không làm mất vật phẩm
    private void MoveToInventory(string wallet, string retryText)
    {
        FirestoreManager.Instance.AddNftToInventory(wallet, itemData, tokenId, added =>
        {
            if (!added)
            {
                if (this == null) return;
                // Đã trả tiền rồi thì chỉ gửi lại bước này, không được mua lần nữa
                actionButton.onClick.RemoveAllListeners();
                actionButton.onClick.AddListener(() =>
                {
                    actionButton.interactable = false;
                    MoveToInventory(wallet, retryText);
                });
                SetReady(retryText);
                return;
            }

            FirestoreManager.Instance.DeleteFromMarketplace(marketDocId, _ =>
            {
                if (this != null) Destroy(gameObject);
            });
        });
    }
}
