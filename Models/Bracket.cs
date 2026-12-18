using HotChocolate;
namespace TournamentApi.Models;

public class Bracket
{
    public int Id { get; set; }
    public int TournamentId { get; set; }
    public List<Match> Matches { get; set; } = new();

    [GraphQLIgnore]
    public void GenerateBracket(List<User> participants)
    {
        if (Matches.Count > 0)
        {
            throw new GraphQLException("Drabinka została już utworzona.");
        }
        if (participants.Count < 2)
        {
            throw new GraphQLException("Wymaganych jest co najmniej dwóch uczestników.");
        }

        int size = 2;
        while (size < participants.Count)
        {
            size *= 2;
        }

        int round = 1;
        for (int count = size / 2; count >= 1; count /= 2)
        {
            for (int position = 0; position < count; position++)
            {
                Matches.Add(new Match { Round = round, Position = position });
            }
            round++;
        }

        var firstRound = GetMatchesForRound(1);
        for (int i = 0; i < firstRound.Count; i++)
        {
            var match = firstRound[i];
            match.Player1 = participants[i];
            int secondPlayer = i + firstRound.Count;
            if (secondPlayer < participants.Count)
            {
                match.Player2 = participants[secondPlayer];
            }
            else
            {
                // Wolny los oznacza automatyczny awans do kolejnej rundy.
                match.Winner = match.Player1;
                AdvanceWinner(match);
            }
        }
    }

    [GraphQLIgnore]
    public List<Match> GetMatchesForRound(int round)
    {
        return Matches.Where(match => match.Round == round).OrderBy(match => match.Position).ToList();
    }

    [GraphQLIgnore]
    public void AdvanceWinner(Match match)
    {
        var next = Matches.SingleOrDefault(item => item.Round == match.Round + 1 && item.Position == match.Position / 2);
        if (next is null)
        {
            return;
        }

        if (match.Position % 2 == 0)
        {
            next.Player1 = match.Winner;
        }
        else
        {
            next.Player2 = match.Winner;
        }
    }
}
