using HotChocolate;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HotChocolate.Authorization;
using Microsoft.EntityFrameworkCore;
using TournamentApi.Data;
using TournamentApi.Models;

namespace TournamentApi.GraphQL;

public class Query
{
    public List<Tournament> GetTournaments([Service] IDbContextFactory<TournamentContext> factory)
    {
        using var context = factory.CreateDbContext();
        return context.Tournaments.AsNoTracking().AsSplitQuery().OrderBy(tournament => tournament.Id).ToList();
    }

    public Tournament? GetTournament(int id, [Service] IDbContextFactory<TournamentContext> factory)
    {
        using var context = factory.CreateDbContext();
        return context.Tournaments.AsNoTracking().AsSplitQuery().SingleOrDefault(tournament => tournament.Id == id);
    }

    public List<User> GetUsers([Service] IDbContextFactory<TournamentContext> factory)
    {
        using var context = factory.CreateDbContext();
        return context.Users.AsNoTracking().OrderBy(user => user.Id).ToList();
    }

    public List<Match> GetMatches([Service] IDbContextFactory<TournamentContext> factory)
    {
        using var context = factory.CreateDbContext();
        return context.Matches.AsNoTracking().OrderBy(match => match.Id).ToList();
    }

    [GraphQLName("getMatchesForRound")]
    public List<Match> GetMatchesForRound(int bracketId, int round, [Service] IDbContextFactory<TournamentContext> factory)
    {
        using var context = factory.CreateDbContext();
        return context.Matches.AsNoTracking().Where(match => match.BracketId == bracketId && match.Round == round)
            .OrderBy(match => match.Position).ToList();
    }

    [Authorize]
    public List<Match> GetMyMatches([Service] IHttpContextAccessor http, [Service] IDbContextFactory<TournamentContext> factory)
    {
        var subject = http.HttpContext?.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(subject, out int userId))
        {
            throw new GraphQLException("Wymagane jest zalogowanie.");
        }

        using var context = factory.CreateDbContext();
        return context.Matches.AsNoTracking().Where(match => match.Player1Id == userId || match.Player2Id == userId)
            .OrderBy(match => match.Round).ThenBy(match => match.Id).ToList();
    }
}
