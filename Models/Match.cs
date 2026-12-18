using HotChocolate;
namespace TournamentApi.Models;

public class Match
{
    public int Id { get; set; }
    public int BracketId { get; set; }
    public int Round { get; set; }
    [GraphQLIgnore]
    public int Position { get; set; }
    public int? Player1Id { get; set; }
    public User? Player1 { get; set; }
    public int? Player2Id { get; set; }
    public User? Player2 { get; set; }
    public int? WinnerId { get; set; }
    public User? Winner { get; set; }

    [GraphQLIgnore]
    public void Play(User winner)
    {
        if (Winner is not null)
        {
            throw new GraphQLException("Mecz został już rozstrzygnięty.");
        }
        if (Player1 is null || Player2 is null)
        {
            throw new GraphQLException("Oczekiwanie na obu zawodników.");
        }
        if (winner.Id != Player1.Id && winner.Id != Player2.Id)
        {
            throw new GraphQLException("Zwycięzca musi być jednym z zawodników.");
        }

        Winner = winner;
    }
}
