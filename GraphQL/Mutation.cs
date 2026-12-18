using HotChocolate;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Mail;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TournamentApi.Data;
using TournamentApi.Models;

namespace TournamentApi.GraphQL;

public class Mutation
{
    public User Register(string firstName, string lastName, string email, string password,
        [Service] IDbContextFactory<TournamentContext> factory, [Service] IPasswordHasher<User> passwordHasher)
    {
        email = email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) ||
            !MailAddress.TryCreate(email, out var address) || address.Address != email || string.IsNullOrWhiteSpace(password))
        {
            throw new GraphQLException("Niepoprawne dane rejestracji.");
        }

        using var context = factory.CreateDbContext();
        using var transaction = context.Database.BeginTransaction();
        if (context.Users.Any(user => user.Email == email))
        {
            throw new GraphQLException("Konto z tym adresem już istnieje.");
        }

        var user = new User { FirstName = firstName.Trim(), LastName = lastName.Trim(), Email = email };
        user.PasswordHash = passwordHasher.HashPassword(user, password);
        context.Users.Add(user);
        context.SaveChanges();
        transaction.Commit();
        return user;
    }

    public string Login(string email, string password, [Service] IDbContextFactory<TournamentContext> factory,
        [Service] IPasswordHasher<User> passwordHasher, [Service] SigningCredentials signingCredentials)
    {
        email = email.Trim().ToLowerInvariant();
        using var context = factory.CreateDbContext();
        var user = context.Users.SingleOrDefault(user => user.Email == email);
        if (user is null || passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            throw new GraphQLException("Niepoprawny e-mail lub hasło.");
        }

        var claim = new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString());
        var token = new JwtSecurityToken(issuer: "TournamentApi", audience: "TournamentApi", claims: [claim],
            expires: DateTime.UtcNow.AddHours(1), signingCredentials: signingCredentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public Tournament CreateTournament(string name, DateOnly startDate, [Service] IDbContextFactory<TournamentContext> factory)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new GraphQLException("Podaj nazwę turnieju.");
        }

        using var context = factory.CreateDbContext();
        var tournament = new Tournament { Name = name.Trim(), StartDate = startDate };
        context.Tournaments.Add(tournament);
        context.SaveChanges();
        return tournament;
    }

    public Tournament AddParticipant(int tournamentId, int userId, [Service] IDbContextFactory<TournamentContext> factory)
    {
        using var context = factory.CreateDbContext();
        using var transaction = context.Database.BeginTransaction();
        var tournament = FindTournament(context, tournamentId);
        var user = FindUser(context, userId);
        tournament.AddParticipant(user);
        context.SaveChanges();
        transaction.Commit();
        return tournament;
    }

    public Bracket GenerateBracket(int bracketId, [Service] IDbContextFactory<TournamentContext> factory, List<int>? participantIds = null)
    {
        using var context = factory.CreateDbContext();
        using var transaction = context.Database.BeginTransaction();
        var tournament = context.Tournaments.AsSplitQuery().SingleOrDefault(tournament => tournament.Bracket.Id == bracketId)
            ?? throw new GraphQLException("Nie znaleziono drabinki.");
        if (tournament.Status != "Pending" || tournament.Bracket.Matches.Count > 0)
        {
            throw new GraphQLException("Drabinkę można utworzyć przed rozpoczęciem turnieju.");
        }

        if (participantIds is not null)
        {
            if (participantIds.Distinct().Count() != participantIds.Count)
            {
                throw new GraphQLException("Lista uczestników zawiera powtórzenia.");
            }
            var participants = participantIds.Select(id => FindUser(context, id)).ToList();
            tournament.Participants = participants;
        }

        tournament.Bracket.GenerateBracket(tournament.Participants);
        context.SaveChanges();
        transaction.Commit();
        return tournament.Bracket;
    }

    [GraphQLName("getMatchesForRound")]
    public List<Match> GetMatchesForRound(int bracketId, int round, [Service] IDbContextFactory<TournamentContext> factory)
    {
        using var context = factory.CreateDbContext();
        var bracket = context.Brackets.AsNoTracking().SingleOrDefault(bracket => bracket.Id == bracketId)
            ?? throw new GraphQLException("Nie znaleziono drabinki.");
        return bracket.GetMatchesForRound(round);
    }

    public Tournament Start(int tournamentId, [Service] IDbContextFactory<TournamentContext> factory)
    {
        using var context = factory.CreateDbContext();
        using var transaction = context.Database.BeginTransaction();
        var tournament = FindTournament(context, tournamentId);
        tournament.Start();
        context.SaveChanges();
        transaction.Commit();
        return tournament;
    }

    public Match Play(int matchId, int winnerId, [Service] IDbContextFactory<TournamentContext> factory)
    {
        using var context = factory.CreateDbContext();
        using var transaction = context.Database.BeginTransaction();
        var tournament = context.Tournaments.AsSplitQuery()
            .SingleOrDefault(tournament => tournament.Bracket.Matches.Any(match => match.Id == matchId))
            ?? throw new GraphQLException("Nie znaleziono meczu.");
        if (tournament.Status != "InProgress")
        {
            throw new GraphQLException("Turniej musi być w trakcie rozgrywek.");
        }

        var winner = FindUser(context, winnerId);
        var match = tournament.Bracket.Matches.Single(match => match.Id == matchId);
        match.Play(winner);
        tournament.Bracket.AdvanceWinner(match);
        context.SaveChanges();
        transaction.Commit();
        return match;
    }

    public Tournament Finish(int tournamentId, [Service] IDbContextFactory<TournamentContext> factory)
    {
        using var context = factory.CreateDbContext();
        using var transaction = context.Database.BeginTransaction();
        var tournament = FindTournament(context, tournamentId);
        tournament.Finish();
        context.SaveChanges();
        transaction.Commit();
        return tournament;
    }

    private static Tournament FindTournament(TournamentContext context, int id)
    {
        return context.Tournaments.AsSplitQuery().SingleOrDefault(tournament => tournament.Id == id)
            ?? throw new GraphQLException("Nie znaleziono turnieju.");
    }

    private static User FindUser(TournamentContext context, int id)
    {
        return context.Users.Find(id) ?? throw new GraphQLException("Nie znaleziono użytkownika.");
    }
}
