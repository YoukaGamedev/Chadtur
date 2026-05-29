// ================================================================
// ChessAI.cs – Bot AI dengan 3 tingkat kesulitan:
//   Easy   : Gerakan acak
//   Medium : Minimax depth 2 + sedikit random
//   Hard   : Minimax + Alpha-Beta Pruning depth 4
// ================================================================

using System;
using System.Collections.Generic;

public class ChessAI
{
    private Difficulty difficulty;
    private Random     rng = new Random();

    // Nilai bidak (centipawn)
    private static readonly int[] PieceValue = { 0, 100, 320, 330, 500, 900, 99999 };

    // Tabel posisi pion (dari sudut pandang putih, baris bawah = index 0)
    private static readonly int[,] PawnTable = {
        {  0,  0,  0,  0,  0,  0,  0,  0 },
        { 50, 50, 50, 50, 50, 50, 50, 50 },
        { 10, 10, 20, 30, 30, 20, 10, 10 },
        {  5,  5, 10, 25, 25, 10,  5,  5 },
        {  0,  0,  0, 20, 20,  0,  0,  0 },
        {  5, -5,-10,  0,  0,-10, -5,  5 },
        {  5, 10, 10,-20,-20, 10, 10,  5 },
        {  0,  0,  0,  0,  0,  0,  0,  0 }
    };

    // Tabel posisi knight
    private static readonly int[,] KnightTable = {
        { -50,-40,-30,-30,-30,-30,-40,-50 },
        { -40,-20,  0,  0,  0,  0,-20,-40 },
        { -30,  0, 10, 15, 15, 10,  0,-30 },
        { -30,  5, 15, 20, 20, 15,  5,-30 },
        { -30,  0, 15, 20, 20, 15,  0,-30 },
        { -30,  5, 10, 15, 15, 10,  5,-30 },
        { -40,-20,  0,  5,  5,  0,-20,-40 },
        { -50,-40,-30,-30,-30,-30,-40,-50 }
    };

    // Tabel posisi bishop
    private static readonly int[,] BishopTable = {
        { -20,-10,-10,-10,-10,-10,-10,-20 },
        { -10,  0,  0,  0,  0,  0,  0,-10 },
        { -10,  0,  5, 10, 10,  5,  0,-10 },
        { -10,  5,  5, 10, 10,  5,  5,-10 },
        { -10,  0, 10, 10, 10, 10,  0,-10 },
        { -10, 10, 10, 10, 10, 10, 10,-10 },
        { -10,  5,  0,  0,  0,  0,  5,-10 },
        { -20,-10,-10,-10,-10,-10,-10,-20 }
    };

