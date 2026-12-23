using UnityEngine;
using Thirdweb;
using System.Threading.Tasks;
using TMPro;
using UnityEngine.SceneManagement;
using System.Numerics;
using System;

public class Web3Manager : MonoBehaviour
{
    public static Web3Manager Instance;
    public TextMeshProUGUI error;
    public TextMeshProUGUI walletText;

    private string contractAddress = "0xf8c7f0840208e12d69b5A4f5B467Fd1B2B9Ca2DC";

    private string contractABI = @"[
    {""inputs"":[],""name"":""nextTokenId"",""outputs"":[{""internalType"":""uint256"",""name"":"""",""type"":""uint256""}],""stateMutability"":""view"",""type"":""function""},
    {""inputs"":[{""internalType"":""address"",""name"":""to"",""type"":""address""},{""internalType"":""string"",""name"":""uri"",""type"":""string""}],""name"":""mintItem"",""outputs"":[{""internalType"":""uint256"",""name"":"""",""type"":""uint256""}],""stateMutability"":""nonpayable"",""type"":""function""},
    {""inputs"":[{""internalType"":""uint256"",""name"":""tokenId"",""type"":""uint256""},{""internalType"":""uint256"",""name"":""price"",""type"":""uint256""}],""name"":""listItem"",""outputs"":[],""stateMutability"":""nonpayable"",""type"":""function""},
    {""inputs"":[{""internalType"":""uint256"",""name"":""tokenId"",""type"":""uint256""}],""name"":""buyItem"",""outputs"":[],""stateMutability"":""payable"",""type"":""function""},
    {""inputs"":[{""internalType"":""address"",""name"":""owner"",""type"":""address""},{""internalType"":""address"",""name"":""operator"",""type"":""address""}],""name"":""isApprovedForAll"",""outputs"":[{""internalType"":""bool"",""name"":"""",""type"":""bool""}],""stateMutability"":""view"",""type"":""function""},
    {""inputs"":[{""internalType"":""address"",""name"":""operator"",""type"":""address""},{""internalType"":""bool"",""name"":""approved"",""type"":""bool""}],""name"":""setApprovalForAll"",""outputs"":[],""stateMutability"":""nonpayable"",""type"":""function""},
    {""inputs"":[{""internalType"":""uint256"",""name"":""tokenId"",""type"":""uint256""}],""name"":""ownerOf"",""outputs"":[{""internalType"":""address"",""name"":"""",""type"":""address""}],""stateMutability"":""view"",""type"":""function""}
]";


    void Awake()
    {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); }
        else Destroy(gameObject);
    }

    private void ShowError(string msg)
    {
       /* if (error != null) error.text = msg;
        Debug.LogError(msg);*/
    }

    // Trên WebGL, giao dịch có thể đã gửi thành công nhưng SDK vẫn báo lỗi khi lấy receipt.
    // Trả về true nếu đã có receipt, false nếu đã gửi nhưng chưa xác nhận được. Lỗi khác thì ném ra.
    private static async Task<bool> WriteAndConfirm(Contract contract, string functionName, params object[] args)
    {
        try
        {
            // Tham số đầu là TransactionRequest khi cần gửi kèm ETH
            if (args.Length > 0 && args[0] is TransactionRequest options)
                await contract.Write(functionName, options, args[1..]);
            else
                await contract.Write(functionName, args);
            return true;
        }
        catch (System.Exception e)
        {
            if (!e.Message.Contains("eth_getTransactionReceipt")) throw;
            return false;
        }
    }

    private static async Task<bool> WaitUntilOnChain(Func<Task<bool>> condition, float timeoutSeconds = 90f)
    {
        float deadline = Time.realtimeSinceStartup + timeoutSeconds;
        while (!await condition())
        {
            if (Time.realtimeSinceStartup >= deadline) return false;
            await Awaitable.WaitForSecondsAsync(3f);
        }
        return true;
    }

    // ================= MINT =================
    public async Task<string> MintNFT(string walletAddress, ItemData item)
    {
        ShowError("Đang mint NFT...");
        try
        {
            var contract = ThirdwebManager.Instance.SDK.GetContract(contractAddress, contractABI);

            string uri = item.metadataUri;
            //"ipfs://bafkreidaaasgjwzoa23wfshm3pjh6tz5hl2imctm334arxgel5sz4twodm";
            //"ipfs://bafkreie7vr2h2fypya4czvyfdxkkxzfv4tyiqbafakxxiyycme6dnewgge";

            var idBeforeMint = await contract.Read<BigInteger>("nextTokenId");

            bool confirmed = await WriteAndConfirm(contract, "mintItem", walletAddress, uri);
            if (!confirmed && !await WaitUntilOnChain(async () => await contract.Read<BigInteger>("nextTokenId") > idBeforeMint))
                throw new System.Exception("Giao dịch mint chưa được xác nhận trên blockchain");

            var nextId = await contract.Read<BigInteger>("nextTokenId");

            BigInteger mintedId = nextId - 1;

            string tokenId = mintedId.ToString();

            ShowError("Mint thành công!" + uri);
            
            return tokenId;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Mint lỗi: " + e);
            ShowError("Mint lỗi: " + e.Message);
            return "failed";
        }
    }

    // ================= LIST =================
    public async Task<string> ListNFT(string tokenId, string priceEth)
    {
        try
        {
            var contract = ThirdwebManager.Instance.SDK.GetContract(contractAddress, contractABI);
            string priceWeiString = Utils.ToWei(priceEth);
            BigInteger priceWei = BigInteger.Parse(priceWeiString);
            string myAddress = await ThirdwebManager.Instance.SDK.wallet.GetAddress();

            bool approved = await contract.Read<bool>("isApprovedForAll", myAddress, contractAddress);
            if (!approved)
            {
                bool confirmed = await WriteAndConfirm(contract, "setApprovalForAll", contractAddress, true);
                if (!confirmed && !await WaitUntilOnChain(() => contract.Read<bool>("isApprovedForAll", myAddress, contractAddress)))
                    throw new System.Exception("Giao dịch approve chưa được xác nhận trên blockchain");
            }

            await WriteAndConfirm(contract, "listItem", tokenId, priceWei);
            return "success";
        }
        catch (System.Exception e)
        {
            Debug.LogError("List lỗi: " + e);
            ShowError("List lỗi: " + e.Message);
            return "failed";
        }
    }
    // ================= BUY =================
    public async Task<string> BuyNFT(string tokenId, string priceEth)
    {
        ShowError("Đang xử lý giao dịch...");
        try
        {
            var contract = ThirdwebManager.Instance.SDK.GetContract(contractAddress, contractABI);

            string buyer = await ThirdwebManager.Instance.SDK.wallet.GetAddress();
            bool confirmed = await WriteAndConfirm(contract, "buyItem", new TransactionRequest() { value = Utils.ToWei(priceEth) }, tokenId);

            // Giao dịch đã gửi vẫn có thể thất bại (ví dụ người khác mua trước), nên phải xem NFT đã về ví mình chưa
            if (!confirmed && !await WaitUntilOnChain(async () => string.Equals(
                    await contract.Read<string>("ownerOf", tokenId), buyer, StringComparison.OrdinalIgnoreCase)))
                throw new System.Exception("Giao dịch mua chưa được xác nhận trên blockchain");

            ShowError("Mua thành công!");
            return "success";
        }
        catch (System.Exception e)
        {
            Debug.LogError("Lỗi chi tiết: " + e.ToString());
            ShowError("Buy lỗi: " + e.Message);
            return "failed";
        }
    }

    public void Logout()
    {
        ThirdwebManager.Instance.SDK.wallet.Disconnect();
        if (walletText != null) walletText.text = "Connect Wallet";
        PlayerPrefs.DeleteAll();
        SceneManager.LoadScene("Login");
    }

    void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Login" || scene.name == "GamePlay")
        {
            GameObject walletObj = GameObject.Find("WalletTextName");
            if (walletObj != null) walletText = walletObj.GetComponent<TextMeshProUGUI>();
            GameObject errorObj = GameObject.Find("Loi");
            if (errorObj != null) error = errorObj.GetComponent<TextMeshProUGUI>();
        }
    }
}
