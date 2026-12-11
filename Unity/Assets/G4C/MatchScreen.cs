using UnityEngine;

namespace G4C
{
    public sealed class MatchScreen : MonoBehaviour
    {
        private readonly MatchSession session = new MatchSession();

        private void OnGUI()
        {
            var match = session.Match;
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
                else if (!match.Finished && GUI.Button(bounds, cell == session.Target
                    ? Label(match.Hand[session.Selection], "Anteprima")
                    : $"{(char)('A' + cell % Match.Size)}{cell / Match.Size + 1}"))
                {
                    session.Preview(cell);
                }
            }

            if (match.Finished)
            {
                if (GUI.Button(new Rect(16, 465, 328, 42), "Ricomincia"))
                    session.Restart();
            }
            else
            {
                var hand = match.Hand;
                for (int i = 0; i < hand.Count; i++)
                    if (GUI.Button(new Rect(16 + i * 83, 408, 79, 54), Label(hand[i], i == session.Selection ? "Scelta" : "Carta")))
                    {
                        session.Select(i);
                    }

                if (session.Target >= 0)
                {
                    if (GUI.Button(new Rect(16, 471, 160, 36), "Conferma"))
                    {
                        session.Confirm();
                    }
                    if (GUI.Button(new Rect(184, 471, 160, 36), "Annulla"))
                        session.Cancel();
                }
            }

            GUI.matrix = previous;
        }

        private string Status(int player, int opponent)
        {
            if (session.Match.Finished)
                return player == opponent ? "Pareggio" : player > opponent ? "Vittoria" : "Sconfitta";
            if (session.Target >= 0)
                return $"Anteprima · catture: {session.Captures.Count}";
            return session.Selection >= 0 ? "Scegli una casella libera" : "Scegli una carta";
        }

        private bool Captures(int cell)
        {
            foreach (int captured in session.Captures)
                if (captured == cell)
                    return true;
            return false;
        }

        private static string Label(Card card, string center) =>
            $"{card.Value(0)}\n{card.Value(3)}  {center}  {card.Value(1)}\n{card.Value(2)}";
    }
}
