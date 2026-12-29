using ChessEngine.Core.BoardState;
using ChessEngine.Core.Main;

namespace ChessEngine.Ui;

/// <summary>The position being set up on the editor screen, and whether it can be played.</summary>
public sealed class PositionEditor
{
    private readonly int[] _pieces = new int[Square.Count];

    public PositionEditor() => Reset();

    public int SideToMove { get; private set; } = Piece.White;
    public bool AllowInvalidPositions { get; private set; }
    public PositionIssue Issue { get; private set; }
    public bool IsPlayable => Issue == PositionIssue.None;

    public int PieceAt(int square) => _pieces[square];

    public void Place(int piece, int square)
    {
        _pieces[square] = piece;
        Revalidate();
    }

    public void Remove(int square) => Place(Piece.None, square);

    public void Move(int from, int to)
    {
        _pieces[to] = _pieces[from];
        _pieces[from] = Piece.None;
        Revalidate();
    }

    public void Clear()
    {
        Array.Clear(_pieces);
        Revalidate();
    }

    public void Reset()
    {
        LoadFrom(Fen.Parse(Fen.StartPosition));
        SetSideToMove(Piece.White);
    }

    public void LoadFrom(Board board)
    {
        for (var square = 0; square < Square.Count; square++)
            _pieces[square] = board.PieceAt(square);

        SetSideToMove(board.SideToMove);
    }

    public void SetSideToMove(int color)
    {
        SideToMove = color;
        Revalidate();
    }

    public void ToggleAllowInvalidPositions()
    {
        AllowInvalidPositions = !AllowInvalidPositions;
        Revalidate();
    }

    public string ToFen() => Fen.FromPieces(_pieces, SideToMove);

    // Validation builds a board, so it runs when something changes rather than every frame.
    private void Revalidate()
        => Issue = PositionValidator.Validate(_pieces, SideToMove, AllowInvalidPositions);
}
