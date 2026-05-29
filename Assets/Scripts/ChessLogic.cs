// ================================================================
// ChessLogic.cs – Semua aturan catur: generate moves, validasi,
//                 check/checkmate/stalemate, castling, en passant,
//                 pawn promotion
// ================================================================

using System;
using System.Collections.Generic;

public class ChessLogic
{
    public ChessPiece[,] board = new ChessPiece[8, 8];
    public PieceColor currentTurn = PieceColor.White;
    public int enPassantRow = -1, enPassantCol = -1;
    public bool whiteKS = true, whiteQS = true;   // castling rights
    public bool blackKS = true, blackQS = true;
    public int totalMoves = 0;

    // ─── Inisialisasi Posisi Awal ────────────────────────────────
    public void SetupStartPosition()
    {
        for (int r = 0; r < 8; r++)
            for (int c = 0; c < 8; c++)
                board[r, c] = ChessPiece.Empty;

        SetBackRank(0, PieceColor.White);
        SetBackRank(7, PieceColor.Black);

        for (int c = 0; c < 8; c++)
        {
            board[1, c] = new ChessPiece(PieceType.Pawn, PieceColor.White);
            board[6, c] = new ChessPiece(PieceType.Pawn, PieceColor.Black);
        }
    }

    private void SetBackRank(int row, PieceColor color)
    {
        board[row, 0] = new ChessPiece(PieceType.Rook,   color);
        board[row, 1] = new ChessPiece(PieceType.Knight, color);
        board[row, 2] = new ChessPiece(PieceType.Bishop, color);
        board[row, 3] = new ChessPiece(PieceType.Queen,  color);
        board[row, 4] = new ChessPiece(PieceType.King,   color);
        board[row, 5] = new ChessPiece(PieceType.Bishop, color);
        board[row, 6] = new ChessPiece(PieceType.Knight, color);
        board[row, 7] = new ChessPiece(PieceType.Rook,   color);
    }

    // ─── Public: Ambil Legal Moves untuk satu bidak ──────────────
    public List<Move> GetLegalMoves(int row, int col)
    {
        var piece = board[row, col];
        if (piece.IsEmpty || piece.color != currentTurn)
            return new List<Move>();
        return GetLegalMovesForPiece(row, col);
    }

    // ─── Public: Ambil semua legal moves untuk satu warna ────────
    public List<Move> GetAllLegalMoves(PieceColor color)
    {
        var all = new List<Move>();
        PieceColor saved = currentTurn;
        currentTurn = color;
        for (int r = 0; r < 8; r++)
            for (int c = 0; c < 8; c++)
                if (board[r, c].color == color)
                    all.AddRange(GetLegalMovesForPiece(r, c));
        currentTurn = saved;
        return all;
    }

    // ─── Internal: Generate legal moves untuk sebuah posisi ──────
    private List<Move> GetLegalMovesForPiece(int row, int col)
    {
        var pseudo = GeneratePseudoMoves(row, col);
        var legal  = new List<Move>();
        foreach (var move in pseudo)
        {
            if (move.isCastle)
            {
                if (IsCastleValid(move)) legal.Add(move);
            }
            else
            {
                if (!LeavesKingInCheck(move)) legal.Add(move);
            }
        }
        return legal;
    }

    // ─── Generate Pseudo-Legal Moves (belum filter check) ────────
    private List<Move> GeneratePseudoMoves(int row, int col)
    {
        var piece  = board[row, col];
        var moves  = new List<Move>();
        switch (piece.type)
        {
            case PieceType.Pawn:   GenPawn(moves, row, col, piece.color);           break;
            case PieceType.Knight: GenKnight(moves, row, col, piece.color);         break;
            case PieceType.Bishop: GenSliding(moves, row, col, piece.color, false, true);  break;
            case PieceType.Rook:   GenSliding(moves, row, col, piece.color, true,  false); break;
            case PieceType.Queen:  GenSliding(moves, row, col, piece.color, true,  true);  break;
            case PieceType.King:   GenKing(moves, row, col, piece.color);           break;
        }
        return moves;
    }

