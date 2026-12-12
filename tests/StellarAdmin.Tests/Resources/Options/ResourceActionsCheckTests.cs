using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StellarAdmin.Diagnostics;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Tests.Resources.Options;

public class ResourceActionsCheckTests
{
    [Test]
    [Arguments("")]
    [Arguments("   ")]
    [Arguments("ClearCache")]
    [Arguments("clear cache")]
    [Arguments("clear/cache")]
    [Arguments("-leading")]
    [Arguments("trailing-")]
    [Arguments("double--hyphen")]
    public async Task Run_WithInvalidActionName_RemovesActionAndReportsProblem(string name)
    {
        // Arrange
        var services = new ServiceCollection();
        var sut = services.AddStellarAdmin().AddResource<Rule>();
        sut.Actions(actions => actions.AddAction<ClearCacheHandler>(name));
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ResourceOptions<Rule>>>().Value;

        // Assert
        await Assert.That(options.Actions).IsEmpty();
        var problem = options.Problems.Single();
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.InvalidActionName);
    }

    [Test]
    public async Task Run_WithRepeatedActionName_KeepsFirstAndReportsProblem()
    {
        // Arrange
        var services = new ServiceCollection();
        var sut = services.AddStellarAdmin().AddResource<Rule>();
        sut.UseKey(rule => rule.Id);
        sut.Actions(actions =>
        {
            actions.AddAction<ClearCacheHandler>("refresh", action => action.Label = "First");
            actions.AddRecordAction<DuplicateRuleHandler>("refresh", action => action.Label = "Second");
        });
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ResourceOptions<Rule>>>().Value;

        // Assert
        await Assert.That(options.Actions).HasSingleItem();
        await Assert.That(options.Actions[0].Label).IsEqualTo("First");
        var problem = options.Problems.Single();
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.RepeatedActionName);
    }

    [Test]
    public async Task Run_WithRecordActionWithoutKey_RemovesRecordActionAndKeepsResourceAction()
    {
        // Arrange
        var services = new ServiceCollection();
        var sut = services.AddStellarAdmin().AddResource<Rule>();
        sut.Actions(actions =>
        {
            actions.AddAction<ClearCacheHandler>("clear-cache");
            actions.AddRecordAction<DuplicateRuleHandler>("duplicate");
        });
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ResourceOptions<Rule>>>().Value;

        // Assert
        await Assert.That(options.Actions).HasSingleItem();
        await Assert.That(options.Actions[0].Name).IsEqualTo("clear-cache");
        var problem = options.Problems.Single();
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.RecordActionWithoutKey);
    }

    [Test]
    public async Task Run_WithVisibleWhenWithoutViewHandler_RemovesActionAndReportsProblem()
    {
        // Arrange
        var services = new ServiceCollection();
        var sut = services.AddStellarAdmin().AddResource<Rule>();
        sut.UseKey(rule => rule.Id);
        sut.UseDataSource<ListOnlyRuleDataSource>();
        sut.Actions(actions =>
            actions.AddRecordAction<DuplicateRuleHandler>(
                "deactivate",
                action => action.VisibleWhen(rule => rule.Active)
            )
        );
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ResourceOptions<Rule>>>().Value;

        // Assert
        await Assert.That(options.Actions).IsEmpty();
        var problem = options.Problems.Single();
        await Assert
            .That(problem.Kind)
            .IsEqualTo(ConfigurationProblemKind.ActionVisibilityWithoutViewHandler);
    }

    [Test]
    public async Task Run_WithVisibleWhenAndViewHandler_KeepsActionWithoutProblems()
    {
        // Arrange
        var services = new ServiceCollection();
        var sut = services.AddStellarAdmin().AddResource<Rule>();
        sut.UseKey(rule => rule.Id);
        sut.UseDataSource<ViewableRuleDataSource>();
        sut.Actions(actions =>
            actions.AddRecordAction<DuplicateRuleHandler>(
                "deactivate",
                action => action.VisibleWhen(rule => rule.Active)
            )
        );
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ResourceOptions<Rule>>>().Value;

        // Assert
        await Assert.That(options.Actions).HasSingleItem();
        await Assert.That(options.Problems).IsEmpty();
    }

    [Test]
    public async Task RunFormFields_WithEmptyActionForm_RemovesActionAndReportsProblem()
    {
        // Arrange
        var services = new ServiceCollection();
        var sut = services.AddStellarAdmin().AddResource<Rule>();
        sut.UseKey(rule => rule.Id);
        sut.Actions(actions => actions.AddRecordAction<ArchiveInput, ArchiveRuleHandler>("archive"));
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ResourceOptions<Rule>>>().Value;

        // Assert
        await Assert.That(options.Actions).IsEmpty();
        var problem = options.Problems.Single();
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.ActionFormWithoutFields);
    }

    [Test]
    public async Task RunFormFields_WithPopulatedActionForm_KeepsActionWithoutProblems()
    {
        // Arrange
        var services = new ServiceCollection();
        var sut = services.AddStellarAdmin().AddResource<Rule>();
        sut.UseKey(rule => rule.Id);
        sut.Actions(actions =>
            actions.AddRecordAction<ArchiveInput, ArchiveRuleHandler>(
                "archive",
                action => action.Form(form => form.Fields(fields => fields.Add(i => i.Notes)))
            )
        );
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ResourceOptions<Rule>>>().Value;

        // Assert
        await Assert.That(options.Actions).HasSingleItem();
        await Assert.That(options.Problems).IsEmpty();
    }

    private sealed class Rule
    {
        public int Id { get; set; }

        public bool Active { get; set; }
    }

    private sealed class ArchiveInput
    {
        public string Notes { get; set; } = string.Empty;
    }

    private sealed class ClearCacheHandler : IResourceActionHandler
    {
        public Task<ResourceActionResult> ExecuteAsync(
            ResourceActionContext context,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(ResourceActionResult.Success());
    }

    private sealed class DuplicateRuleHandler : IRecordActionHandler<Rule>
    {
        public Task<ResourceActionResult> ExecuteAsync(
            RecordActionContext context,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(ResourceActionResult.Success());
    }

    private sealed class ArchiveRuleHandler : IRecordActionHandler<Rule, ArchiveInput>
    {
        public Task<ResourceActionResult> ExecuteAsync(
            RecordActionContext<ArchiveInput> context,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(ResourceActionResult.RedirectToIndex());
    }

    private sealed class ListOnlyRuleDataSource : IResourceDataSource<Rule>
    {
        public Task<ResourceListResult<Rule>> ListAsync(
            ResourceListRequest request,
            CancellationToken cancellationToken
        ) => Task.FromResult(new ResourceListResult<Rule>([], 0));
    }

    private sealed class ViewableRuleDataSource : IResourceDataSource<Rule>, IResourceViewHandler<Rule>
    {
        public Task<Rule?> FindAsync(string id, CancellationToken cancellationToken) =>
            Task.FromResult<Rule?>(null);

        public Task<ResourceListResult<Rule>> ListAsync(
            ResourceListRequest request,
            CancellationToken cancellationToken
        ) => Task.FromResult(new ResourceListResult<Rule>([], 0));
    }
}
