using System.Collections.Generic;
using UnityEngine;

namespace G4C
{
    public sealed class MatchScreen : MonoBehaviour
    {
        // Active cards with no effects, in the order used by the web catalog.
        private static readonly Card[] Deck =
        {
            new Card(7, 4, 3, 4), new Card(6, 7, 2, 3), new Card(5, 5, 5, 3),
            new Card(8, 3, 4, 3), new Card(4, 5, 4, 4), new Card(6, 4, 3, 4),
            new Card(3, 6, 3, 4), new Card(5, 2, 5, 4), new Card(4, 6, 2, 4),
            new Card(4, 4, 3, 4)
        };

        private Match match;
        private int selected = -1;
        private int target = -1;
        private IReadOnlyList<int> captures = System.Array.Empty<int>();

        private void Awake() => Restart();

        private void Restart()
        {
            var opponent = (Card[])Deck.Clone();
            System.Array.Reverse(opponent);
            match = new Match(Deck, opponent, Side.Player);
            ClearPreview();
        }

        private void ClearPreview()
        {
            selected = -1;
            target = -1;
            captures = System.Array.Empty<int>();
        }

        private void OnGUI()
        {
            var safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / 360f, safe.height / 520f);
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(
                new Vector3(safe.x + (safe.width - 360f * scale) / 2f,
                    Screen.height - safe.yMax + (safe.height - 520f * scale) / 2f, 0f),
                Quaternion.identity, new Vector3(scale, scale, 1f));

            GUI.Box(new Rect(0, 0, 360, 520), "");
            int player = match.Score(Side.Player), opponent = match.Score(Side.Opponent);
            GUI.Label(new Rect(16, 12, 328, 25), $"Tu {player}  ·  CPU {opponent}");
            GUI.Label(new Rect(16, 38, 328, 25), Status(player, opponent));

            for (int cell = 0; cell < Match.Size * Match.Size; cell++)
            {
                var bounds = new Rect(16 + cell % Match.Size * 83, 72 + cell / Match.Size * 83, 79, 79);
                var placed = match.At(cell);
                if (placed.HasValue)
                {
                    var card = placed.Value;
                    string owner = Captures(cell) ? "→ Tu" : card.Owner == Side.Player ? "Tu" : "CPU";
                    GUI.Box(bounds, Label(card.Card, owner));
                }
                else if (!match.Finished && GUI.Button(bounds, cell == target
                    ? Label(match.Hand[selected], "Anteprima")
                    : $"{(char)('A' + cell % Match.Size)}{cell / Match.Size + 1}"))
                {
                    if (match.TryPreview(selected, cell, out var preview))
                    {
                        target = cell;
                        captures = preview;
                    }
                }
            }

            if (match.Finished)
            {
                if (GUI.Button(new Rect(16, 465, 328, 42), "Ricomincia"))
                    Restart();
            }
            else
            {
                var hand = match.Hand;
                for (int i = 0; i < hand.Count; i++)
                    if (GUI.Button(new Rect(16 + i * 83, 408, 79, 54), Label(hand[i], i == selected ? "Scelta" : "Carta")))
                    {
                        ClearPreview();
                        selected = i;
                    }

                if (target >= 0)
                {
                    if (GUI.Button(new Rect(16, 471, 160, 36), "Conferma"))
                    {
                        if (match.TryPlace(selected, target))
                        {
                            ClearPreview();
                            match.TryOpponentMove();
                        }
                    }
                    if (GUI.Button(new Rect(184, 471, 160, 36), "Annulla"))
                        ClearPreview();
                }
            }

            GUI.matrix = previous;
        }

        private string Status(int player, int opponent)
        {
            if (match.Finished)
                return player == opponent ? "Pareggio" : player > opponent ? "Vittoria" : "Sconfitta";
            if (target >= 0)
                return $"Anteprima · catture: {captures.Count}";
            return selected >= 0 ? "Scegli una casella libera" : "Scegli una carta";
        }

        private bool Captures(int cell)
        {
            foreach (int captured in captures)
                if (captured == cell)
                    return true;
            return false;
        }

        private static string Label(Card card, string center) =>
            $"{card.Value(0)}\n{card.Value(3)}  {center}  {card.Value(1)}\n{card.Value(2)}";
    }
}
