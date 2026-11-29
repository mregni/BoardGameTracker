using BoardGameTracker.Common.Entities;
using BoardGameTracker.Common.Entities.Auth;
using BoardGameTracker.Common.Entities.Helpers;
using BoardGameTracker.Common.Enums;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BoardGameTracker.Core.Datastore;

// dotnet ef migrations add <NAME> --startup-project ../BoardGameTracker.Host --output-dir DataStore/Migrations/Postgres
public class MainDbContext : IdentityDbContext<ApplicationUser>, IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; }
    public DbSet<Game> Games { get; set; }
    public DbSet<Expansion> Expansions { get; set; }
    public DbSet<GameAccessory> GameAccessories { get; set; }
    public DbSet<Manual> Manuals { get; set; }
    public DbSet<ManualChunk> ManualChunks { get; set; }
    public DbSet<GameCategory> GameCategories { get; set; }
    public DbSet<GameMechanic> GameMechanics { get; set; }
    public DbSet<Person> People { get; set; }
    public DbSet<Player> Players { get; set; }
    public DbSet<Session> Sessions { get; set; }
    public DbSet<Location> Locations { get; set; }
    public DbSet<Config> Config { get; set; }
    public DbSet<Language> Languages { get; set; }
    public DbSet<PlayerSession> PlayerSessions { get; set; }
    public DbSet<Badge> Badges { get; set; }
    public DbSet<Loan> Loans { get; set; }
    public DbSet<GameNight> GameNights { get; set; }
    public DbSet<RunningGame> RunningGames { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<OidcProvider> OidcProviders { get; set; }
    public DbSet<ExternalLogin> ExternalLogins { get; set; }
    public DbSet<OidcSession> OidcSessions { get; set; }
    public DbSet<StorageLocation> StorageLocations { get; set; }

    public MainDbContext(DbContextOptions<MainDbContext> options) : base(options)
    {
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeValueConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcNullableDateTimeValueConverter>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        ConfigureValueObjects(builder);
        BuildGame(builder);
        BuildManualChunks(builder);
        BuildGameSessions(builder);
        BuildPlayer(builder);
        BuildBadges(builder);
        BuildLoans(builder);
        BuildGameNights(builder);
        BuildStorage(builder);
        BuildAuthEntities(builder);
        BuildConfig(builder);

        SeedDatabase(builder);
    }

    private static void BuildStorage(ModelBuilder builder)
    {
        builder.Entity<StorageLocation>()
            .HasOne(x => x.Location)
            .WithMany(x => x.StorageLocations)
            .HasForeignKey(x => x.LocationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<StorageLocation>()
            .HasMany(x => x.Children)
            .WithOne(x => x.Parent)
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<StorageLocation>()
            .Property(x => x.Name)
            .HasMaxLength(200);

        builder.Entity<Game>()
            .HasOne<Location>()
            .WithMany(x => x.StoredGames)
            .HasForeignKey(x => x.StoredAtLocationId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Game>()
            .HasOne<StorageLocation>()
            .WithMany()
            .HasForeignKey(x => x.StorageLocationId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Expansion>()
            .HasOne<Location>()
            .WithMany(x => x.StoredExpansions)
            .HasForeignKey(x => x.StoredAtLocationId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Expansion>()
            .HasOne<StorageLocation>()
            .WithMany()
            .HasForeignKey(x => x.StorageLocationId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    private static void BuildConfig(ModelBuilder builder)
    {
        builder.Entity<Config>()
            .HasIndex(x => x.Key)
            .IsUnique();
    }

    private static void ConfigureValueObjects(ModelBuilder builder)
    {
        builder.Entity<Game>()
            .OwnsOne(g => g.BuyingPrice, cost =>
            {
                cost.Property(c => c.Amount)
                    .HasColumnName(nameof(Game.BuyingPrice))
                    .HasPrecision(18, 2)
                    .IsRequired();
            });

        builder.Entity<Game>()
            .OwnsOne(g => g.SoldPrice, cost =>
            {
                cost.Property(c => c.Amount)
                    .HasColumnName(nameof(Game.SoldPrice))
                    .HasPrecision(18, 2)
                    .IsRequired();
            });

        builder.Entity<Expansion>()
            .OwnsOne(e => e.BuyingPrice, cost =>
            {
                cost.Property(c => c.Amount)
                    .HasColumnName(nameof(Expansion.BuyingPrice))
                    .HasPrecision(18, 2)
                    .IsRequired();
            });

        builder.Entity<Expansion>()
            .OwnsOne(e => e.SoldPrice, cost =>
            {
                cost.Property(c => c.Amount)
                    .HasColumnName(nameof(Expansion.SoldPrice))
                    .HasPrecision(18, 2)
                    .IsRequired();
            });

        builder.Entity<Game>()
            .OwnsOne(g => g.Rating, cost =>
            {
                cost.Property(c => c.Value)
                    .HasColumnName(nameof(Game.Rating))
                    .HasPrecision(18, 2)
                    .IsRequired();
            });

        builder.Entity<Game>()
            .OwnsOne(g => g.Weight, cost =>
            {
                cost.Property(c => c.Value)
                    .HasColumnName(nameof(Game.Weight))
                    .HasPrecision(18, 2)
                    .IsRequired();
            });

        builder.Entity<Game>()
            .OwnsOne(x => x.PlayerCount, pcr =>
            {
                pcr.Property(p => p.Min).HasColumnName("MinPlayers");
                pcr.Property(p => p.Max).HasColumnName("MaxPlayers");
            });

        builder.Entity<Game>()
            .OwnsOne(x => x.PlayTime, ptr =>
            {
                ptr.Property(p => p.MinMinutes).HasColumnName("MinPlayTime");
                ptr.Property(p => p.MaxMinutes).HasColumnName("MaxPlayTime");
            });
    }

    private static void BuildLoans(ModelBuilder builder)
    {
        builder.Entity<Loan>()
            .HasOne(x => x.Game)
            .WithMany(x => x.Loans)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Loan>()
            .HasOne(x => x.Player)
            .WithMany(x => x.Loans)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void BuildGameNights(ModelBuilder builder)
    {
        builder.Entity<GameNight>()
            .HasMany(x => x.SuggestedGames)
            .WithMany();

        builder.Entity<GameNight>()
            .HasMany(x => x.InvitedPlayers)
            .WithOne(x => x.GameNight)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<GameNight>()
            .HasOne(x => x.Host)
            .WithMany()
            .HasForeignKey(x => x.HostId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<GameNight>()
            .HasOne(x => x.Location)
            .WithMany(x => x.GameNights)
            .HasForeignKey(x => x.LocationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<GameNight>()
            .HasMany(x => x.Sessions)
            .WithOne(x => x.GameNight)
            .HasForeignKey(x => x.GameNightId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<GameNight>()
            .HasMany(x => x.RunningGames)
            .WithOne(x => x.GameNight)
            .HasForeignKey(x => x.GameNightId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<RunningGame>()
            .HasOne(x => x.Game)
            .WithMany()
            .HasForeignKey(x => x.GameId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<RunningGame>()
            .HasMany(x => x.Players)
            .WithOne(x => x.RunningGame)
            .HasForeignKey(x => x.RunningGameId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<RunningGamePlayer>()
            .HasKey(x => new { x.RunningGameId, x.PlayerId });

        builder.Entity<RunningGamePlayer>()
            .HasOne(x => x.Player)
            .WithMany()
            .HasForeignKey(x => x.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<GameNight>()
            .HasMany(x => x.Attendance)
            .WithOne(x => x.GameNight)
            .HasForeignKey(x => x.GameNightId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<GameNightAttendance>()
            .ToTable("GameNightAttendance")
            .HasKey(x => new { x.GameNightId, x.PlayerId });

        builder.Entity<GameNightAttendance>()
            .HasOne(x => x.Player)
            .WithMany()
            .HasForeignKey(x => x.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<GameNightRsvp>()
            .Property(x => x.State)
            .HasConversion<string>();

        builder.Entity<GameNightRsvp>()
            .HasIndex(x => new { x.GameNightId, x.PlayerId })
            .IsUnique();
    }

    private static void BuildGame(ModelBuilder builder)
    {
        builder.Entity<Game>()
            .HasIndex(x => x.BggId)
            .IsUnique();

        builder.Entity<Game>()
            .HasMany(x => x.Expansions)
            .WithOne(x => x.Game)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Game>()
            .HasMany(x => x.Sessions)
            .WithOne(x => x.Game)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Game>()
            .HasMany(x => x.Categories)
            .WithMany(x => x.Games);

        builder.Entity<Game>()
            .HasMany(x => x.Mechanics)
            .WithMany(x => x.Games);

        builder.Entity<Game>()
            .HasMany(x => x.People)
            .WithMany(x => x.Games);

        builder.Entity<GameCategory>()
            .HasIndex(x => x.Name)
            .IsUnique();

        builder.Entity<GameMechanic>()
            .HasIndex(x => x.Name)
            .IsUnique();

        builder.Entity<Person>()
            .HasIndex(x => new { x.Name, x.Type })
            .IsUnique();

        builder.Entity<Game>()
            .HasMany(x => x.Accessories)
            .WithOne(x => x.Game)
            .HasForeignKey(x => x.GameId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Game>()
            .HasMany(x => x.Manuals)
            .WithOne(x => x.Game)
            .HasForeignKey(x => x.GameId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private void BuildManualChunks(ModelBuilder builder)
    {
        builder.Entity<Manual>()
            .Property(x => x.IndexStatus)
            .HasConversion<string>();

        var chunk = builder.Entity<ManualChunk>();
        chunk
            .HasOne(x => x.Manual)
            .WithMany(x => x.Chunks)
            .HasForeignKey(x => x.ManualId)
            .OnDelete(DeleteBehavior.Cascade);
        chunk.HasIndex(x => x.GameId);

        if (Database.IsNpgsql())
        {
            builder.HasPostgresExtension("vector");
            chunk.Property(x => x.Embedding).HasColumnType("vector(1024)");
            chunk
                .HasIndex(x => x.Embedding)
                .HasMethod("hnsw")
                .HasOperators("vector_cosine_ops");
        }
        else
        {
            chunk.Ignore(x => x.Embedding);
        }
    }

    private static void BuildGameSessions(ModelBuilder builder)
    {
        builder.Entity<Session>()
            .HasOne(x => x.Location)
            .WithMany(x => x.Sessions)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Session>()
            .HasMany(x => x.Expansions)
            .WithMany(x => x.Sessions);

        builder.Entity<Session>()
            .HasMany(x => x.PlayerSessions)
            .WithOne(x => x.Session)
            .HasForeignKey(x => x.SessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Session>()
            .HasIndex(x => new { x.GameId, x.Start });

        builder.Entity<PlayerSession>()
            .HasKey(x => new {x.PlayerId, PlayId = x.SessionId});
    }

    private static void BuildPlayer(ModelBuilder builder)
    {
        builder.Entity<Player>()
            .Property(x => x.ImageSource)
            .HasConversion<string>()
            .HasDefaultValue(PlayerImageSource.None)
            .HasSentinel(PlayerImageSource.None);

        builder.Entity<Player>()
            .HasMany(x => x.PlayerSessions)
            .WithOne(x => x.Player)
            .HasForeignKey(x => x.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Player>()
            .HasMany(x => x.Badges)
            .WithMany(x => x.Players)
            .UsingEntity<PlayerBadge>(
                badge => badge.HasOne(x => x.Badge).WithMany().HasForeignKey(x => x.BadgeId),
                player => player.HasOne(x => x.Player).WithMany(x => x.PlayerBadges).HasForeignKey(x => x.PlayerId),
                join =>
                {
                    join.ToTable("BadgePlayer");
                    join.HasKey(x => new { x.BadgeId, x.PlayerId });
                    join.Property(x => x.BadgeId).HasColumnName("BadgesId");
                    join.Property(x => x.PlayerId).HasColumnName("PlayersId");
                });

        builder.Entity<Player>()
            .HasMany(x => x.GameNightRsvps)
            .WithOne(x => x.Player)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void BuildBadges(ModelBuilder builder)
    {
        builder.Entity<Badge>()
            .Property(x => x.Level)
            .HasConversion<string>();

        builder.Entity<Badge>()
            .Property(x => x.Type)
            .HasConversion<string>();
    }

    private static void BuildAuthEntities(ModelBuilder builder)
    {
        // Place all Identity tables in the "auth" schema
        builder.Entity<ApplicationUser>().ToTable("AspNetUsers", "auth");
        builder.Entity<IdentityRole>().ToTable("AspNetRoles", "auth");
        builder.Entity<IdentityUserRole<string>>().ToTable("AspNetUserRoles", "auth");
        builder.Entity<IdentityUserClaim<string>>().ToTable("AspNetUserClaims", "auth");
        builder.Entity<IdentityUserLogin<string>>().ToTable("AspNetUserLogins", "auth");
        builder.Entity<IdentityRoleClaim<string>>().ToTable("AspNetRoleClaims", "auth");
        builder.Entity<IdentityUserToken<string>>().ToTable("AspNetUserTokens", "auth");

        // ApplicationUser -> Player relationship
        builder.Entity<ApplicationUser>()
            .HasOne(x => x.Player)
            .WithMany()
            .HasForeignKey(x => x.PlayerId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<ApplicationUser>()
            .Property(x => x.ProfileImageSource)
            .HasConversion<string>()
            .HasDefaultValue(ProfileImageSource.None)
            .HasSentinel(ProfileImageSource.None);

        builder.Entity<ApplicationUser>()
            .HasIndex(x => x.PlayerId)
            .IsUnique()
            .HasFilter("\"PlayerId\" IS NOT NULL");

        // RefreshToken
        builder.Entity<RefreshToken>().ToTable("RefreshTokens", "auth");
        builder.Entity<RefreshToken>().HasKey(x => x.Id);
        builder.Entity<RefreshToken>()
            .HasIndex(x => x.Token)
            .IsUnique();
        builder.Entity<RefreshToken>()
            .HasIndex(x => x.SessionId);
        builder.Entity<RefreshToken>()
            .Property(x => x.RevokedAt)
            .IsConcurrencyToken();
        builder.Entity<RefreshToken>()
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // ExternalLogin
        builder.Entity<ExternalLogin>().ToTable("ExternalLogins", "auth");
        builder.Entity<ExternalLogin>().HasKey(x => x.Id);
        builder.Entity<ExternalLogin>()
            .HasIndex(x => new { x.Issuer, x.ProviderKey })
            .IsUnique();
        builder.Entity<ExternalLogin>()
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // OidcProvider
        builder.Entity<OidcProvider>().ToTable("OidcProviders", "auth");
        builder.Entity<OidcProvider>().HasKey(x => x.Id);

        builder.Entity<OidcSession>().ToTable("OidcSessions", "auth");
        builder.Entity<OidcSession>().HasKey(x => x.Id);
        builder.Entity<OidcSession>()
            .HasIndex(x => x.KeyHash)
            .IsUnique();
        builder.Entity<OidcSession>()
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void SeedDatabase(ModelBuilder builder)
    {
        SeedLanguages(builder);
        SeedBadges(builder);
    }

    private static void SeedLanguages(ModelBuilder builder)
    {
        builder
            .Entity<Language>()
            .HasData(
                new Language {Id = 1, Key = "en-us", TranslationKey = "english"},
                new Language {Id = 2, Key = "nl-be", TranslationKey = "dutch-belgium"},
                new Language {Id = 3, Key = "nl-nl", TranslationKey = "dutch-netherlands"},
                new Language {Id = 4, Key = "es-es", TranslationKey = "spanish"},
                new Language {Id = 5, Key = "de-de", TranslationKey = "german"}
            );
    }

    private static void SeedBadges(ModelBuilder builder)
    {
        builder
            .Entity<Badge>()
            .HasData(
                Badge.CreateWithId(1, "different-games.green.title", "different-games.green.description", BadgeType.DifferentGames, "different-games-green.png", BadgeLevel.Green),
                Badge.CreateWithId(2, "different-games.blue.title", "different-games.blue.description", BadgeType.DifferentGames, "different-games-blue.png", BadgeLevel.Blue),
                Badge.CreateWithId(3, "different-games.red.title", "different-games.red.description", BadgeType.DifferentGames, "different-games-red.png", BadgeLevel.Red),
                Badge.CreateWithId(4, "different-games.gold.title", "different-games.gold.description", BadgeType.DifferentGames, "different-games-gold.png", BadgeLevel.Gold),
                Badge.CreateWithId(5, "sessions.green.title", "sessions.green.description", BadgeType.Sessions, "sessions-green.png", BadgeLevel.Green),
                Badge.CreateWithId(6, "sessions.blue.title", "sessions.blue.description", BadgeType.Sessions, "sessions-blue.png", BadgeLevel.Blue),
                Badge.CreateWithId(7, "sessions.red.title", "sessions.red.description", BadgeType.Sessions, "sessions-red.png", BadgeLevel.Red),
                Badge.CreateWithId(8, "sessions.gold.title", "sessions.gold.description", BadgeType.Sessions, "sessions-gold.png", BadgeLevel.Gold),
                Badge.CreateWithId(9, "wins.green.title", "wins.green.description", BadgeType.Wins, "wins-green.png", BadgeLevel.Green),
                Badge.CreateWithId(10, "wins.blue.title", "wins.blue.description", BadgeType.Wins, "wins-blue.png", BadgeLevel.Blue),
                Badge.CreateWithId(11, "wins.red.title", "wins.red.description", BadgeType.Wins, "wins-red.png", BadgeLevel.Red),
                Badge.CreateWithId(12, "wins.gold.title", "wins.gold.description", BadgeType.Wins, "wins-gold.png", BadgeLevel.Gold),
                Badge.CreateWithId(13, "duration.green.title", "duration.green.description", BadgeType.Duration, "duration-green.png", BadgeLevel.Green),
                Badge.CreateWithId(14, "duration.blue.title", "duration.blue.description", BadgeType.Duration, "duration-blue.png", BadgeLevel.Blue),
                Badge.CreateWithId(15, "duration.red.title", "duration.red.description", BadgeType.Duration, "duration-red.png", BadgeLevel.Red),
                Badge.CreateWithId(16, "duration.gold.title", "duration.gold.description", BadgeType.Duration, "duration-gold.png", BadgeLevel.Gold),
                Badge.CreateWithId(17, "win-percentage.green.title", "win-percentage.green.description", BadgeType.WinPercentage, "win-percentage-green.png", BadgeLevel.Green),
                Badge.CreateWithId(18, "win-percentage.blue.title", "win-percentage.blue.description", BadgeType.WinPercentage, "win-percentage-blue.png", BadgeLevel.Blue),
                Badge.CreateWithId(19, "win-percentage.red.title", "win-percentage.red.description", BadgeType.WinPercentage, "win-percentage-red.png", BadgeLevel.Red),
                Badge.CreateWithId(20, "win-percentage.gold.title", "win-percentage.gold.description", BadgeType.WinPercentage, "win-percentage-gold.png", BadgeLevel.Gold),
                Badge.CreateWithId(21, "solo-specialist.green.title", "solo-specialist.green.description", BadgeType.SoloSpecialist, "solo-specialist-green.png", BadgeLevel.Green),
                Badge.CreateWithId(22, "solo-specialist.blue.title", "solo-specialist.blue.description", BadgeType.SoloSpecialist, "solo-specialist-blue.png", BadgeLevel.Blue),
                Badge.CreateWithId(23, "solo-specialist.red.title", "solo-specialist.red.description", BadgeType.SoloSpecialist, "solo-specialist-red.png", BadgeLevel.Red),
                Badge.CreateWithId(24, "solo-specialist.gold.title", "solo-specialist.gold.description", BadgeType.SoloSpecialist, "solo-specialist-gold.png", BadgeLevel.Gold),
                Badge.CreateWithId(25, "winning-streak.green.title", "winning-streak.green.description", BadgeType.WinningStreak, "winning-streak-green.png", BadgeLevel.Green),
                Badge.CreateWithId(26, "winning-streak.blue.title", "winning-streak.blue.description", BadgeType.WinningStreak, "winning-streak-blue.png", BadgeLevel.Blue),
                Badge.CreateWithId(27, "winning-streak.red.title", "winning-streak.red.description", BadgeType.WinningStreak, "winning-streak-red.png", BadgeLevel.Red),
                Badge.CreateWithId(28, "winning-streak.gold.title", "winning-streak.gold.description", BadgeType.WinningStreak, "winning-streak-gold.png", BadgeLevel.Gold),
                Badge.CreateWithId(29, "social-player.green.title", "social-player.green.description", BadgeType.SocialPlayer, "social-player-green.png", BadgeLevel.Green),
                Badge.CreateWithId(30, "social-player.blue.title", "social-player.blue.description", BadgeType.SocialPlayer, "social-player-blue.png", BadgeLevel.Blue),
                Badge.CreateWithId(31, "social-player.red.title", "social-player.red.description", BadgeType.SocialPlayer, "social-player-red.png", BadgeLevel.Red),
                Badge.CreateWithId(32, "social-player.gold.title", "social-player.gold.description", BadgeType.SocialPlayer, "social-player-gold.png", BadgeLevel.Gold),
                Badge.CreateWithId(33, "close-win.title", "close-win.description", BadgeType.CloseWin, "close-win.png"),
                Badge.CreateWithId(34, "close-loss.title", "close-loss.description", BadgeType.CloseLoss, "close-loss.png"),
                Badge.CreateWithId(35, "marathon-runner.title", "marathon-runner.description", BadgeType.MarathonRunner, "marathon.png"),
                Badge.CreateWithId(36, "first-try.title", "first-try.description", BadgeType.FirstTry, "first-try.png"),
                Badge.CreateWithId(37, "learning-curve.title", "learning-curve.description", BadgeType.LearningCurve, "learning-curve.png"),
                Badge.CreateWithId(38, "monthly-goal.title", "monthly-goal.description", BadgeType.MonthlyGoal, "monthly-goal.png"),
                Badge.CreateWithId(39, "consistent-schedule.title", "consistent-schedule.description", BadgeType.ConsistentSchedule, "consistent-schedule.png")
            );
    }
}
