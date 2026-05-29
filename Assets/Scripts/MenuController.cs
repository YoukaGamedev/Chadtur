// ================================================================
// MenuController.cs – Kontrol Main Menu:
//   - Toggle mode (2 Player / Vs Bot)
//   - Pilih difficulty (Easy / Medium / Hard)
//   - Tombol Play
// ================================================================

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class MenuController : MonoBehaviour
{
    [Header("Mode Buttons")]
    public Button  btn2Player;
    public Button  btnVsBot;

    [Header("Difficulty Panel")]
    public GameObject difficultyPanel;
    public Button     btnEasy;
    public Button     btnMedium;
    public Button     btnHard;

    [Header("Play Button")]
    public Button     btnPlay;

    [Header("Title & Info")]
    public TMP_Text   txtSelectedMode;
    public TMP_Text   txtSelectedDifficulty;

    [Header("Button Colors")]
    public Color activeColor   = new Color(0.25f, 0.65f, 0.95f);
    public Color inactiveColor = new Color(0.3f,  0.3f,  0.3f);

    // ─── State ───────────────────────────────────────────────────
    private GameMode   selectedMode  = GameMode.VsBot;
    private Difficulty selectedDiff  = Difficulty.Medium;

    // ─── Start ───────────────────────────────────────────────────
    private void Start()
    {
        // Pastikan GameManager ada
        if (GameManager.Instance == null)
        {
            var go = new GameObject("GameManager");
            go.AddComponent<GameManager>();
        }

        // Setup listeners
        btn2Player.onClick.AddListener(() => SetMode(GameMode.TwoPlayer));
        btnVsBot.onClick.AddListener(() => SetMode(GameMode.VsBot));

        btnEasy.onClick.AddListener(() => SetDifficulty(Difficulty.Easy));
        btnMedium.onClick.AddListener(() => SetDifficulty(Difficulty.Medium));
        btnHard.onClick.AddListener(() => SetDifficulty(Difficulty.Hard));

        btnPlay.onClick.AddListener(StartGame);

        // Default state
        SetMode(GameMode.VsBot);
        SetDifficulty(Difficulty.Medium);
    }

    // ─── Set Mode ─────────────────────────────────────────────────
    private void SetMode(GameMode mode)
    {
        selectedMode = mode;
        GameManager.Instance.gameMode = mode;

        UpdateButtonColor(btn2Player, mode == GameMode.TwoPlayer);
        UpdateButtonColor(btnVsBot,   mode == GameMode.VsBot);

        difficultyPanel.SetActive(mode == GameMode.VsBot);

        if (txtSelectedMode != null)
            txtSelectedMode.text = (mode == GameMode.TwoPlayer)
                ? "Mode: 2 Player (Local)"
                : "Mode: vs Bot";
    }

    // ─── Set Difficulty ───────────────────────────────────────────
    private void SetDifficulty(Difficulty diff)
    {
        selectedDiff = diff;
        GameManager.Instance.difficulty = diff;

        UpdateButtonColor(btnEasy,   diff == Difficulty.Easy);
        UpdateButtonColor(btnMedium, diff == Difficulty.Medium);
        UpdateButtonColor(btnHard,   diff == Difficulty.Hard);

        if (txtSelectedDifficulty != null)
            txtSelectedDifficulty.text = "Difficulty: " + diff.ToString();
    }

    // ─── Mulai Game ───────────────────────────────────────────────
    private void StartGame()
    {
        SceneManager.LoadScene(1); // index 1 = Game scene
    }

    // ─── Helper visual tombol ─────────────────────────────────────
    private void UpdateButtonColor(Button btn, bool active)
    {
        var img = btn.GetComponent<Image>();
        if (img != null)
            img.color = active ? activeColor : inactiveColor;
    }
}