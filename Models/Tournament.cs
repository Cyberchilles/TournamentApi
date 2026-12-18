using HotChocolate;
namespace TournamentApi.Models;

public class Tournament
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public string Status { get; set; } = "Pending";
    public List<User> Participants { get; set; } = new();
    public Bracket Bracket { get; set; } = new();

    [GraphQLIgnore]
    public void AddParticipant(User user)
    {
        if (Status != "Pending" || Bracket.Matches.Count > 0)
        {
            throw new GraphQLException("Lista uczestników jest już zamknięta.");
        }
        if (Participants.Any(participant => participant.Id == user.Id))
        {
            throw new GraphQLException("Użytkownik jest już uczestnikiem turnieju.");
        }

        Participants.Add(user);
    }

    [GraphQLIgnore]
    public void Start()
    {
        if (Status != "Pending")
        {
            throw new GraphQLException("Turniej został już rozpoczęty.");
        }
        if (Bracket.Matches.Count == 0)
        {
            Bracket.GenerateBracket(Participants);
        }

        Status = "InProgress";
    }

    [GraphQLIgnore]
    public void Finish()
    {
        if (Status != "InProgress" || Bracket.Matches.Count == 0 || Bracket.Matches.Any(match => match.Winner is null))
        {
            throw new GraphQLException("Turniej można zakończyć po rozstrzygnięciu wszystkich meczów.");
        }

        Status = "Finished";
    }
}
