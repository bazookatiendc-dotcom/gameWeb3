using DG.Tweening;
using UnityEngine;

public class Collectible : MonoBehaviour
{
    public ItemData data;

    [SerializeField, Tooltip("Vật phẩm đặt sẵn trên map: điền ID để mỗi ví chỉ nhặt được một lần")] private string onceId;

    private bool pickedUp;

    private void Update()
    {
        // Dữ liệu tải xong sau khi vào map, nên phải tự kiểm tra lại
        if (onceId != "" && !pickedUp && PlayerGear.Instance != null && PlayerGear.Instance.WasOpened(onceId)) Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (pickedUp || data == null || !other.CompareTag("Player")) return;

        string wallet = ShowWalletAddress.CurrentWallet;
        if (wallet == "" || FirestoreManager.Instance == null)
        {
            Toast.Show("Cần kết nối ví để nhặt vật phẩm NFT", Toast.Bad);
            return;
        }

        pickedUp = true;
        AudioManager.Instance?.PlaySFX(Sfx.Pickup);
        Vector3 size = transform.localScale;
        transform.DOScale(0f, 0.25f).SetEase(Ease.InBack).SetLink(gameObject);

        FirestoreManager.Instance.AddItemToInventory(wallet, data, saved =>
        {
            if (this == null) return;
            if (saved)
            {
                if (onceId != "") PlayerGear.Instance?.TryOpen(onceId);
                Toast.Show("Nhận NFT: " + data.itemName, Toast.Good, data.itemIcon);
                Destroy(gameObject);
                return;
            }

            // Lưu lỗi thì trả vật phẩm lại mặt đất thay vì làm mất
            transform.DOKill();
            transform.localScale = size;
            pickedUp = false;
        });
    }

    public void Setup(ItemData newData)
    {
        data = newData;
        gameObject.name = "Dropped_" + newData.itemName;
        GetComponent<SpriteRenderer>().sprite = newData.itemIcon;
    }
}