    // ─── Pawn Moves ───────────────────────────────────────────────
    private void GenPawn(List<Move> moves, int r, int c, PieceColor color)
    {
        int dir      = (color == PieceColor.White) ? 1 : -1;
        int startRow = (color == PieceColor.White) ? 1 : 6;
        int promoRow = (color == PieceColor.White) ? 7 : 0;

        int nr = r + dir;

        // Maju 1 langkah
        if (InBounds(nr, c) && board[nr, c].IsEmpty)
        {
            AddPawnMove(moves, r, c, nr, c, nr == promoRow);

            // Maju 2 langkah dari posisi awal
            int nr2 = r + 2 * dir;
            if (r == startRow && InBounds(nr2, c) && board[nr2, c].IsEmpty)
                moves.Add(new Move(r, c, nr2, c));
        }

        // Makan diagonal
        foreach (int dc in new[] { -1, 1 })
        {
            int nc = c + dc;
            if (!InBounds(nr, nc)) continue;

            // Makan biasa
            if (!board[nr, nc].IsEmpty && board[nr, nc].color != color)
                AddPawnMove(moves, r, c, nr, nc, nr == promoRow);

            // En Passant
            if (nr == enPassantRow && nc == enPassantCol)
            {
                var m = new Move(r, c, nr, nc);
                m.isEnPassant = true;
                moves.Add(m);
            }
        }
    }

    private void AddPawnMove(List<Move> moves, int fr, int fc, int tr, int tc, bool promo)
    {
        if (promo)
        {
            // Tambahkan 4 pilihan promosi
            foreach (var pt in new[] { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight })
            {
                var m = new Move(fr, fc, tr, tc);
                m.isPromotion = true;
                m.promoteTo   = pt;
                moves.Add(m);
            }
        }
        else
        {
            moves.Add(new Move(fr, fc, tr, tc));
        }
    }

    // ─── Knight Moves ─────────────────────────────────────────────
    private void GenKnight(List<Move> moves, int r, int c, PieceColor color)
    {
        int[] dr = { -2, -2, -1, -1, 1, 1, 2, 2 };
        int[] dc = { -1,  1, -2,  2, -2, 2, -1, 1 };
        for (int i = 0; i < 8; i++)
        {
            int nr = r + dr[i], nc = c + dc[i];
            if (InBounds(nr, nc) && board[nr, nc].color != color)
                moves.Add(new Move(r, c, nr, nc));
        }
    }

    // ─── Sliding Moves (Rook, Bishop, Queen) ──────────────────────
    private void GenSliding(List<Move> moves, int r, int c, PieceColor color,
                             bool straight, bool diagonal)
    {
        if (straight)
        {
            Slide(moves, r, c, color,  1,  0);
            Slide(moves, r, c, color, -1,  0);
            Slide(moves, r, c, color,  0,  1);
            Slide(moves, r, c, color,  0, -1);
        }
        if (diagonal)
        {
            Slide(moves, r, c, color,  1,  1);
            Slide(moves, r, c, color,  1, -1);
            Slide(moves, r, c, color, -1,  1);
            Slide(moves, r, c, color, -1, -1);
        }
    }

    private void Slide(List<Move> moves, int r, int c, PieceColor color, int dr, int dc)
    {
        for (int i = 1; i < 8; i++)
        {
            int nr = r + dr * i, nc = c + dc * i;
            if (!InBounds(nr, nc)) break;
            if (board[nr, nc].IsEmpty)
                moves.Add(new Move(r, c, nr, nc));
            else
            {
                if (board[nr, nc].color != color)
                    moves.Add(new Move(r, c, nr, nc));
                break;
            }
        }
    }

    // ─── King Moves + Castling ────────────────────────────────────
    private void GenKing(List<Move> moves, int r, int c, PieceColor color)
    {
        for (int dr = -1; dr <= 1; dr++)
            for (int dc = -1; dc <= 1; dc++)
            {
                if (dr == 0 && dc == 0) continue;
                int nr = r + dr, nc = c + dc;
                if (InBounds(nr, nc) && board[nr, nc].color != color)
                    moves.Add(new Move(r, c, nr, nc));
            }

        // Castling – Raja belum bergerak
        if (board[r, c].hasMoved) return;

        bool ks = (color == PieceColor.White) ? whiteKS : blackKS;
        bool qs = (color == PieceColor.White) ? whiteQS : blackQS;

        // Kingside (O-O)
        if (ks && board[r, 7].type == PieceType.Rook && !board[r, 7].hasMoved &&
            board[r, 5].IsEmpty && board[r, 6].IsEmpty)
        {
            var m = new Move(r, 4, r, 6);
            m.isCastle = true;
            moves.Add(m);
        }

        // Queenside (O-O-O)
        if (qs && board[r, 0].type == PieceType.Rook && !board[r, 0].hasMoved &&
            board[r, 1].IsEmpty && board[r, 2].IsEmpty && board[r, 3].IsEmpty)
        {
            var m = new Move(r, 4, r, 2);
            m.isCastle = true;
            moves.Add(m);
        }
    }

