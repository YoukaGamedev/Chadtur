// ================================================================
// PromotionPanel.cs – Panel pilih promosi pion
//   Tampil saat pion mencapai baris terakhir
// ================================================================

using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PromotionPanel : MonoBehaviour
{
    [Header("Buttons")]
    public Button btnQueen;
    public Button btnRook;
    public Button btnBishop;
    public Button btnKnight;

    [Header("Labels (opsional)")]
    public TMP_Text lblQueen;
    public TMP_Text lblRook;
    public TMP_Text lblBishop;
    public TMP_Text lblKnight;

    private Action<PieceType> callback;

    // ─── Start ───────────────────────────────────────────────────
    private void Start()
    {
        gameObject.SetActive(false);

        btnQueen.onClick.AddListener(() => Choose(PieceType.Queen));
        btnRook.onClick.AddListener(() => Choose(PieceType.Rook));
        btnBishop.onClick.AddListener(() => Choose(PieceType.Bishop));
        btnKnight.onClick.AddListener(() => Choose(PieceType.Knight));

        if (lblQueen  != null) lblQueen.text  = "♕ Ratu";
        if (lblRook   != null) lblRook.text   = "♖ Benteng";
        if (lblBishop != null) lblBishop.text = "♗ Gajah";
        if (lblKnight != null) lblKnight.text = "♘ Kuda";

        // Daftarkan ke GameManager
        var gm = GameManager.Instance;
        if (gm != null)
            gm.OnPromotionRequired += ShowPanel;
    }

    private void OnDestroy()
    {
        var gm = GameManager.Instance;
        if (gm != null)
            gm.OnPromotionRequired -= ShowPanel;
    }

    // ─── Tampilkan panel ──────────────────────────────────────────
    public void ShowPanel(Move move, Action<PieceType> cb)
    {
        callback = cb;
        gameObject.SetActive(true);
    }

    // ─── Pilih tipe promosi ───────────────────────────────────────
    private void Choose(PieceType type)
    {
        gameObject.SetActive(false);
        callback?.Invoke(type);
        callback = null;
    }
}