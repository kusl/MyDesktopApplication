using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Core.Interfaces;

public interface IQuizAnswerRepository : IEventRepository<QuizAnswer>
{
    Task AddAsync(QuizAnswer answer, GameState progress, CancellationToken ct = default);
}
