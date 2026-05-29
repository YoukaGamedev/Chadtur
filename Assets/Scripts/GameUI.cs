// ================================================================
// GameUI.cs – In-Game UI:
//   - Indikator giliran
//   - Panel skak / checkmate / stalemate
//   - Tombol Back to Menu & Restart
// ================================================================

using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameUI : MonoBehaviour
{
    [Header("Turn Indicator")]
    public TMP_Text txtTurnIndicator;
    public Image    turnColorIndicator; // kotak kecil berwarna

    [Header("Status Text")]
    public TMP_Text txtStatus; // pesan check/checkmate/dll

    [Header("Game Over Panel")]
    public GameObject gameOverPanel;
    public TMP_Text   txtGameOverTitle;
    public TMP_Text   txtGameOverMessage;

    [Header("Buttons")]
    public Button btnBackToMenu;
    public Button btnRestart;
    public Button btnBackInGame; // tombol di pojok layar (selalu terlihat)

    [Header("Thinking Indicator")]
    public GameObject thinkingIndicator; // "Bot sedang berpikir..."

    // ─── Colors ──────────────────────────────────────────────────
    [Header("Colors")]
    public Color whitePlayerColor = new Color(0.95f, 0.93f, 0.85f);
    public Color blackPlayerColor = new Color(0.15f, 0.12f, 0.10f);

    // ─── Start ───────────────────────────────────────────────────
    private void Start()
    {
        gameOverPanel.SetActive(false);
        if (thinkingIndicator != null)
            thinkingIndicator.SetActive(false);

        var gm = GameManager.Instance;
        if (gm == null) return;

        gm.OnTurnChanged   += UpdateTurnUI;
        gm.OnCheckDetected += OnCheck;
        gm.OnCheckmate     += OnCheckmate;
        gm.OnStalemate     += OnStalemate;
        gm.OnMoveMade      += (_) => UpdateThinkingIndicator();

        btnBackToMenu.onClick.AddListener(() => gm.BackToMenu());
        btnRestart.onClick.AddListener(() =>
        {
            gameOverPanel.SetActive(false);
            gm.RestartGame();
        });
        if (btnBackInGame != null)
            btnBackInGame.onClick.AddListener(() => gm.BackToMenu());

        if (txtStatus != null) txtStatus.text = "";
    }

    private void OnDestroy()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        gm.OnTurnChanged   -= UpdateTurnUI;
        gm.OnCheckDetected -= OnCheck;
        gm.OnCheckmate     -= OnCheckmate;
        gm.OnStalemate     -= OnStalemate;
    }

    // ─── Update indikator giliran ─────────────────────────────────
    private void UpdateTurnUI(PieceColor turn)
    {
        bool isWhite = (turn == PieceColor.White);

        if (txtTurnIndicator != null)
        {
            string who = "";
            if (GameManager.Instance.gameMode == GameMode.VsBot)
                who = isWhite ? "Giliran Anda (Putih)" : "Giliran Bot (Hitam)";
            else
                who = isWhite ? "Giliran Pemain 1 (Putih)" : "Giliran Pemain 2 (Hitam)";

            txtTurnIndicator.text = who;
        }

        if (turnColorIndicator != null)
            turnColorIndicator.color = isWhite ? whitePlayerColor : blackPlayerColor;

        if (txtStatus != null) txtStatus.text = "";

        UpdateThinkingIndicator();
    }

    // ─── Cek skak ─────────────────────────────────────────────────
    private void OnCheck(PieceColor colorInCheck)
    {
        if (txtStatus == null) return;
        txtStatus.text  = "⚠ SKAK!";
        txtStatus.color = Color.red;
    }

    // ─── Checkmate ────────────────────────────────────────────────
    private void OnCheckmate(PieceColor winner)
    {
        gameOverPanel.SetActive(true);
        txtGameOverTitle.text = "♟ SKAK MAT!";

        bool whiteWon = (winner == PieceColor.White);
        if (GameManager.Instance.gameMode == GameMode.VsBot)
            txtGameOverMessage.text = whiteWon ? "🎉 Anda Menang!" : "Bot Menang!";
        else
            txtGameOverMessage.text = whiteWon ? "Pemain 1 (Putih) Menang!" : "Pemain 2 (Hitam) Menang!";
    }

    // ─── Stalemate / Seri ─────────────────────────────────────────
    private void OnStalemate()
    {
        gameOverPanel.SetActive(true);
        txtGameOverTitle.text   = "🤝 SERI (STALEMATE)";
        txtGameOverMessage.text = "Tidak ada gerakan legal. Permainan seri!";
    }

    // ─── Thinking indicator ───────────────────────────────────────
    private void UpdateThinkingIndicator()
    {
        if (thinkingIndicator == null) return;
        var gm = GameManager.Instance;
        thinkingIndicator.SetActive(gm != null && gm.IsAIThinking);
    }

    private void Update()
    {
        // Update thinking indicator setiap frame karena AI berjalan async
        var gm = GameManager.Instance;
        if (thinkingIndicator != null && gm != null)
            thinkingIndicator.SetActive(gm.IsAIThinking);
    }
}
