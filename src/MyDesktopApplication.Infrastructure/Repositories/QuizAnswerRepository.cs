using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Infrastructure.Data;

namespace MyDesktopApplication.Infrastructure.Repositories;

public sealed class QuizAnswerRepository : EventRepository<QuizAnswer>, IQuizAnswerRepository
{
    public QuizAnswerRepository(IDbContextFactory<AppDbContext> contexts) : base(contexts, answer => answer.AnsweredAt)
    {
    }

    public async Task AddAsync(QuizAnswer answer, GameState progress, CancellationToken ct = default)
    {
        await using var context = await Contexts.CreateDbContextAsync(ct);
        context.QuizAnswers.Add(answer);
        await GameStateRepository.UpsertAsync(context, progress, ct);
        await context.SaveChangesAsync(ct);
    }
}
