using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Exchange;

namespace MyDesktopApplication.Core.Interfaces;

public interface IGameTelemetry
{
    void RecordQuestionGenerated(QuestionType questionType);
    void RecordAnswer(bool isCorrect, QuestionType questionType);
    void RecordGameReset();
    void RecordHistoryDeleted(int records);
    void RecordSwipe(bool liked);
    void RecordMatch();
    void RecordContextCaptured(ContextSnapshot snapshot, TimeSpan elapsed);
    void RecordExport(BackupFormat format, bool succeeded);
    void RecordImport(BackupFormat format, ImportOutcome outcome);
    void RecordSettingChanged(string name, bool value);
    void RecordSaveFailed(string recordType);
}
