using Microsoft.Extensions.DependencyInjection;
using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Infrastructure;
using MyDesktopApplication.Infrastructure.Context;
using MyDesktopApplication.Infrastructure.Observability;
using MyDesktopApplication.Shared;
using MyDesktopApplication.Shared.ViewModels;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.UI.Tests;

public sealed class AppCompositionTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("countryquiz-app-");

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        _folder.Delete(recursive: true);
    }

    [Fact]
    public async Task WholeApp_StoresAnAnswerWithItsContext()
    {
        await using var services = BuildApp();
        services.InitializeDatabase();
        var shell = services.GetRequiredService<ShellViewModel>();
        await shell.InitializeAsync();

        shell.Quiz.SelectCountryCommand.Execute("1");
        shell.Swipe.LikeCommand.Execute(null);
        await shell.FlushAsync();

        var ct = TestContext.Current.CancellationToken;
        var answer = (await services.GetRequiredService<IQuizAnswerRepository>().GetForUserAsync("default", ct)).ShouldHaveSingleItem();
        answer.Context.ShouldNotBeNull();
        answer.Context.Location.Status.ShouldNotBe(CaptureStatus.Captured);
        answer.Context.Sensors.Count.ShouldBe(10);
        (await services.GetRequiredService<ISwipeVoteRepository>().CountAsync("default", ct)).ShouldBe(1);
    }

    [Fact]
    public async Task WholeApp_RemembersSettingsAfterARestart()
    {
        await using (var first = BuildApp())
        {
            first.InitializeDatabase();
            var shell = first.GetRequiredService<ShellViewModel>();
            await shell.InitializeAsync();
            shell.Preferences.ReduceMotion = true;
            await shell.FlushAsync();
        }

        await using var second = BuildApp();
        second.InitializeDatabase();
        var restarted = second.GetRequiredService<ShellViewModel>();
        await restarted.InitializeAsync();

        restarted.Preferences.ReduceMotion.ShouldBeTrue();
        restarted.Swipe.Preferences.ShouldBeSameAs(restarted.Preferences);
    }

    private ServiceProvider BuildApp()
    {
        var services = new ServiceCollection();
        services.AddInfrastructure(Path.Combine(_folder.FullName, "countryquiz.db"));
        services.AddObservability();
        services.AddSingleton(Substitute.For<IFeedbackService>());
        services.AddSingleton<IContextCapturer, DesktopContextCapturer>();
        services.AddCountryQuizApp();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }
}
