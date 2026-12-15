using UnityEngine;

public class OxygenSystem : MonoBehaviour
{
    [SerializeField] private float maxOxygen = 100f;
    [Tooltip("Oxygen lost per second on Easy.")]
    [SerializeField] private float easyDrainPerSecond = 0.5f;
    [Tooltip("Oxygen lost per second on Hard.")]
    [SerializeField] private float hardDrainPerSecond = 1f;

    [Header("Low Oxygen Alarm")]
    [Tooltip("Alarm beeps below this percentage of oxygen.")]
    [SerializeField, Range(0f, 100f)] private float alarmBelowPercent = 20f;
    [SerializeField] private float alarmInterval = 2.5f;

    private float currentOxygen;
    private bool gameEnded;
    private float alarmTimer;

    private float DrainPerSecond =>
        GameSettings.CurrentDifficulty == Difficulty.Hard ? hardDrainPerSecond : easyDrainPerSecond;

    private void Start()
    {
        currentOxygen = maxOxygen;
        UpdateOxygenUI();
    }

    private void Update()
    {
        if (gameEnded)
            return;

        currentOxygen = Mathf.Max(currentOxygen - DrainPerSecond * Time.deltaTime, 0f);
        UpdateOxygenUI();
        UpdateAlarm();

        if (currentOxygen <= 0f)
            GameOver("Your oxygen ran out.");
    }

    private void UpdateAlarm()
    {
        if (currentOxygen / maxOxygen * 100f > alarmBelowPercent)
        {
            alarmTimer = 0f;
            return;
        }

        alarmTimer -= Time.deltaTime;
        if (alarmTimer <= 0f)
        {
            AudioManager.Play(Sfx.OxygenWarning, 0.7f);
            alarmTimer = alarmInterval;
        }
    }

    // returns false if oxygen is already full or the game is over
    public bool AddOxygen(float amount)
    {
        if (gameEnded || currentOxygen >= maxOxygen)
            return false;

        currentOxygen = Mathf.Min(currentOxygen + amount, maxOxygen);
        UpdateOxygenUI();
        return true;
    }

    private void UpdateOxygenUI()
    {
        if (GameUI.Instance != null)
            GameUI.Instance.SetOxygen(currentOxygen, maxOxygen);
    }

    public void GameOver(string reason)
    {
        if (gameEnded)
            return;

        gameEnded = true;
        if (GameUI.Instance != null)
            GameUI.Instance.ShowGameOver(reason);
    }

    public void WinGame()
    {
        if (gameEnded)
            return;

        gameEnded = true;
        if (GameUI.Instance != null)
            GameUI.Instance.ShowWin();
    }
}
