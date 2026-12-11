using System;
using System.IO;
using System.Linq;
using G4C;

internal static class Program
{
    private static readonly Card Normal = new Card(2, 2, 2, 2);
    private static readonly Card[] Opponent =
    {
        Normal, new Card(5, 1, 6, 2), new Card(2, 7, 3, 4), new Card(4, 3, 8, 1),
        new Card(1, 5, 2, 6), new Card(7, 2, 2, 5), new Card(3, 6, 4, 2),
        new Card(2, 1, 5, 7), new Card(4, 4, 1, 3), new Card(6, 3, 2, 2)
    };
    private static readonly Card[] Player =
    {
        new Card(2, 3, 2, 7), Normal, new Card(4, 2, 2, 2),
        Normal, Normal, Normal, Normal, Normal, Normal, Normal
    };

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static string Owners(Match match) => new string(Enumerable.Range(0, 16).Select(cell =>
        match.At(cell) is PlacedCard card ? (card.Owner == Side.Player ? 'p' : 'c') : '.').ToArray());

    private static void VerifySession()
    {
        var session = new MatchSession();
        Require(!session.Preview(0) && !session.Confirm(), "Move accepted before card selection");
        session.Select(0);
        Require(session.Preview(0), "Opening preview unavailable");
        session.Cancel();
        Require(!session.Confirm() && session.Match.Hand.Count == 4 &&
            session.Match.Score(Side.Player) == 0 && session.Match.Score(Side.Opponent) == 0,
            "Canceled preview committed a move");

        for (int turn = 0; turn < 8; turn++)
        {
            session.Select(0);
            int cell = Owners(session.Match).IndexOf('.');
            Require(session.Preview(cell) && session.Confirm(), "Interactive turn stalled");
            Require(session.Selection == -1 && session.Target == -1 && session.Captures.Count == 0,
                "Confirmed move left a preview behind");
        }

        Require(session.Match.Finished && session.Match.Score(Side.Player) +
            session.Match.Score(Side.Opponent) == 16, "Interactive session did not finish");
        session.Restart();
        Require(!session.Match.Finished && session.Match.Hand.Count == 4 &&
            Owners(session.Match) == new string('.', 16), "Restart did not reset the match");
    }

    private static void VerifyCaptureCancellation()
    {
        var session = new MatchSession();
        for (int turn = 0; turn < 8; turn++)
        {
            var match = session.Match;
            string before = Owners(match);
            int handCount = match.Hand.Count;
            for (int hand = 0; hand < handCount; hand++)
            {
                session.Select(hand);
                for (int cell = 0; cell < before.Length; cell++)
                {
                    if (!session.Preview(cell) || session.Captures.Count == 0)
                        continue;

                    int[] captured = session.Captures.ToArray();
                    Require(captured.All(target => before[target] == 'c'), "Preview marked a non-enemy cell");
                    session.Cancel();
                    Require(!session.Confirm() && MatchUnchanged(match, before, handCount),
                        "Canceling a capture changed the match");
                    session.Select(hand);
                    Require(session.Preview(cell) && session.Captures.SequenceEqual(captured),
                        "Repeating the preview changed the capture");
                    Require(session.Confirm() && match.At(cell).HasValue,
                        "Confirming a capture did not place the card");
                    return;
                }
            }

            session.Select(0);
            Require(session.Preview(before.IndexOf('.')) && session.Confirm(), "Capture setup stalled");
        }

        throw new InvalidOperationException("No capture was exercised in the cancellation test");
    }

    private static bool MatchUnchanged(Match match, string before, int handCount) =>
        Owners(match) == before && match.Hand.Count == handCount && match.Current == Side.Player;

    private static void Main(string[] args)
    {
        Match match = null;
        int moves = 0, games = 0, captures = 0;
        foreach (string line in File.ReadLines(args[0]))
        {
            if (line == "p" || line == "c")
            {
                Require(match == null || match.Finished, "Fixture ended early");
                match = new Match(Player, Opponent, line == "p" ? Side.Player : Side.Opponent);
                Require(match.Hand.Count == 4, "Opening hand must include the first draw");
                games++;
                continue;
            }

            var fields = line.Split(' ');
            int hand = int.Parse(fields[0]), cell = int.Parse(fields[1]);
            string before = Owners(match);
            int handCount = match.Hand.Count;
            Side current = match.Current;
            Require(match.TryPreview(hand, cell, out var preview), "Expected a legal preview");
            Require(preview.SequenceEqual(fields.Skip(6).Select(int.Parse)), "Preview differs from web captures");
            Require(Owners(match) == before && match.Hand.Count == handCount && match.Current == current,
                "Preview changed the match");
            Require(!match.TryPlace(-1, cell) && Owners(match) == before, "Invalid move changed the board");
            Require(match.TryPlace(hand, cell), "Expected a legal move");
            Require(Owners(match) == fields[2], "Board ownership differs from web");
            Require(match.Score(Side.Player) == int.Parse(fields[3]), "Player score differs from web");
            Require(match.Score(Side.Opponent) == int.Parse(fields[4]), "Opponent score differs from web");
            Require(match.Finished == (fields[5] == "1"), "Match end differs from web");
            Require(!match.TryPlace(0, cell), "Occupied cell accepted");
            moves++;
            captures += preview.Count;
        }
        Require(games == 12 && moves == 192 && captures > 0 && match.Finished, "Incomplete parity fixture");

        var automated = new Match(Player, Opponent, Side.Player);
        Require(!automated.TryOpponentMove(), "Opponent moved out of turn");
        int played = 0;
        while (!automated.Finished && played < 16)
        {
            Require(automated.Current == Side.Opponent
                ? automated.TryOpponentMove()
                : automated.TryPlace(0, Owners(automated).IndexOf('.')), "Automated match stalled");
            played++;
        }
        Require(automated.Finished && played == 16, "Automated match did not finish");
        Require(!automated.TryOpponentMove() && !automated.TryPlace(0, 0), "Move accepted after match end");
        VerifySession();
        VerifyCaptureCancellation();
        Console.WriteLine($"Web parity: {games} matches, {moves} moves, {captures} captures. Opponent and match session tests passed.");
    }
}
