using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;

namespace SipatOnline.IntegrationTests.Platform;

public sealed class UseCaseRegistrationTests
{
    [Fact]
    public async Task Registers_each_use_case_as_itself_and_as_its_interface()
    {
        var services = new ServiceCollection().AddUseCases(typeof(UseCaseRegistrationTests).Assembly);
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        await using var scope = provider.CreateAsyncScope();

        var itself = scope.ServiceProvider.GetRequiredService<Echo>();
        Assert.Same(itself, scope.ServiceProvider.GetRequiredService<IUseCase<string, string>>());
        Assert.Equal("eco", (await itself.HandleAsync("eco", CancellationToken.None)).Value);
        await using var other = provider.CreateAsyncScope();
        Assert.NotSame(itself, other.ServiceProvider.GetRequiredService<Echo>());
        Assert.Null(scope.ServiceProvider.GetService<NotAUseCase>());
    }

    public sealed class Echo : IUseCase<string, string>
    {
        public Task<Result<string>> HandleAsync(string request, CancellationToken cancellationToken) =>
            Task.FromResult(Result<string>.Success(request));
    }

    public abstract class NotAUseCase : IUseCase<int, int>
    {
        public abstract Task<Result<int>> HandleAsync(int request, CancellationToken cancellationToken);
    }
}
