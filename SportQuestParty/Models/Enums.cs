namespace SportQuestParty.Models
{
    public enum UserRole { Admin, Player }

    public enum RoomStatus { Waiting, Playing, Closed }

    public enum MatchStatus { InProgress, Finished, Abandoned }

    // Team A = Red (bottom), Team B = Blue (top)
    public enum Team { A, B }

    public enum MatchResult { Win, Lose, Draw }
}
