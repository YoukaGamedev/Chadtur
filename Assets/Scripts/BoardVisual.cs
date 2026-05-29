// ================================================================
// BoardVisual.cs – Rendering papan catur 2D dan input handler
//                  menggunakan SpriteRenderer + TextMeshPro
// ================================================================

using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class BoardVisual : MonoBehaviour
{
    // ─── Inspector References ─────────────────────────────────────
    [Header("Colors")]
    public Color lightSquareColor = new Color(0.93f, 0.85f, 0.70f);
    public Color darkSquareColor  = new Color(0.58f, 0.40f, 0.27f);
    public Color highlightColor   = new Color(0.25f, 0.85f, 0.25f, 0.6f);
    public Color selectedColor    = new Color(0.25f, 0.55f, 0.95f, 0.7f);
    public Color checkColor       = new Color(0.95f, 0.15f, 0.15f, 0.7f);
    public Color lastMoveColor    = new Color(0.95f, 0.85f, 0.20f, 0.5f);

    [Header("Piece Appearance")]
    public TMP_FontAsset pieceFont;          // Opsional: font chess symbol
    public float         squareSize  = 1f;
    public float         fontSize    = 70f;

    // ─── Runtime Fields ───────────────────────────────────────────
    private GameObject[,]    squares    = new GameObject[8, 8];
    private SpriteRenderer[,] squareSR  = new SpriteRenderer[8, 8];
    private GameObject[,]    highlights = new GameObject[8, 8];
    private GameObject[,]    pieces     = new GameObject[8, 8];

    private int      selectedRow = -1, selectedCol = -1;
    private List<Move> legalMoves = new List<Move>();
    private Move     lastMove;
    private bool     lastMoveValid = false;

    // ─── Symbol pion (Unicode chess) ─────────────────────────────
    // putih: ♔♕♖♗♘♙   hitam: ♚♛♜♝♞♟
    // Jika font tidak support, gunakan huruf: K Q R B N P
    private static readonly string[] WhiteSymbols = { "?", "p", "n", "b", "r", "k", "q" };
    private static readonly string[] BlackSymbols = { "?", "o", "m", "v", "t", "l", "w" };

    // Symbol Unicode (gunakan jika font support)
    private static readonly string[] WhiteUnicode = { "?", "♙", "♘", "♗", "♖", "♕", "♔" };
    private static readonly string[] BlackUnicode = { "?", "♟", "♞", "♝", "♜", "♛", "♚" };

    public bool useUnicodeSymbols = false; // Ganti true jika font support

    // ─── Start ───────────────────────────────────────────────────
    private void Start()
    {
        BuildBoard();
        var gm = GameManager.Instance;
        if (gm == null) return;

        gm.OnGameStart      += RefreshBoard;
        gm.OnMoveMade       += OnMoveMade;
        gm.OnCheckDetected  += OnCheck;
        gm.OnCheckmate      += (c) => { };
        gm.OnStalemate      += () => { };

        gm.StartGame();
    }

    private void OnDestroy()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        gm.OnGameStart     -= RefreshBoard;
        gm.OnMoveMade      -= OnMoveMade;
        gm.OnCheckDetected -= OnCheck;
    }

    // ─── Bangun Papan ─────────────────────────────────────────────
    private void BuildBoard()
    {
        // Parent untuk squares
        var squareParent = new GameObject("Squares");
        squareParent.transform.SetParent(transform);

        var highlightParent = new GameObject("Highlights");
        highlightParent.transform.SetParent(transform);

        var pieceParent = new GameObject("Pieces");
        pieceParent.transform.SetParent(transform);

        for (int r = 0; r < 8; r++)
        {
            for (int c = 0; c < 8; c++)
            {
                Vector3 pos = BoardToWorld(r, c);

                // ── Square ──
                var sq = new GameObject($"Sq_{r}_{c}");
                sq.transform.SetParent(squareParent.transform);
                sq.transform.position = pos;

                var sr = sq.AddComponent<SpriteRenderer>();
                sr.sprite = CreateSquareSprite();
                sr.color  = ((r + c) % 2 == 0) ? darkSquareColor : lightSquareColor;
                sr.sortingOrder = 0;

                squares[r, c]   = sq;
                squareSR[r, c]  = sr;

                // ── Highlight overlay ──
                var hl = new GameObject($"Hl_{r}_{c}");
                hl.transform.SetParent(highlightParent.transform);
                hl.transform.position = new Vector3(pos.x, pos.y, -0.05f);

                var hlSR = hl.AddComponent<SpriteRenderer>();
                hlSR.sprite       = CreateSquareSprite();
                hlSR.color        = Color.clear;
                hlSR.sortingOrder = 1;

                highlights[r, c] = hl;

                // ── Piece (TextMeshPro 3D) ──
                var pc = new GameObject($"Pc_{r}_{c}");
                pc.transform.SetParent(pieceParent.transform);
                pc.transform.position = new Vector3(pos.x, pos.y, -0.1f);

                var tmp = pc.AddComponent<TextMeshPro>();
                tmp.alignment   = TextAlignmentOptions.Center;
                tmp.fontSize    = fontSize;
                tmp.sortingOrder = 2;
                if (pieceFont != null) tmp.font = pieceFont;

                pieces[r, c] = pc;
            }
        }
    }

    // ─── Update Input ─────────────────────────────────────────────
    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.IsGameOver || gm.IsAIThinking) return;

        if (Input.GetMouseButtonDown(0))
        {
            Vector3 wp = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            int col    = Mathf.FloorToInt(wp.x + 4f);
            int row    = Mathf.FloorToInt(wp.y + 4f);

            if (gm.Logic.InBounds(row, col))
                HandleClick(row, col);
        }
    }

    // ─── Handle klik pada kotak ───────────────────────────────────
    private void HandleClick(int row, int col)
    {
        var gm    = GameManager.Instance;
        var logic = gm.Logic;

        if (selectedRow == -1)
        {
            // Tidak ada bidak dipilih
            TrySelectPiece(row, col, logic);
        }
        else
        {
            // Ada bidak terpilih – coba lakukan move
            Move? foundMove = FindMove(row, col);
            if (foundMove.HasValue)
            {
                ClearHighlights();
                selectedRow = -1; selectedCol = -1;
                legalMoves.Clear();
                gm.ExecuteMove(foundMove.Value);
            }
            else
            {
                // Klik ke bidak lain milik sendiri
                ClearHighlights();
                selectedRow = -1; selectedCol = -1;
                legalMoves.Clear();
                TrySelectPiece(row, col, logic);
            }
        }
    }

    private void TrySelectPiece(int row, int col, ChessLogic logic)
    {
        var piece = logic.board[row, col];
        if (piece.IsEmpty || piece.color != logic.currentTurn) return;

        selectedRow = row;
        selectedCol = col;
        legalMoves  = logic.GetLegalMoves(row, col);

        ShowHighlights();
    }

    private Move? FindMove(int row, int col)
    {
        foreach (var m in legalMoves)
            if (m.toRow == row && m.toCol == col)
                return m;
        return null;
    }

    // ─── Highlight ───────────────────────────────────────────────
    private void ShowHighlights()
    {
        ClearHighlights();

        // Kotak terpilih
        SetHighlight(selectedRow, selectedCol, selectedColor);

        // Gerakan yang valid
        foreach (var m in legalMoves)
        {
            var gm = GameManager.Instance;
            bool isCapture = !gm.Logic.board[m.toRow, m.toCol].IsEmpty || m.isEnPassant;
            if (isCapture)
                SetHighlight(m.toRow, m.toCol, new Color(0.9f, 0.2f, 0.2f, 0.55f));
            else
                SetHighlight(m.toRow, m.toCol, highlightColor);
        }

        // Last move
        if (lastMoveValid)
        {
            SetHighlight(lastMove.fromRow, lastMove.fromCol, lastMoveColor);
            SetHighlight(lastMove.toRow,   lastMove.toCol,   lastMoveColor);
        }
    }

    private void ClearHighlights()
    {
        for (int r = 0; r < 8; r++)
            for (int c = 0; c < 8; c++)
            {
                var sr = highlights[r, c].GetComponent<SpriteRenderer>();
                sr.color = Color.clear;
            }

        // Tampilkan lagi last move
        if (lastMoveValid)
        {
            SetHighlight(lastMove.fromRow, lastMove.fromCol, lastMoveColor);
            SetHighlight(lastMove.toRow,   lastMove.toCol,   lastMoveColor);
        }
    }

    private void SetHighlight(int r, int c, Color col)
    {
        var sr = highlights[r, c].GetComponent<SpriteRenderer>();
        sr.color = col;
    }

    // ─── Refresh tampilan board sepenuhnya ────────────────────────
    private void RefreshBoard()
    {
        var gm = GameManager.Instance;
        if (gm?.Logic == null) return;

        for (int r = 0; r < 8; r++)
        {
            for (int c = 0; c < 8; c++)
            {
                var piece = gm.Logic.board[r, c];
                var tmp   = pieces[r, c].GetComponent<TextMeshPro>();

                if (piece.IsEmpty)
                {
                    tmp.text = "";
                }
                else
                {
                    bool isWhite = (piece.color == PieceColor.White);
                    string[] symbols = useUnicodeSymbols
                        ? (isWhite ? WhiteUnicode : BlackUnicode)
                        : (isWhite ? WhiteSymbols : BlackSymbols);

                    tmp.text  = symbols[(int)piece.type];
                    tmp.color = isWhite
                        ? new Color(1f, 0.97f, 0.85f)  // ivory untuk putih
                        : new Color(0.12f, 0.08f, 0.05f); // coklat gelap untuk hitam
                    tmp.outlineWidth = 0.25f;
                    tmp.outlineColor = isWhite
                        ? Color.white   // border hitam untuk piece putih
                        : Color.black;  // border putih untuk piece hitam
                }
            }
        }
        ClearHighlights();
    }

    // ─── Callback setelah move dilakukan ─────────────────────────
    private void OnMoveMade(Move move)
    {
        lastMove      = move;
        lastMoveValid = true;
        RefreshBoard();
    }

    // ─── Callback check ──────────────────────────────────────────
    private void OnCheck(PieceColor colorInCheck)
    {
        var pos = GameManager.Instance.Logic.GetKingPosition(colorInCheck);
        if (pos.row >= 0)
            SetHighlight(pos.row, pos.col, checkColor);
    }

    // ─── Koordinat Board ↔ World ──────────────────────────────────
    private Vector3 BoardToWorld(int row, int col)
    {
        return new Vector3(col - 3.5f, row - 3.5f, 0f);
    }

    // ─── Buat sprite kotak 1x1 ────────────────────────────────────
    private Sprite CreateSquareSprite()
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }
}