using Microsoft.AspNetCore.Identity;
using SportQuestParty.Models;

namespace SportQuestParty.Data
{
    /// <summary>
    /// Fills an empty database with demo data so the system can be presented straight away.
    /// Demo logins:  admin / admin123   |   ali, abu, siti, meiling, raj / 123456
    /// </summary>
    public static class DbSeeder
    {
        public static void Seed(ApplicationDbContext db)
        {
            if (db.Users.Any()) return;

            var hasher = new PasswordHasher<User>();
            User NewUser(string name, UserRole role, string pwd, string color, string hat, string face,
                         int xp, int coins, int wins, int losses)
            {
                var u = new User
                {
                    Username = name,
                    Email = $"{name}@sportquest.my",
                    Role = role,
                    TotalXP = xp,
                    Coins = coins,
                    Wins = wins,
                    Losses = losses,
                    CreatedAt = DateTime.Now.AddDays(-14),
                    Avatar = new Avatar { BodyColor = color, HatStyle = hat, FaceStyle = face }
                };
                u.Level = u.CalculateLevel();
                u.PasswordHash = hasher.HashPassword(u, pwd);
                return u;
            }

            var admin = NewUser("admin", UserRole.Admin, "admin123", "#2C2C2A", "Crown", "Cool", 0, 0, 0, 0);
            var ali = NewUser("ali", UserRole.Player, "123456", "#378ADD", "Cap", "Smile", 880, 140, 7, 3);
            var abu = NewUser("abu", UserRole.Player, "123456", "#D85A30", "Beanie", "Fierce", 760, 120, 6, 4);
            var siti = NewUser("siti", UserRole.Player, "123456", "#D4537E", "Headband", "Wink", 920, 160, 8, 2);
            var meiling = NewUser("meiling", UserRole.Player, "123456", "#1D9E75", "None", "Cool", 640, 90, 5, 5);
            var raj = NewUser("raj", UserRole.Player, "123456", "#BA7517", "Cap", "Smile", 450, 60, 3, 6);
            db.Users.AddRange(admin, ali, abu, siti, meiling, raj);

            var soccer = new GameMode
            {
                ModeName = "Finger Soccer",
                SportType = "Football",
                Description = "Turn-based table football. Drag a disc back, release to shoot. First to the goal target wins.",
                MinPlayers = 1, MaxPlayers = 2, DurationSec = 300, GoalsToWin = 3,
                WinXP = 100, WinCoins = 20, IsActive = true
            };
            var soccerQuick = new GameMode
            {
                ModeName = "Finger Soccer – Quick",
                SportType = "Football",
                Description = "Short 2-minute match, first goal wins. Great for presentations.",
                MinPlayers = 1, MaxPlayers = 2, DurationSec = 120, GoalsToWin = 1,
                WinXP = 50, WinCoins = 10, IsActive = true
            };
            var badminton = new GameMode
            {
                ModeName = "Badminton Rally",
                SportType = "Badminton",
                Description = "Coming soon: aim the shuttle, race to the landing spot.",
                MinPlayers = 2, MaxPlayers = 2, DurationSec = 300, GoalsToWin = 5,
                WinXP = 100, WinCoins = 20, IsActive = false
            };
            db.GameModes.AddRange(soccer, soccerQuick, badminton);
            db.SaveChanges();

            var room1 = new Room { HostUserId = ali.UserId, GameModeId = soccer.GameModeId, RoomCode = "4821", RoomName = "Ali's Arena", MaxPlayers = 2 };
            var room2 = new Room { HostUserId = siti.UserId, GameModeId = soccerQuick.GameModeId, RoomCode = "7310", RoomName = "FSKTM Friendly", MaxPlayers = 2 };
            db.Rooms.AddRange(room1, room2);
            db.SaveChanges();

            void AddMatch(Room room, GameMode mode, User a, User b, int sa, int sb, int daysAgo)
            {
                var start = DateTime.Now.AddDays(-daysAgo).AddHours(-2);
                var m = new Match
                {
                    RoomId = room.RoomId, GameModeId = mode.GameModeId,
                    TeamAScore = sa, TeamBScore = sb, Status = MatchStatus.Finished,
                    StartedAt = start, EndedAt = start.AddMinutes(4)
                };
                m.WinningTeam = m.DecideWinner();
                MatchResult Res(Team t) => m.WinningTeam == null ? MatchResult.Draw : m.WinningTeam == t ? MatchResult.Win : MatchResult.Lose;
                int Xp(MatchResult r) => r == MatchResult.Win ? mode.WinXP : r == MatchResult.Draw ? mode.WinXP / 2 : mode.WinXP / 4;
                var ra = Res(Team.A); var rb = Res(Team.B);
                m.Players.Add(new MatchPlayer { UserId = a.UserId, Team = Team.A, Goals = sa, Result = ra, XPEarned = Xp(ra), CoinsEarned = ra == MatchResult.Win ? mode.WinCoins : 0 });
                m.Players.Add(new MatchPlayer { UserId = b.UserId, Team = Team.B, Goals = sb, Result = rb, XPEarned = Xp(rb), CoinsEarned = rb == MatchResult.Win ? mode.WinCoins : 0 });
                db.Matches.Add(m);
            }
            AddMatch(room1, soccer, ali, abu, 3, 1, 6);
            AddMatch(room1, soccer, siti, ali, 3, 2, 5);
            AddMatch(room2, soccerQuick, meiling, raj, 1, 0, 4);
            AddMatch(room2, soccerQuick, abu, siti, 0, 1, 3);
            AddMatch(room1, soccer, raj, meiling, 2, 3, 2);
            AddMatch(room1, soccer, ali, meiling, 3, 0, 1);
            db.SaveChanges();
        }
    }
}