    // Tabel posisi rook
    private static readonly int[,] RookTable = {
        {  0,  0,  0,  0,  0,  0,  0,  0 },
        {  5, 10, 10, 10, 10, 10, 10,  5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0, -5,  -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        {  0,  0,  0,  5,  5,  0,  0,  0 }
    };

    // Tabel posisi queen
    private static readonly int[,] QueenTable = {
        { -20,-10,-10, -5, -5,-10,-10,-20 },
        { -10,  0,  0,  0,  0,  0,  0,-10 },
        { -10,  0,  5,  5,  5,  5,  0,-10 },
        {  -5,  0,  5,  5,  5,  5,  0, -5 },
        {   0,  0,  5,  5,  5,  5,  0, -5 },
        { -10,  5,  5,  5,  5,  5,  0,-10 },
        { -10,  0,  5,  0,  0,  0,  0,-10 },
        { -20,-10,-10, -5, -5,-10,-10,-20 }
    };

    // ─── Constructor ─────────────────────────────────────────────
    public ChessAI(Difficulty diff)
    {
        difficulty = diff;
    }

    // ─── Hitung gerakan terbaik ───────────────────────────────────
    public Move GetBestMove(ChessLogic game)
    {
        var moves = game.GetAllLegalMoves(game.currentTurn);
        if (moves.Count == 0) return default;

        switch (difficulty)
        {
            case Difficulty.Easy:
                return GetRandomMove(moves);
            case Difficulty.Medium:
                return GetMinimaxMove(game, 2, useRandom: true);
            case Difficulty.Hard:
                return GetMinimaxMove(game, 4, useRandom: false);
            default:
                return GetRandomMove(moves);
        }
    }

    // ─── Random (Easy) ───────────────────────────────────────────
    private Move GetRandomMove(List<Move> moves)
    {
        return moves[rng.Next(moves.Count)];
    }

    // ─── Minimax (Medium & Hard) ──────────────────────────────────
    private Move GetMinimaxMove(ChessLogic game, int depth, bool useRandom)
    {
        var  moves    = game.GetAllLegalMoves(game.currentTurn);
        bool isWhite  = game.currentTurn == PieceColor.White;
        int  best     = isWhite ? int.MinValue : int.MaxValue;
        Move bestMove = moves[0];

        // Urutkan moves (capture first) agar alpha-beta lebih efisien
        moves = OrderMoves(moves, game);

        foreach (var move in moves)
        {
            var clone = game.Clone();
            clone.ApplyMove(move);
            int score = Minimax(clone, depth - 1, int.MinValue, int.MaxValue, !isWhite);

            // Sedikit noise untuk Medium agar tidak terlalu deterministik
            if (useRandom) score += rng.Next(-15, 15);

            if (isWhite ? (score > best) : (score < best))
            {
                best     = score;
                bestMove = move;
            }
        }
        return bestMove;
    }

    // ─── Minimax + Alpha-Beta Pruning ─────────────────────────────
    private int Minimax(ChessLogic game, int depth, int alpha, int beta, bool maximizing)
    {
        if (depth == 0)
            return Evaluate(game);

        var moves = game.GetAllLegalMoves(game.currentTurn);

        if (moves.Count == 0)
        {
            // Checkmate atau Stalemate
            if (game.IsInCheck(game.currentTurn))
                return maximizing ? -500000 + game.totalMoves : 500000 - game.totalMoves;
            return 0; // Stalemate
        }

        if (maximizing)
        {
            int maxVal = int.MinValue;
            foreach (var move in moves)
            {
                var clone = game.Clone();
                clone.ApplyMove(move);
                int val = Minimax(clone, depth - 1, alpha, beta, false);
                maxVal  = Math.Max(maxVal, val);
                alpha   = Math.Max(alpha, val);
                if (beta <= alpha) break; // Pruning
            }
            return maxVal;
        }
        else
        {
            int minVal = int.MaxValue;
            foreach (var move in moves)
            {
                var clone = game.Clone();
                clone.ApplyMove(move);
                int val = Minimax(clone, depth - 1, alpha, beta, true);
                minVal  = Math.Min(minVal, val);
                beta    = Math.Min(beta, val);
                if (beta <= alpha) break; // Pruning
            }
            return minVal;
        }
    }

    // ─── Move Ordering (capture first untuk Alpha-Beta lebih baik) ─
    private List<Move> OrderMoves(List<Move> moves, ChessLogic game)
    {
        moves.Sort((a, b) =>
        {
            int scoreA = MoveScore(a, game);
            int scoreB = MoveScore(b, game);
            return scoreB.CompareTo(scoreA);
        });
        return moves;
    }

    private int MoveScore(Move move, ChessLogic game)
    {
        int score = 0;
        var target = game.board[move.toRow, move.toCol];
        if (!target.IsEmpty)
            score += PieceValue[(int)target.type] -
                     PieceValue[(int)game.board[move.fromRow, move.fromCol].type] / 10;
        if (move.isPromotion) score += PieceValue[(int)move.promoteTo];
        return score;
    }

    // ─── Evaluasi posisi (positif = putih unggul) ────────────────
    private int Evaluate(ChessLogic game)
    {
        int score = 0;
        for (int r = 0; r < 8; r++)
        {
            for (int c = 0; c < 8; c++)
            {
                var piece = game.board[r, c];
                if (piece.IsEmpty) continue;

                int value = PieceValue[(int)piece.type];
                value    += GetPositionBonus(piece.type, r, c, piece.color);

                score += (piece.color == PieceColor.White) ? value : -value;
            }
        }
        return score;
    }

    private int GetPositionBonus(PieceType type, int r, int c, PieceColor color)
    {
        // Untuk hitam, balik tabel vertikal
        int tr = (color == PieceColor.White) ? r : 7 - r;

        switch (type)
        {
            case PieceType.Pawn:   return PawnTable[7 - tr, c];
            case PieceType.Knight: return KnightTable[7 - tr, c];
            case PieceType.Bishop: return BishopTable[7 - tr, c];
            case PieceType.Rook:   return RookTable[7 - tr, c];
            case PieceType.Queen:  return QueenTable[7 - tr, c];
            default:               return 0;
        }
    }
}