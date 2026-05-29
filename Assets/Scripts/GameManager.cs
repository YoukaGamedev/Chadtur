// ================================================================
// GameManager.cs – Singleton yang menyimpan state global dan
//                  mengontrol alur permainan
// ================================================================

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // ─── Pengaturan permainan (diset dari menu) ───────────────────
    [HideInInspector] public GameMode    gameMode   = GameMode.VsBot;
    [HideInInspector] public Difficulty  difficulty = Difficulty.Medium;

    // ─── State permainan ──────────────────────────────────────────
    public ChessLogic   Logic  { get; private set; }
    public ChessAI      AI     { get; private set; }

    public bool IsGameOver     { get; private set; }
    public bool IsAIThinking   { get; private set; }

    // ─── Event ───────────────────────────────────────────────────
    public event Action            OnGameStart;
    public event Action<Move>      OnMoveMade;
    public event Action<PieceColor> OnTurnChanged;
    public event Action<PieceColor> OnCheckDetected;
    public event Action<PieceColor> OnCheckmate;
    public event Action             OnStalemate;
    public event Action<Move, Action<PieceType>> OnPromotionRequired;

    // ─── Awake & DontDestroyOnLoad ────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ─── Mulai game (dipanggil saat masuk scene Game) ─────────────
    public void StartGame()
    {
        Logic        = new ChessLogic();
        Logic.SetupStartPosition();
        IsGameOver   = false;
        IsAIThinking = false;

        if (gameMode == GameMode.VsBot)
            AI = new ChessAI(difficulty);

        OnGameStart?.Invoke();
        OnTurnChanged?.Invoke(Logic.currentTurn);
    }

    // ─── Eksekusi gerakan dari BoardVisual ────────────────────────
    public void ExecuteMove(Move move)
    {
        if (IsGameOver || IsAIThinking) return;
        if (Logic == null) return;

        // Cek apakah perlu promosi dan pemain = manusia
        bool isHuman = gameMode == GameMode.TwoPlayer ||
                       Logic.currentTurn == PieceColor.White;

        if (move.isPromotion && isHuman)
        {
            // Minta pemain pilih promosi
            OnPromotionRequired?.Invoke(move, (chosenType) =>
            {
                move.promoteTo = chosenType;
                ApplyAndAdvance(move);
            });
        }
        else
        {
            // Auto Queen untuk AI, atau move non-promosi
            if (move.isPromotion) move.promoteTo = PieceType.Queen;
            ApplyAndAdvance(move);
        }
    }

    private void ApplyAndAdvance(Move move)
    {
        Logic.ApplyMove(move);
        OnMoveMade?.Invoke(move);

        PieceColor justMoved = (Logic.currentTurn == PieceColor.White)
                               ? PieceColor.Black : PieceColor.White;
        PieceColor nowTurn   = Logic.currentTurn;

        // Cek status setelah move
        if (Logic.IsCheckmate(nowTurn))
        {
            IsGameOver = true;
            OnCheckmate?.Invoke(justMoved);
            return;
        }
        if (Logic.IsStalemate(nowTurn))
        {
            IsGameOver = true;
            OnStalemate?.Invoke();
            return;
        }
        if (Logic.IsInCheck(nowTurn))
            OnCheckDetected?.Invoke(nowTurn);

        OnTurnChanged?.Invoke(nowTurn);

        // Giliran AI jika mode VsBot dan sekarang giliran hitam
        if (gameMode == GameMode.VsBot && nowTurn == PieceColor.Black)
            StartCoroutine(AITurn());
    }

    // ─── Coroutine untuk giliran AI (delay agar tidak freeze) ─────
    private IEnumerator AITurn()
    {
        IsAIThinking = true;
        yield return new WaitForSeconds(0.4f); // sedikit delay agar terasa natural

        Move aiMove = AI.GetBestMove(Logic);
        IsAIThinking = false;
        ExecuteMove(aiMove);
    }

    // ─── Kembali ke menu ──────────────────────────────────────────
    public void BackToMenu()
    {
        SceneManager.LoadScene(0); // index 0 = MainMenu
    }

    // ─── Restart game ─────────────────────────────────────────────
    public void RestartGame()
    {
        StartGame();
    }
}