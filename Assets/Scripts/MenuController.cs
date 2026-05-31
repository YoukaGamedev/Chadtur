// ================================================================
// MenuController.cs – Main Menu + Audio
// ================================================================

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;

public class MenuController : MonoBehaviour
{
    [Header("Mode Buttons")]
    public Button btn2Player;
    public Button btnVsBot;

    [Header("Difficulty Panel")]
    public GameObject difficultyPanel;
    public Button btnEasy;
    public Button btnMedium;
    public Button btnHard;

    [Header("Play Button")]
    public Button btnPlay;

    [Header("Quit Button")]
    public Button btnQuit;

    [Header("Title & Info")]
    public TMP_Text txtSelectedMode;
    public TMP_Text txtSelectedDifficulty;

    [Header("Button Colors")]
    public Color activeColor = new Color(0.25f, 0.65f, 0.95f);
    public Color inactiveColor = new Color(0.3f, 0.3f, 0.3f);

    // ─── AUDIO ───────────────────────────────────────────────────
    [Header("Audio")]
    public AudioSource sfxSource;
    public AudioSource musicSource;

    public AudioClip buttonClickSFX;
    public AudioClip buttonHoverSFX;
    public AudioClip backgroundMusic;
    public AudioClip switchSFX;

    [Range(0f, 1f)]
    public float musicVolume = 0.5f;

    [Range(0f, 1f)]
    public float sfxVolume = 1f;

    // ─── State ───────────────────────────────────────────────────
    private GameMode selectedMode = GameMode.VsBot;
    private Difficulty selectedDiff = Difficulty.Medium;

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

        if (btnQuit != null)
            btnQuit.onClick.AddListener(QuitGame);

        // Tambahkan sound ke semua button
        SetupButtonAudio(btn2Player);
        SetupButtonAudio(btnVsBot);

        SetupButtonAudio(btnEasy);
        SetupButtonAudio(btnMedium);
        SetupButtonAudio(btnHard);

        SetupButtonAudio(btnPlay);
        SetupButtonAudio(btnQuit);

        // Play background music
        PlayBackgroundMusic();

        // Default state
        SetMode(GameMode.VsBot);
        SetDifficulty(Difficulty.Easy);
    }

    // ─── Mode ────────────────────────────────────────────────────
    private void SetMode(GameMode mode)
    {
        PlaySwitchSound();

        selectedMode = mode;
        GameManager.Instance.gameMode = mode;

        UpdateButtonColor(btn2Player, mode == GameMode.TwoPlayer);
        UpdateButtonColor(btnVsBot, mode == GameMode.VsBot);

        difficultyPanel.SetActive(mode == GameMode.VsBot);

        if (txtSelectedMode != null)
        {
            txtSelectedMode.text =
                (mode == GameMode.TwoPlayer)
                ? "Mode: 2 Player (Local)"
                : "Mode: vs Bot";
        }
    }

    // ─── Difficulty ──────────────────────────────────────────────
    private void SetDifficulty(Difficulty diff)
    {
        PlaySwitchSound();

        selectedDiff = diff;
        GameManager.Instance.difficulty = diff;

        UpdateButtonColor(btnEasy, diff == Difficulty.Easy);
        UpdateButtonColor(btnMedium, diff == Difficulty.Medium);
        UpdateButtonColor(btnHard, diff == Difficulty.Hard);

        if (txtSelectedDifficulty != null)
        {
            txtSelectedDifficulty.text =
                "Difficulty: " + diff.ToString();
        }
    }

    // ─── Start Game ──────────────────────────────────────────────
    private void StartGame()
    {
        PlayClickSound();

        SceneManager.LoadScene(1);
    }

    // ─── Quit Game ───────────────────────────────────────────────
    private void QuitGame()
    {
        PlayClickSound();

        Debug.Log("Quit Game");

        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }

    // ─── Button Visual ───────────────────────────────────────────
    private void UpdateButtonColor(Button btn, bool active)
    {
        var img = btn.GetComponent<Image>();

        if (img != null)
            img.color = active
                ? activeColor
                : inactiveColor;
    }

    // ─── AUDIO SYSTEM ────────────────────────────────────────────

    private void PlayClickSound()
    {
        if (sfxSource != null && buttonClickSFX != null)
        {
            sfxSource.PlayOneShot(buttonClickSFX, sfxVolume);
        }
    }

    private void PlayHoverSound()
    {
        if (sfxSource != null && buttonHoverSFX != null)
        {
            sfxSource.PlayOneShot(buttonHoverSFX, sfxVolume);
        }
    }

    private void PlayBackgroundMusic()
    {
        if (musicSource == null || backgroundMusic == null)
            return;

        musicSource.clip = backgroundMusic;
        musicSource.volume = musicVolume;
        musicSource.loop = true;
        musicSource.Play();
    }

    // Tambahkan hover sound ke button
    private void SetupButtonAudio(Button button)
    {
        if (button == null) return;

        // Hover Sound
        EventTrigger trigger =
            button.gameObject.GetComponent<EventTrigger>();

        if (trigger == null)
            trigger = button.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry entry =
            new EventTrigger.Entry();

        entry.eventID = EventTriggerType.PointerEnter;

        entry.callback.AddListener((data) =>
        {
            PlayHoverSound();
        });

        trigger.triggers.Add(entry);
    }

    private void PlaySwitchSound()
    {
        if (sfxSource != null && switchSFX != null)
        {
            sfxSource.PlayOneShot(switchSFX, sfxVolume);
        }
    }
}