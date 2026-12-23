using TMPro;
using UnityEngine;

/// <summary>Chợ NFT (phím M): giáp người chơi khác bán bằng ETH. Shop xu là cửa sổ khác, xem ShopWindow.</summary>
public class MarketplaceManager : MonoBehaviour
{
    public GameObject shopSlotPrefab;
    public Transform shopContentParent;
    public ItemDatabase database;
    [SerializeField] private TextMeshProUGUI message;

    private int loadId;

    private void Awake() => GetComponent<UIWindow>().Opened += Refresh;

    private void Refresh()
    {
        int id = ++loadId;
        message.text = "Đang tải...";
        StartCoroutine(Firestore.List("Marketplace", (ok, docs) =>
        {
            if (id != loadId) return;
            foreach (Transform child in shopContentParent) Destroy(child.gameObject);
            if (!ok)
            {
                message.text = "Không tải được chợ, mở lại để thử lại.";
                return;
            }

            int count = 0;
            foreach (var doc in docs)
            {
                var fields = doc["fields"];
                string price = Firestore.GetStr(fields, "price");
                string seller = Firestore.GetStr(fields, "seller");
                string tokenId = Firestore.GetStr(fields, "tokenId");
                ItemData item = database.FromFirestore(fields);
                if (item == null || price == "" || seller == "" || tokenId == "") continue;

                Instantiate(shopSlotPrefab, shopContentParent).GetComponent<ShopSlotUI>()
                    .Setup(item, price, seller, Firestore.DocId(doc), tokenId);
                count++;
            }
            message.text = count == 0 ? "Chợ đang trống." : "";
        }));
    }
}
