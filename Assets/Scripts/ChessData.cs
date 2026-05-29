// ================================================================
// ChessData.cs – Semua enum dan struct data (tidak ada Unity import)
// ================================================================

public enum PieceType { None = 0, Pawn, Knight, Bishop, Rook, Queen, King }
public enum PieceColor { None, White, Black }
public enum GameMode { TwoPlayer, VsBot }
public enum Difficulty { Easy, Medium, Hard }

public struct ChessPiece
{
    public PieceType type;
    public PieceColor color;
    public bool hasMoved;

    public static readonly ChessPiece Empty = new ChessPiece
    {
        type = PieceType.None,
        color = PieceColor.None,
        hasMoved = false
    };

    public ChessPiece(PieceType t, PieceColor c)
    {
        type = t;
        color = c;
        hasMoved = false;
    }

    public bool IsEmpty => type == PieceType.None;
}

public struct Move
{
    public int fromRow, fromCol, toRow, toCol;
    public bool isCastle, isEnPassant, isPromotion;
    public PieceType promoteTo;

    public Move(int fr, int fc, int tr, int tc)
    {
        fromRow = fr; fromCol = fc; toRow = tr; toCol = tc;
        isCastle = false;
        isEnPassant = false;
        isPromotion = false;
        promoteTo = PieceType.None;
    }

    public bool SameDestination(Move other) =>
        fromRow == other.fromRow && fromCol == other.fromCol &&
        toRow == other.toRow && toCol == other.toCol;
}