    // ─── Terapkan Move ke Board ───────────────────────────────────
    public void ApplyMove(Move move)
    {
        ChessPiece piece = board[move.fromRow, move.fromCol];

        // En passant: hapus pion yang ditangkap
        if (move.isEnPassant)
            board[move.fromRow, move.toCol] = ChessPiece.Empty;

        // Castling: pindahkan rook juga
        if (move.isCastle)
        {
            bool ks   = (move.toCol == 6);
            int  rFrom = ks ? 7 : 0;
            int  rTo   = ks ? 5 : 3;
            var  rook  = board[move.fromRow, rFrom];
            rook.hasMoved = true;
            board[move.fromRow, rTo]   = rook;
            board[move.fromRow, rFrom] = ChessPiece.Empty;
        }

        // Reset en passant
        enPassantRow = -1;
        enPassantCol = -1;

        // Tandai kotak en passant untuk giliran berikutnya
        if (piece.type == PieceType.Pawn &&
            Math.Abs(move.toRow - move.fromRow) == 2)
        {
            enPassantRow = (move.fromRow + move.toRow) / 2;
            enPassantCol = move.fromCol;
        }

        // Update hak castling
        if (piece.type == PieceType.King)
        {
            if (piece.color == PieceColor.White) { whiteKS = false; whiteQS = false; }
            else                                 { blackKS = false; blackQS = false; }
        }
        if (piece.type == PieceType.Rook)
        {
            if (piece.color == PieceColor.White)
            {
                if (move.fromCol == 0) whiteQS = false;
                if (move.fromCol == 7) whiteKS = false;
            }
            else
            {
                if (move.fromCol == 0) blackQS = false;
                if (move.fromCol == 7) blackKS = false;
            }
        }

        // Pindahkan bidak
        piece.hasMoved          = true;
        board[move.toRow, move.toCol]     = piece;
        board[move.fromRow, move.fromCol] = ChessPiece.Empty;

        // Promosi pion
        if (move.isPromotion)
        {
            var promoted = new ChessPiece(move.promoteTo, piece.color);
            promoted.hasMoved           = true;
            board[move.toRow, move.toCol] = promoted;
        }

        currentTurn = (currentTurn == PieceColor.White) ? PieceColor.Black : PieceColor.White;
        totalMoves++;
    }

    // ─── Cek apakah move meninggalkan raja sendiri dalam skak ─────
    private bool LeavesKingInCheck(Move move)
    {
        PieceColor movingColor = currentTurn;
        ChessLogic clone       = Clone();
        clone.ApplyMove(move);
        return clone.IsInCheck(movingColor);
    }

    // ─── Validasi Castling (raja tidak boleh lewat kotak diserang) ─
    private bool IsCastleValid(Move move)
    {
        PieceColor color = board[move.fromRow, move.fromCol].color;
        PieceColor enemy = (color == PieceColor.White) ? PieceColor.Black : PieceColor.White;

        // Raja tidak boleh sedang dalam skak
        if (IsAttackedBy(move.fromRow, move.fromCol, enemy)) return false;

        bool ks         = (move.toCol == 6);
        int  passThrCol = ks ? 5 : 3;

        // Kotak yang dilalui tidak boleh diserang
        if (IsAttackedBy(move.fromRow, passThrCol, enemy)) return false;

        // Kotak tujuan tidak boleh diserang
        if (IsAttackedBy(move.toRow, move.toCol, enemy)) return false;

        return true;
    }

    // ─── Apakah warna color sedang dalam skak? ───────────────────
    public bool IsInCheck(PieceColor color)
    {
        PieceColor enemy = (color == PieceColor.White) ? PieceColor.Black : PieceColor.White;
        for (int r = 0; r < 8; r++)
            for (int c = 0; c < 8; c++)
                if (board[r, c].type == PieceType.King && board[r, c].color == color)
                    return IsAttackedBy(r, c, enemy);
        return false;
    }

