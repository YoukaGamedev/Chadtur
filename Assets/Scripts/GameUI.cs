// ================================================================
// GameUI.cs – In-Game UI + Audio System
// ================================================================

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class GameUI : MonoBehaviour
{
    [Header("Turn Indicator")]
    public TMP_Text txtTurnIndicator;
    public Image turnColorIndicator;

    [Header("Status Text")]
    public TMP_Text txtStatus;

    [Header("Game Over Panel")]
    public GameObject gameOverPanel;
    public TMP_Text txtGameOverTitle;
    public TMP_Text txtGameOverMessage;

    [Header("Buttons")]
    public Button btnBackToMenu;
    public Button btnRestart;
    public Button btnBackInGame;

    [Header("Thinking Indicator")]
    public GameObject thinkingIndicator;

    // ─── AUDIO ───────────────────────────────────────────────────
    [Header("Audio Sources")]
    public AudioSource sfxSource;
    public AudioSource ambienceSource;

    [Header("Gameplay SFX")]
    public AudioClip moveSFX;
    public AudioClip captureSFX;
    public AudioClip checkSFX;
    public AudioClip winSFX;
    public AudioClip loseSFX;
    public AudioClip drawSFX;
    public AudioClip pieceSelectSFX;
    public AudioClip illegalMoveSFX;

    [Header("UI SFX")]
    public AudioClip buttonClickSFX;
    public AudioClip buttonHoverSFX;

    [Header("Background Ambience")]
    public AudioClip ambienceClip;

    [Range(0f, 1f)]
    public float sfxVolume = 1f;

    [Range(0f, 1f)]
    public float ambienceVolume = 0.4f;

    // ─── Colors ──────────────────────────────────────────────────
    [Header("Colors")]
    public Color whitePlayerColor =
        new Color(0.95f, 0.93f, 0.85f);

    public Color blackPlayerColor =
        new Color(0.15f, 0.12f, 0.10f);

    // ─── Start ───────────────────────────────────────────────────
    private void Start()
    {
        gameOverPanel.SetActive(false);

        if (thinkingIndicator != null)
            thinkingIndicator.SetActive(false);

        var gm = GameManager.Instance;
        if (gm == null) return;

        gm.OnTurnChanged += UpdateTurnUI;
        gm.OnCheckDetected += OnCheck;
        gm.OnCheckmate += OnCheckmate;
        gm.OnStalemate += OnStalemate;
        gm.OnMoveMade += OnMoveMade;

        // Button listeners
        btnBackToMenu.onClick.AddListener(() =>
        {
            PlayButtonClick();
            gm.BackToMenu();
        });

        btnRestart.onClick.AddListener(() =>
        {
            PlayButtonClick();

            gameOverPanel.SetActive(false);
            gm.RestartGame();
        });

        if (btnBackInGame != null)
        {
            btnBackInGame.onClick.AddListener(() =>
            {
                PlayButtonClick();
                gm.BackToMenu();
            });
        }

        // Hover SFX
        SetupButtonHover(btnBackToMenu);
        SetupButtonHover(btnRestart);
        SetupButtonHover(btnBackInGame);

        // Background ambience
        PlayAmbience();

        if (txtStatus != null)
            txtStatus.text = "";
    }

    private void OnDestroy()
    {
        var gm = GameManager.Instance;

        if (gm == null) return;

        gm.OnTurnChanged -= UpdateTurnUI;
        gm.OnCheckDetected -= OnCheck;
        gm.OnCheckmate -= OnCheckmate;
        gm.OnStalemate -= OnStalemate;
        gm.OnMoveMade -= OnMoveMade;
    }

    // ─── Turn UI ─────────────────────────────────────────────────
    private void UpdateTurnUI(PieceColor turn)
    {
        bool isWhite = (turn == PieceColor.White);

        if (txtTurnIndicator != null)
        {
            string who = "";

            if (GameManager.Instance.gameMode == GameMode.VsBot)
            {
                who = isWhite
                    ? "Your Turn (White)"
                    : "AI's Turn (Black)";
            }
            else
            {
                who = isWhite
                    ? "Player 1's Turn (White)"
                    : "Player 2's Turn (Black)";
            }

            txtTurnIndicator.text = who;
        }

        if (turnColorIndicator != null)
        {
            turnColorIndicator.color =
                isWhite
                ? whitePlayerColor
                : blackPlayerColor;
        }

        if (txtStatus != null)
            txtStatus.text = "";

        UpdateThinkingIndicator();
    }

    // ─── Move Callback ───────────────────────────────────────────
    private void OnMoveMade(Move move)
    {
        var logic = GameManager.Instance.Logic;

        bool isCapture =
            !logic.board[move.toRow, move.toCol].IsEmpty ||
            move.isEnPassant;

        if (isCapture)
            PlaySFX(captureSFX);
        else
            PlaySFX(moveSFX);

        UpdateThinkingIndicator();
    }

    // ─── Check ───────────────────────────────────────────────────
    private void OnCheck(PieceColor colorInCheck)
    {
        if (txtStatus == null) return;

        txtStatus.text = "⚠ CHECK!";
        txtStatus.color = Color.red;

        PlaySFX(checkSFX);
    }

    // ─── Checkmate ───────────────────────────────────────────────
    private void OnCheckmate(PieceColor winner)
    {
        gameOverPanel.SetActive(true);

        txtGameOverTitle.text = "♟ CHECKMATE!";

        bool whiteWon = (winner == PieceColor.White);

        if (GameManager.Instance.gameMode == GameMode.VsBot)
        {
            bool playerWon = whiteWon;

            txtGameOverMessage.text =
                playerWon ? "You Win!" : "Bot Wins!";

            if (playerWon)
                PlaySFX(winSFX);
            else
                PlaySFX(loseSFX);
        }
        else
        {
            txtGameOverMessage.text =
                whiteWon
                ? "Player 1 (White) Wins!"
                : "Player 2 (Black) Wins!";

            PlaySFX(winSFX);
        }
    }

    // ─── Draw ────────────────────────────────────────────────────
    private void OnStalemate()
    {
        gameOverPanel.SetActive(true);

        txtGameOverTitle.text = "DRAW (STALEMATE)";
        txtGameOverMessage.text =
            "No legal moves. Game is a draw!";

        PlaySFX(drawSFX);
    }

    // ─── Thinking Indicator ─────────────────────────────────────
    private void UpdateThinkingIndicator()
    {
        if (thinkingIndicator == null) return;

        var gm = GameManager.Instance;

        thinkingIndicator.SetActive(
            gm != null && gm.IsAIThinking
        );
    }

    private void Update()
    {
        var gm = GameManager.Instance;

        if (thinkingIndicator != null && gm != null)
        {
            thinkingIndicator.SetActive(gm.IsAIThinking);
        }
    }

    // ─── AUDIO SYSTEM ────────────────────────────────────────────

    private void PlaySFX(AudioClip clip)
    {
        if (sfxSource == null || clip == null)
            return;

        sfxSource.PlayOneShot(clip, sfxVolume);
    }

    private void PlayButtonClick()
    {
        PlaySFX(buttonClickSFX);
    }

    public void PlayPieceSelect()
    {
        PlaySFX(pieceSelectSFX);
    }

    public void PlayIllegalMove()
    {
        PlaySFX(illegalMoveSFX);
    }

    private void PlayAmbience()
    {
        if (ambienceSource == null || ambienceClip == null)
            return;

        ambienceSource.clip = ambienceClip;
        ambienceSource.volume = ambienceVolume;
        ambienceSource.loop = true;

        ambienceSource.Play();
    }

    // ─── Hover SFX ───────────────────────────────────────────────
    private void SetupButtonHover(Button button)
    {
        if (button == null) return;

        EventTrigger trigger =
            button.gameObject.GetComponent<EventTrigger>();

        if (trigger == null)
        {
            trigger =
                button.gameObject.AddComponent<EventTrigger>();
        }

        EventTrigger.Entry entry =
            new EventTrigger.Entry();

        entry.eventID = EventTriggerType.PointerEnter;

        entry.callback.AddListener((data) =>
        {
            PlaySFX(buttonHoverSFX);
        });

        trigger.triggers.Add(entry);
    }
}