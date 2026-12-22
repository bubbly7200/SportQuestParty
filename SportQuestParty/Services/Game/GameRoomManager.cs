using System.Collections.Concurrent;

namespace SportQuestParty.Services.Game
{
    /// <summary>Singleton that keeps every live room session in memory, keyed by room code.</summary>
    public class GameRoomManager
    {
        private readonly ConcurrentDictionary<string, GameSession> _games = new();

        public GameSession GetOrCreate(string code, Func<GameSession> factory) =>
            _games.GetOrAdd(code, _ => factory());

        public GameSession? GetGame(string code) =>
            _games.TryGetValue(code, out var g) ? g : null;

        public void RemoveGame(string code) => _games.TryRemove(code, out _);

        public IEnumerable<GameSession> ActiveGames() => _games.Values;

        public IEnumerable<GameSession> FindByConnection(string connectionId) =>
            _games.Values.Where(g => { lock (g.Sync) return g.Find(connectionId) != null; }).ToList();

        public int PlayersOnline(string code)
        {
            var g = GetGame(code);
            if (g == null) return 0;
            lock (g.Sync) return g.Players.Count;
        }
    }
}
