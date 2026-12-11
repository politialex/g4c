using System;
using System.Collections.Generic;

namespace G4C
{
    internal sealed class MatchSession
    {
        // Active cards with no effects, in the order used by the web catalog.
        private static readonly Card[] Deck =
        {
            new Card(7, 4, 3, 4), new Card(6, 7, 2, 3), new Card(5, 5, 5, 3),
            new Card(8, 3, 4, 3), new Card(4, 5, 4, 4), new Card(6, 4, 3, 4),
            new Card(3, 6, 3, 4), new Card(5, 2, 5, 4), new Card(4, 6, 2, 4),
            new Card(4, 4, 3, 4)
        };

        public Match Match { get; private set; }
        public int Selection { get; private set; }
        public int Target { get; private set; }
        public IReadOnlyList<int> Captures { get; private set; }

        public MatchSession() => Restart();

        public void Restart()
        {
            var opponent = (Card[])Deck.Clone();
            Array.Reverse(opponent);
            Match = new Match(Deck, opponent, Side.Player);
            Cancel();
        }

        public void Cancel()
        {
            Selection = -1;
            Target = -1;
            Captures = Array.Empty<int>();
        }

        public void Select(int handIndex)
        {
            if (Match.Finished || handIndex < 0 || handIndex >= Match.Hand.Count)
                return;

            Cancel();
            Selection = handIndex;
        }

        public bool Preview(int cell)
        {
            if (!Match.TryPreview(Selection, cell, out var captures))
                return false;

            Target = cell;
            Captures = captures;
            return true;
        }

        public bool Confirm()
        {
            if (!Match.TryPlace(Selection, Target))
                return false;

            Cancel();
            Match.TryOpponentMove();
            return true;
        }
    }
}
