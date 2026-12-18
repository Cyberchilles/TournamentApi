using Microsoft.EntityFrameworkCore;
using TournamentApi.Models;

namespace TournamentApi.Data;

public class TournamentContext(DbContextOptions<TournamentContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Tournament> Tournaments => Set<Tournament>();
    public DbSet<Bracket> Brackets => Set<Bracket>();
    public DbSet<Match> Matches => Set<Match>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(user => user.Email).IsUnique();
        modelBuilder.Entity<Tournament>().HasMany(tournament => tournament.Participants).WithMany();
        modelBuilder.Entity<Tournament>().HasOne(tournament => tournament.Bracket)
            .WithOne().HasForeignKey<Bracket>(bracket => bracket.TournamentId).IsRequired();
        modelBuilder.Entity<Bracket>().HasMany(bracket => bracket.Matches).WithOne().HasForeignKey(match => match.BracketId);

        modelBuilder.Entity<Match>().HasOne(match => match.Player1).WithMany().HasForeignKey(match => match.Player1Id);
        modelBuilder.Entity<Match>().HasOne(match => match.Player2).WithMany().HasForeignKey(match => match.Player2Id);
        modelBuilder.Entity<Match>().HasOne(match => match.Winner).WithMany().HasForeignKey(match => match.WinnerId);

        modelBuilder.Entity<Tournament>().Navigation(tournament => tournament.Participants).AutoInclude();
        modelBuilder.Entity<Tournament>().Navigation(tournament => tournament.Bracket).AutoInclude();
        modelBuilder.Entity<Bracket>().Navigation(bracket => bracket.Matches).AutoInclude();
        modelBuilder.Entity<Match>().Navigation(match => match.Player1).AutoInclude();
        modelBuilder.Entity<Match>().Navigation(match => match.Player2).AutoInclude();
        modelBuilder.Entity<Match>().Navigation(match => match.Winner).AutoInclude();
    }
}
