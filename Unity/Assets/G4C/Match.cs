using System;
using System.Collections.Generic;

namespace G4C
{
    public enum Side { Player, Opponent }

    public readonly struct Card
    {
        private readonly int north, east, south, west;

        public Card(int north, int east, int south, int west)
        {
            this.north = Clamp(north);
            this.east = Clamp(east);
            this.south = Clamp(south);
            this.west = Clamp(west);
        }

        private static int Clamp(int value) => Math.Max(0, Math.Min(15, value));

        internal int Value(int direction)
        {
            switch (direction)
            {
                case 0: return north;
                case 1: return east;
                case 2: return south;
                default: return west;
            }
        }
    }

    public readonly struct PlacedCard
    {
        public Card Card { get; }
        public Side Owner { get; }

        internal PlacedCard(Card card, Side owner)
        {
            Card = card;
            Owner = owner;
        }
    }

    public sealed class Match
    {
        public const int Size = 4;
        private const int CellCount = Size * Size;
        private const int DeckSize = 10;
        private const int OpeningHand = 3;
        private const int TurnsPerSide = 8;
        private static readonly int[] RowDelta = { -1, 0, 1, 0 };
        private static readonly int[] ColumnDelta = { 0, 1, 0, -1 };

        private readonly PlacedCard?[] board = new PlacedCard?[CellCount];
        private readonly List<Card>[] hands = { new List<Card>(), new List<Card>() };
        private readonly Queue<Card>[] decks;
        private int moves;

        public Side Current { get; private set; }
        public bool Finished => moves == TurnsPerSide * 2;
        public IReadOnlyList<Card> Hand => hands[(int)Current].AsReadOnly();
        public PlacedCard? At(int cell) => board[cell];

        public Match(IReadOnlyList<Card> player, IReadOnlyList<Card> opponent, Side first)
        {
            if (player.Count != DeckSize || opponent.Count != DeckSize)
                throw new ArgumentException("Each deck must contain ten cards.");
            if (first != Side.Player && first != Side.Opponent)
                throw new ArgumentOutOfRangeException(nameof(first));

            Current = first;
            decks = new[] { new Queue<Card>(player), new Queue<Card>(opponent) };
            for (int side = 0; side < hands.Length; side++)
                for (int i = 0; i < OpeningHand; i++)
                    Draw((Side)side);

            Draw(Current);
        }

        public int Score(Side side)
        {
            int score = 0;
            foreach (var cell in board)
                if (cell.HasValue && cell.Value.Owner == side)
                    score++;
            return score;
        }

        public bool TryPreview(int handIndex, int cell, out IReadOnlyList<int> captures)
        {
            captures = Array.Empty<int>();
            var hand = hands[(int)Current];
            if (Finished || handIndex < 0 || handIndex >= hand.Count ||
                cell < 0 || cell >= CellCount || board[cell].HasValue)
                return false;

            var result = new List<int>();
            var card = hand[handIndex];
            for (int direction = 0; direction < RowDelta.Length; direction++)
            {
                int row = cell / Size + RowDelta[direction];
                int column = cell % Size + ColumnDelta[direction];
                if (row < 0 || row >= Size || column < 0 || column >= Size)
                    continue;

                int neighbor = row * Size + column;
                var target = board[neighbor];
                if (target.HasValue && target.Value.Owner != Current &&
                    card.Value(direction) > target.Value.Card.Value((direction + 2) % 4))
                    result.Add(neighbor);
            }

            captures = result.AsReadOnly();
            return true;
        }

        public bool TryPlace(int handIndex, int cell)
        {
            if (!TryPreview(handIndex, cell, out var captures))
                return false;

            var hand = hands[(int)Current];
            board[cell] = new PlacedCard(hand[handIndex], Current);
            hand.RemoveAt(handIndex);
            foreach (int target in captures)
                board[target] = new PlacedCard(board[target].Value.Card, Current);

            moves++;
            if (!Finished)
            {
                Current = Current == Side.Player ? Side.Opponent : Side.Player;
                Draw(Current);
            }

            return true;
        }

        public bool TryOpponentMove()
        {
            if (Finished || Current != Side.Opponent)
                return false;

            int bestHand = -1, bestCell = -1, bestCaptures = -1;
            for (int hand = 0; hand < Hand.Count; hand++)
                for (int cell = 0; cell < CellCount; cell++)
                    if (TryPreview(hand, cell, out var captures) && captures.Count > bestCaptures)
                    {
                        bestHand = hand;
                        bestCell = cell;
                        bestCaptures = captures.Count;
                    }

            return TryPlace(bestHand, bestCell);
        }

        private void Draw(Side side)
        {
            int index = (int)side;
            if (decks[index].Count > 0)
                hands[index].Add(decks[index].Dequeue());
        }
    }
}
