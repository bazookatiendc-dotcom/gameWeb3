using TMPro;
using UnityEngine;

/// <summary>Danh sách vật phẩm NFT trong Users/{wallet}/Inventory, hiện ở tab NFT của cửa sổ nhân vật.</summary>
public class InventoryManager : MonoBehaviour
{
    public GameObject slotPrefab;
    public Transform contentParent;
    public ItemDatabase database;
    [SerializeField] private TextMeshProUGUI message;

    public static InventoryManager Instance;

    private int loadId; // mở lại khi lần tải trước chưa xong thì bỏ kết quả cũ, tránh hiện trùng vật phẩm

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void Refresh()
    {
        foreach (Transform child in contentParent) Destroy(child.gameObject);

        string wallet = ShowWalletAddress.CurrentWallet;
        if (wallet == "")
        {
            message.text = "Kết nối ví để xem giáp NFT của bạn.";
            return;
        }

        message.text = "Đang tải...";
        int id = ++loadId;
        StartCoroutine(Firestore.List($"Users/{wallet}/Inventory", (ok, docs) =>
        {
            if (id != loadId) return;
            if (!ok)
            {
                message.text = "Không tải được, mở lại tab này để thử lại.";
                return;
            }

            // Giáp đang mặc mà không còn trong kho (đã bán từ máy khác) thì phải tháo ra
            var gear = PlayerGear.Instance;
            if (gear != null && gear.WearsNft && !docs.Exists(d => Firestore.DocId(d) == gear.Data.nft.docId)) gear.Unequip(GearKind.Armor);

            int count = 0;
            foreach (var doc in docs)
            {
                var fields = doc["fields"];
                ItemData item = database.FromFirestore(fields);
                if (item == null) continue;
                Instantiate(slotPrefab, contentParent).GetComponent<InventorySlotUI>()
                    .Setup(item, Firestore.DocId(doc), Firestore.GetStr(fields, "tokenId"));
                count++;
            }
            message.text = count == 0 ? "Chưa có giáp NFT. Boss và kho báu trong các khu sẽ rơi ra." : "";
        }));
    }
}
