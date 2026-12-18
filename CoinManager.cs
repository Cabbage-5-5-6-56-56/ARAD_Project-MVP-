using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class CoinManager : MonoBehaviour
{
    public static CoinManager Instance;

    [Header("Coin UI")]
    [SerializeField] private TMP_Text coinText;

    [Header("Scene Settings")]
    [SerializeField] private string winSceneName = "WinScene";

    private int totalCoins;
    private int collectedCoins;
    private bool gameCompleted;

    public int TotalCoins => totalCoins;
    public int CollectedCoins => collectedCoins;
    public int RemainingCoins => totalCoins - collectedCoins;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    //Reset the coin counter
    public void ResetCoins()
    {
        totalCoins = 0;
        collectedCoins = 0;
        gameCompleted = false;

        UpdateUI();
    }

    //Register a newly spawned coin
    public void RegisterCoin()
    {
        if (gameCompleted)
            return;

        totalCoins++;
        UpdateUI();
    }

    //Collect a coin
    public void CollectCoin()
    {
        if (gameCompleted || collectedCoins >= totalCoins)
            return;

        collectedCoins++;
        UpdateUI();

        if (RemainingCoins == 0 && totalCoins > 0)
            CompleteGame();
    }

    //Finish the game
    private void CompleteGame()
    {
        gameCompleted = true;
        SceneManager.LoadScene(winSceneName);
    }

    //Update the coin counter UI
    private void UpdateUI()
    {
        if (coinText == null)
            return;

        coinText.text =
            "Coins: " + collectedCoins + " / " + totalCoins +
            "\nRemaining: " + RemainingCoins;
    }
}
