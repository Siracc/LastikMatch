using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum GameState { Playing, RoundEnd, GameOver }
    public GameState currentState = GameState.Playing;

    [Header("Ayarlar")]
    [SerializeField] private int roundsToWin = 2; // Best of 3 (2 tur alan kazanır)

    [Header("Skorlar")]
    public int player1Score = 0;
    public int player2Score = 0;

    [Header("UI Referansları (Boş bırakılırsa kod otomatik bulur)")]
    public TMP_Text player1ScoreText;
    public TMP_Text player2ScoreText;

    [Header("Bölgeler (Boş bırakılırsa kod otomatik bulur)")]
    public ZoneTrigger player1Zone;
    public ZoneTrigger player2Zone;

    private readonly List<BallController> cachedBalls = new List<BallController>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        AutoFindZones();
        AutoFindScoreTexts();
        CacheInitialBalls();
        StartNewMatch();
    }

    public void RegisterBall(BallController ball)
    {
        if (!cachedBalls.Contains(ball))
        {
            cachedBalls.Add(ball);
        }
    }

    private void CacheInitialBalls()
    {
        BallController[] balls = FindObjectsByType<BallController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var ball in balls)
        {
            RegisterBall(ball);
        }
    }

    private void AutoFindZones()
    {
        if (player1Zone != null && player2Zone != null) return;

        ZoneTrigger[] zones = FindObjectsByType<ZoneTrigger>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var zone in zones)
        {
            if (zone.areaOwner == BallOwner.Player1) player1Zone = zone;
            if (zone.areaOwner == BallOwner.Player2) player2Zone = zone;
        }
    }

    private void AutoFindScoreTexts()
    {
        if (!player1ScoreText)
        {
            GameObject p1Obj = GameObject.Find("Player1Score");
            if (p1Obj != null) player1ScoreText = p1Obj.GetComponent<TMP_Text>();
        }
        if (!player2ScoreText)
        {
            GameObject p2Obj = GameObject.Find("Player2Score");
            if (p2Obj != null) player2ScoreText = p2Obj.GetComponent<TMP_Text>();
        }
    }

    public void UpdateScoreUI()
    {
        AutoFindScoreTexts();
        if (player1ScoreText != null) player1ScoreText.text = player1Score.ToString();
        if (player2ScoreText != null) player2ScoreText.text = player2Score.ToString();
    }

    public void StartNewMatch()
    {
        player1Score = 0;
        player2Score = 0;
        UpdateScoreUI();
        StartNewRound();
    }

    public void StartNewRound()
    {
        currentState = GameState.Playing;
        Debug.Log("YENİ TUR BAŞLADI!");

        ResetAllBalls();
        UpdateScoreUI();
    }

    private void ResetAllBalls()
    {
        if (cachedBalls.Count == 0) CacheInitialBalls();

        foreach (var ball in cachedBalls)
        {
            if (ball != null)
            {
                ball.ResetToInitialPosition();
                ball.CheckZoneStatus();
            }
        }
    }

    public bool IsGamePlaying()
    {
        return currentState == GameState.Playing;
    }

    public void CheckRoundOver()
    {
        if (currentState != GameState.Playing) return;

        if (cachedBalls.Count == 0) CacheInitialBalls();
        if (cachedBalls.Count == 0) return;

        int p1BallCount = 0;
        int p2BallCount = 0;

        foreach (var ball in cachedBalls)
        {
            if (ball != null)
            {
                if (ball.currentZoneOwner == BallOwner.Player1) p1BallCount++;
                else if (ball.currentZoneOwner == BallOwner.Player2) p2BallCount++;
            }
        }

        if (p1BallCount == 0 && p2BallCount > 0)
        {
            OnRoundWon(BallOwner.Player1);
        }
        else if (p2BallCount == 0 && p1BallCount > 0)
        {
            OnRoundWon(BallOwner.Player2);
        }
    }

    private void OnRoundWon(BallOwner winner)
    {
        currentState = GameState.RoundEnd;

        if (winner == BallOwner.Player1)
        {
            player1Score++;
            Debug.Log($"🏆 TURU PLAYER 1 KAZANDI! Toplam Skor: P1 ({player1Score}) - P2 ({player2Score})");
        }
        else
        {
            player2Score++;
            Debug.Log($"🏆 TURU PLAYER 2 KAZANDI! Toplam Skor: P1 ({player1Score}) - P2 ({player2Score})");
        }

        UpdateScoreUI();

        if (player1Score >= roundsToWin || player2Score >= roundsToWin)
        {
            currentState = GameState.GameOver;
            BallOwner matchWinner = (player1Score >= roundsToWin) ? BallOwner.Player1 : BallOwner.Player2;
            Debug.Log($"🎉🎉🎉 MAÇ BİTTİ! MAÇIN KAZANANI: {matchWinner} 🎉🎉🎉");
        }
        else
        {
            Invoke(nameof(StartNewRound), 2f);
        }
    }
}

