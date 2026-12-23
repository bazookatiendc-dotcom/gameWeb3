using TMPro;
using UnityEngine;

public class ShowWalletAddress : MonoBehaviour
{
    public static ShowWalletAddress Instance;
    public TMP_Text walletText;

    /// <summary>
    /// Địa chỉ ví đang kết nối, hoặc "" nếu chưa có. Luôn dùng cái này thay vì đọc walletText,
    /// vì walletText còn hiện cả thông báo như "Chưa connect ví".
    /// </summary>
    public static string CurrentWallet { get; private set; } = "";

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start() => ShowAddress();

    private void OnDestroy()
    {
        if (Instance == this) CurrentWallet = "";
    }

    public async void ShowAddress()
    {
        CurrentWallet = "";
        try
        {
            string address = await ThirdwebManager.Instance.SDK.wallet.GetAddress();
            if (this == null) return;

            if (!string.IsNullOrEmpty(address))
            {
                CurrentWallet = address.Trim();
                walletText.text = CurrentWallet;
            }
            else
            {
                walletText.text = "Chưa kết nối ví";
            }
        }
        catch (System.Exception e)
        {
            // SDK báo lỗi này cả khi chỉ đơn giản là chưa kết nối
            bool notConnected = e.Message.Contains("No account connected");
            if (!notConnected) Debug.LogError("Lỗi lấy ví: " + e.Message);
            if (this != null) walletText.text = notConnected ? "Chưa kết nối ví" : "Lỗi lấy ví";
        }
    }
}