    // ─── Apakah kotak (r,c) diserang oleh byColor? ───────────────
    public bool IsAttackedBy(int row, int col, PieceColor byColor)
    {
        // Knight
        int[] kdr = { -2, -2, -1, -1, 1, 1, 2, 2 };
        int[] kdc = { -1,  1, -2,  2, -2, 2, -1, 1 };
        for (int i = 0; i < 8; i++)
        {
            int nr = row + kdr[i], nc = col + kdc[i];
            if (InBounds(nr, nc) && board[nr, nc].type == PieceType.Knight &&
                board[nr, nc].color == byColor) return true;
        }

        // Rook / Queen (horizontal & vertikal)
        int[,] rDirs = { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } };
        for (int d = 0; d < 4; d++)
        {
            for (int i = 1; i < 8; i++)
            {
                int nr = row + rDirs[d, 0] * i, nc = col + rDirs[d, 1] * i;
                if (!InBounds(nr, nc)) break;
                if (!board[nr, nc].IsEmpty)
                {
                    if (board[nr, nc].color == byColor &&
                        (board[nr, nc].type == PieceType.Rook ||
                         board[nr, nc].type == PieceType.Queen)) return true;
                    break;
                }
            }
        }

        // Bishop / Queen (diagonal)
        int[,] bDirs = { { 1, 1 }, { 1, -1 }, { -1, 1 }, { -1, -1 } };
        for (int d = 0; d < 4; d++)
        {
            for (int i = 1; i < 8; i++)
            {
                int nr = row + bDirs[d, 0] * i, nc = col + bDirs[d, 1] * i;
                if (!InBounds(nr, nc)) break;
                if (!board[nr, nc].IsEmpty)
                {
                    if (board[nr, nc].color == byColor &&
                        (board[nr, nc].type == PieceType.Bishop ||
                         board[nr, nc].type == PieceType.Queen)) return true;
                    break;
                }
            }
        }

        // Pawn attack
        int pDir = (byColor == PieceColor.White) ? 1 : -1;
        int pr   = row - pDir;
        if (InBounds(pr, col - 1) && board[pr, col - 1].type == PieceType.Pawn &&
            board[pr, col - 1].color == byColor) return true;
        if (InBounds(pr, col + 1) && board[pr, col + 1].type == PieceType.Pawn &&
            board[pr, col + 1].color == byColor) return true;

        // King (agar tidak bersebelahan)
        for (int dr = -1; dr <= 1; dr++)
            for (int dc = -1; dc <= 1; dc++)
            {
                if (dr == 0 && dc == 0) continue;
                int nr = row + dr, nc = col + dc;
                if (InBounds(nr, nc) && board[nr, nc].type == PieceType.King &&
                    board[nr, nc].color == byColor) return true;
            }

        return false;
    }

    // ─── Status Game ──────────────────────────────────────────────
    public bool IsCheckmate(PieceColor color) =>
        IsInCheck(color) && GetAllLegalMoves(color).Count == 0;

    public bool IsStalemate(PieceColor color) =>
        !IsInCheck(color) && GetAllLegalMoves(color).Count == 0;

    // ─── Posisi Raja ──────────────────────────────────────────────
    public (int row, int col) GetKingPosition(PieceColor color)
    {
        for (int r = 0; r < 8; r++)
            for (int c = 0; c < 8; c++)
                if (board[r, c].type == PieceType.King && board[r, c].color == color)
                    return (r, c);
        return (-1, -1);
    }

    // ─── Helper ───────────────────────────────────────────────────
    public bool InBounds(int r, int c) => r >= 0 && r < 8 && c >= 0 && c < 8;

    // Deep copy untuk AI
    public ChessLogic Clone()
    {
        var clone = new ChessLogic();
        clone.board    = (ChessPiece[,])board.Clone();
        clone.currentTurn  = currentTurn;
        clone.enPassantRow = enPassantRow;
        clone.enPassantCol = enPassantCol;
        clone.whiteKS  = whiteKS;  clone.whiteQS = whiteQS;
        clone.blackKS  = blackKS;  clone.blackQS = blackQS;
        clone.totalMoves = totalMoves;
        return clone;
    }
}