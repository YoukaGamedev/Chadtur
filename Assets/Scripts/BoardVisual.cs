// ================================================================
// BoardVisual.cs – Rendering papan catur 2D menggunakan Sprite
// ================================================================

using System.Collections.Generic;
using UnityEngine;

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

    [Header("Board")]
    public float squareSize = 1f;

    [Header("Piece Sprites")]
    public Sprite whitePawn;
    public Sprite whiteKnight;
    public Sprite whiteBishop;
    public Sprite whiteRook;
    public Sprite whiteQueen;
    public Sprite whiteKing;

    public Sprite blackPawn;
    public Sprite blackKnight;
    public Sprite blackBishop;
    public Sprite blackRook;
    public Sprite blackQueen;
    public Sprite blackKing;

    // ─── Runtime Fields ───────────────────────────────────────────
    private GameObject[,] squares = new GameObject[8, 8];
    private SpriteRenderer[,] squareSR = new SpriteRenderer[8, 8];
    private GameObject[,] highlights = new GameObject[8, 8];
    private GameObject[,] pieces = new GameObject[8, 8];

    private int selectedRow = -1, selectedCol = -1;
    private List<Move> legalMoves = new List<Move>();
    private Move lastMove;
    private bool lastMoveValid = false;

    // ─── Start ───────────────────────────────────────────────────
    private void Start()
    {
        BuildBoard();

        var gm = GameManager.Instance;
        if (gm == null) return;

        gm.OnGameStart += RefreshBoard;
        gm.OnMoveMade += OnMoveMade;
        gm.OnCheckDetected += OnCheck;

        gm.StartGame();
    }

    private void OnDestroy()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        gm.OnGameStart -= RefreshBoard;
        gm.OnMoveMade -= OnMoveMade;
        gm.OnCheckDetected -= OnCheck;
    }

    // ─── Build Board ─────────────────────────────────────────────
    private void BuildBoard()
    {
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
                sr.color = ((r + c) % 2 == 0)
                    ? darkSquareColor
                    : lightSquareColor;

                sr.sortingOrder = 0;

                squares[r, c] = sq;
                squareSR[r, c] = sr;

                // ── Highlight ──
                var hl = new GameObject($"Hl_{r}_{c}");
                hl.transform.SetParent(highlightParent.transform);
                hl.transform.position = new Vector3(pos.x, pos.y, -0.05f);

                var hlSR = hl.AddComponent<SpriteRenderer>();
                hlSR.sprite = CreateSquareSprite();
                hlSR.color = Color.clear;
                hlSR.sortingOrder = 1;

                highlights[r, c] = hl;

                // ── Piece Sprite ──
                var pc = new GameObject($"Pc_{r}_{c}");
                pc.transform.SetParent(pieceParent.transform);
                pc.transform.position = new Vector3(pos.x, pos.y, -0.1f);

                var pieceSR = pc.AddComponent<SpriteRenderer>();
                pieceSR.sortingOrder = 2;

                pieces[r, c] = pc;
            }
        }
    }

    // ─── Input ───────────────────────────────────────────────────
    private void Update()
    {
        var gm = GameManager.Instance;

        if (gm == null || gm.IsGameOver || gm.IsAIThinking)
            return;

        if (Input.GetMouseButtonDown(0))
        {
            Vector3 wp = Camera.main.ScreenToWorldPoint(Input.mousePosition);

            int col = Mathf.FloorToInt(wp.x + 4f);
            int row = Mathf.FloorToInt(wp.y + 4f);

            if (gm.Logic.InBounds(row, col))
                HandleClick(row, col);
        }
    }

    // ─── Handle Click ────────────────────────────────────────────
    private void HandleClick(int row, int col)
    {
        var gm = GameManager.Instance;
        var logic = gm.Logic;

        if (selectedRow == -1)
        {
            TrySelectPiece(row, col, logic);
        }
        else
        {
            Move? foundMove = FindMove(row, col);

            if (foundMove.HasValue)
            {
                ClearHighlights();

                selectedRow = -1;
                selectedCol = -1;

                legalMoves.Clear();

                gm.ExecuteMove(foundMove.Value);
            }
            else
            {
                // Illegal move sound
                FindObjectOfType<GameUI>()?.PlayIllegalMove();

                ClearHighlights();

                selectedRow = -1;
                selectedCol = -1;

                legalMoves.Clear();

                TrySelectPiece(row, col, logic);
            }
        }
    }

    private void TrySelectPiece(int row, int col, ChessLogic logic)
    {
        var piece = logic.board[row, col];

        // Illegal move sound
        if (piece.IsEmpty || piece.color != logic.currentTurn)
        {
            FindObjectOfType<GameUI>()?.PlayIllegalMove();
            return;
        }

        // Piece select sound
        FindObjectOfType<GameUI>()?.PlayPieceSelect();

        selectedRow = row;
        selectedCol = col;

        legalMoves = logic.GetLegalMoves(row, col);

        ShowHighlights();
    }

    private Move? FindMove(int row, int col)
    {
        foreach (var m in legalMoves)
        {
            if (m.toRow == row && m.toCol == col)
                return m;
        }

        return null;
    }

    // ─── Highlight ───────────────────────────────────────────────
    private void ShowHighlights()
    {
        ClearHighlights();

        SetHighlight(selectedRow, selectedCol, selectedColor);

        foreach (var m in legalMoves)
        {
            var gm = GameManager.Instance;

            bool isCapture =
                !gm.Logic.board[m.toRow, m.toCol].IsEmpty ||
                m.isEnPassant;

            if (isCapture)
                SetHighlight(m.toRow, m.toCol,
                    new Color(0.9f, 0.2f, 0.2f, 0.55f));
            else
                SetHighlight(m.toRow, m.toCol, highlightColor);
        }

        if (lastMoveValid)
        {
            SetHighlight(lastMove.fromRow, lastMove.fromCol, lastMoveColor);
            SetHighlight(lastMove.toRow, lastMove.toCol, lastMoveColor);
        }
    }

    private void ClearHighlights()
    {
        for (int r = 0; r < 8; r++)
        {
            for (int c = 0; c < 8; c++)
            {
                highlights[r, c]
                    .GetComponent<SpriteRenderer>()
                    .color = Color.clear;
            }
        }

        if (lastMoveValid)
        {
            SetHighlight(lastMove.fromRow, lastMove.fromCol, lastMoveColor);
            SetHighlight(lastMove.toRow, lastMove.toCol, lastMoveColor);
        }
    }

    private void SetHighlight(int r, int c, Color col)
    {
        highlights[r, c]
            .GetComponent<SpriteRenderer>()
            .color = col;
    }

    // ─── Refresh Board ───────────────────────────────────────────
    private void RefreshBoard()
    {
        var gm = GameManager.Instance;

        if (gm?.Logic == null)
            return;

        for (int r = 0; r < 8; r++)
        {
            for (int c = 0; c < 8; c++)
            {
                var piece = gm.Logic.board[r, c];

                var sr = pieces[r, c]
                    .GetComponent<SpriteRenderer>();

                if (piece.IsEmpty)
                {
                    sr.sprite = null;
                    continue;
                }

                sr.sprite = GetPieceSprite(piece);
            }
        }

        ClearHighlights();
    }

    // ─── Ambil Sprite Piece ──────────────────────────────────────
    private Sprite GetPieceSprite(ChessPiece piece)
    {
        bool white = piece.color == PieceColor.White;

        switch (piece.type)
        {
            case PieceType.Pawn:
                return white ? whitePawn : blackPawn;

            case PieceType.Knight:
                return white ? whiteKnight : blackKnight;

            case PieceType.Bishop:
                return white ? whiteBishop : blackBishop;

            case PieceType.Rook:
                return white ? whiteRook : blackRook;

            case PieceType.Queen:
                return white ? whiteQueen : blackQueen;

            case PieceType.King:
                return white ? whiteKing : blackKing;
        }

        return null;
    }

    // ─── Move Callback ───────────────────────────────────────────
    private void OnMoveMade(Move move)
    {
        lastMove = move;
        lastMoveValid = true;

        RefreshBoard();
    }

    // ─── Check Callback ──────────────────────────────────────────
    private void OnCheck(PieceColor colorInCheck)
    {
        var pos = GameManager.Instance
            .Logic
            .GetKingPosition(colorInCheck);

        if (pos.row >= 0)
            SetHighlight(pos.row, pos.col, checkColor);
    }

    // ─── Board → World ───────────────────────────────────────────
    private Vector3 BoardToWorld(int row, int col)
    {
        return new Vector3(col - 3.5f, row - 3.5f, 0f);
    }

    // ─── Create 1x1 Sprite ───────────────────────────────────────
    private Sprite CreateSquareSprite()
    {
        var tex = new Texture2D(1, 1);

        tex.SetPixel(0, 0, Color.white);
        tex.Apply();

        return Sprite.Create(
            tex,
            new Rect(0, 0, 1, 1),
            new Vector2(0.5f, 0.5f),
            1f
        );
    }
}