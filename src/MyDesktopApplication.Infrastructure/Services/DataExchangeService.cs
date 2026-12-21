using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Infrastructure.Data;

namespace MyDesktopApplication.Infrastructure.Services;

public sealed class DataExchangeService : IDataExchangeService
{
    private const int CurrentVersion = 1;
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    private readonly AppDbContext _context;

    public DataExchangeService(AppDbContext context) => _context = context;

    public async Task<string> ExportAsync(string userId, CancellationToken ct = default)
    {
        var gameState = await _context.GameStates.AsNoTracking()
            .FirstOrDefaultAsync(g => g.UserId == userId, ct);
        var swipes = await _context.SwipeVotes.AsNoTracking()
            .Where(v => v.UserId == userId).OrderBy(v => v.VotedAt).ToListAsync(ct);
        var matches = await _context.MatchVotes.AsNoTracking()
            .Where(v => v.UserId == userId).OrderBy(v => v.VotedAt).ToListAsync(ct);

        var document = new ExportDocument
        {
            Version = CurrentVersion,
            ExportedAt = DateTime.UtcNow,
            UserId = userId,
            GameState = gameState is null ? null : GameStateDto.From(gameState),
            SwipeVotes = swipes.Select(s => new SwipeVoteDto { CountryCode = s.CountryCode, Liked = s.Liked, VotedAt = s.VotedAt }).ToList(),
            MatchVotes = matches.Select(m => new MatchVoteDto { WinnerCode = m.WinnerCode, LoserCode = m.LoserCode, VotedAt = m.VotedAt }).ToList()
        };

        return JsonSerializer.Serialize(document, Options);
    }

    public async Task<DataImportResult> ImportAsync(string userId, string json, CancellationToken ct = default)
    {
        var document = JsonSerializer.Deserialize<ExportDocument>(json, Options)
            ?? throw new InvalidDataException("The import file is empty or invalid.");

        var existingSwipes = await _context.SwipeVotes.Where(v => v.UserId == userId).ToListAsync(ct);
        _context.SwipeVotes.RemoveRange(existingSwipes);
        var existingMatches = await _context.MatchVotes.Where(v => v.UserId == userId).ToListAsync(ct);
        _context.MatchVotes.RemoveRange(existingMatches);

        var swipeVotes = document.SwipeVotes ?? [];
        foreach (var s in swipeVotes)
            _context.SwipeVotes.Add(new SwipeVote { UserId = userId, CountryCode = s.CountryCode, Liked = s.Liked, VotedAt = s.VotedAt });

        var matchVotes = document.MatchVotes ?? [];
        foreach (var m in matchVotes)
            _context.MatchVotes.Add(new MatchVote { UserId = userId, WinnerCode = m.WinnerCode, LoserCode = m.LoserCode, VotedAt = m.VotedAt });

        if (document.GameState is { } stateDto)
        {
            var gameState = await _context.GameStates.FirstOrDefaultAsync(g => g.UserId == userId, ct);
            if (gameState is null)
            {
                gameState = new GameState { UserId = userId };
                _context.GameStates.Add(gameState);
            }
            stateDto.ApplyTo(gameState);
        }

        await _context.SaveChangesAsync(ct);
        return new DataImportResult(swipeVotes.Count, matchVotes.Count);
    }

    private sealed class ExportDocument
    {
        public int Version { get; set; }
        public DateTime ExportedAt { get; set; }
        public string UserId { get; set; } = "default";
        public GameStateDto? GameState { get; set; }
        public List<SwipeVoteDto>? SwipeVotes { get; set; }
        public List<MatchVoteDto>? MatchVotes { get; set; }
    }

    private sealed class GameStateDto
    {
        public int CurrentScore { get; set; }
        public int HighScore { get; set; }
        public int CurrentStreak { get; set; }
        public int BestStreak { get; set; }
        public int TotalCorrect { get; set; }
        public int TotalAnswered { get; set; }
        public QuestionType? SelectedQuestionType { get; set; }

        public static GameStateDto From(GameState state) => new()
        {
            CurrentScore = state.CurrentScore,
            HighScore = state.HighScore,
            CurrentStreak = state.CurrentStreak,
            BestStreak = state.BestStreak,
            TotalCorrect = state.TotalCorrect,
            TotalAnswered = state.TotalAnswered,
            SelectedQuestionType = state.SelectedQuestionType
        };

        public void ApplyTo(GameState state)
        {
            state.CurrentScore = CurrentScore;
            state.HighScore = HighScore;
            state.CurrentStreak = CurrentStreak;
            state.BestStreak = BestStreak;
            state.TotalCorrect = TotalCorrect;
            state.TotalAnswered = TotalAnswered;
            state.SelectedQuestionType = SelectedQuestionType;
            state.UpdatedAt = DateTime.UtcNow;
        }
    }

    private sealed class SwipeVoteDto
    {
        public string CountryCode { get; set; } = string.Empty;
        public bool Liked { get; set; }
        public DateTime VotedAt { get; set; }
    }

    private sealed class MatchVoteDto
    {
        public string WinnerCode { get; set; } = string.Empty;
        public string LoserCode { get; set; } = string.Empty;
        public DateTime VotedAt { get; set; }
    }
}
