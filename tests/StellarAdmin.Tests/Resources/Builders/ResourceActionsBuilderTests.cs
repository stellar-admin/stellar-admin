using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Tests.Resources.Builders;

public class ResourceActionsBuilderTests
{
    [Test]
    public async Task AddAction_WithDefaults_SetsExpectedDefaultsAndRegistersScopedHandler()
    {
        // Arrange
        var services = new ServiceCollection();
        var sut = services.AddStellarAdmin().AddResource<Rule>();
        sut.Actions(actions => actions.AddAction<ClearCacheHandler>("clear-cache"));
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ResourceOptions<Rule>>>().Value;
        var descriptor = services.Single(service =>
            service.ServiceType == typeof(ClearCacheHandler)
        );

        // Assert
        var action = await Assert.That(options.Actions.Single()).IsTypeOf<StandaloneActionOptions>();
        await Assert.That(action!.Name).IsEqualTo("clear-cache");
        await Assert.That(action.Label).IsEqualTo("Clear cache");
        await Assert.That(action.Display).IsEqualTo(ResourceActionDisplay.Auto);
        await Assert.That(action.Placement).IsEqualTo(ResourceActionPlacement.Index);
        await Assert.That(action.Destructive).IsFalse();
        await Assert.That(action.Confirmation).IsNull();
        await Assert.That(action.Form).IsNull();
        await Assert.That(action.Handler).IsNotNull();
        await Assert.That(descriptor.Lifetime).IsEqualTo(ServiceLifetime.Scoped);
    }

    [Test]
    public async Task AddAction_WhenHandlerAlreadyRegistered_PreservesExistingRegistration()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<ClearCacheHandler>();
        var sut = services.AddStellarAdmin().AddResource<Rule>();

        // Act
        sut.Actions(actions => actions.AddAction<ClearCacheHandler>("clear-cache"));

        // Assert
        var descriptor = services.Single(service =>
            service.ServiceType == typeof(ClearCacheHandler)
        );
        await Assert.That(descriptor.Lifetime).IsEqualTo(ServiceLifetime.Singleton);
    }

    [Test]
    public async Task AddAction_WithConfirmationAndAuthorization_ConfiguresOptions()
    {
        // Arrange
        var services = new ServiceCollection();
        var sut = services.AddStellarAdmin().AddResource<Rule>();
        sut.Actions(actions =>
            actions.AddAction<ClearCacheHandler>(
                "clear-cache",
                action =>
                {
                    action.Label = "Flush cache";
                    action.Icon = "refresh-cw";
                    action.Destructive = true;
                    action.Display = ResourceActionDisplay.Overflow;
                    action.Placement = ResourceActionPlacement.Index | ResourceActionPlacement.View;
                    action.RequireAuthorization("Admins");
                    action.Confirm(confirm =>
                    {
                        confirm.Title = "Flush cache";
                        confirm.Message = "Clear all cached entries?";
                        confirm.ConfirmLabel = "Flush";
                        confirm.CancelLabel = "Keep";
                    });
                }
            )
        );
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ResourceOptions<Rule>>>().Value;

        // Assert
        var action = (StandaloneActionOptions)options.Actions.Single();
        await Assert.That(action.Label).IsEqualTo("Flush cache");
        await Assert.That(action.Icon).IsEqualTo("refresh-cw");
        await Assert.That(action.Destructive).IsTrue();
        await Assert.That(action.Display).IsEqualTo(ResourceActionDisplay.Overflow);
        await Assert
            .That(action.Placement)
            .IsEqualTo(ResourceActionPlacement.Index | ResourceActionPlacement.View);
        await Assert.That(action.Confirmation).IsNotNull();
        await Assert.That(action.Confirmation!.Title).IsEqualTo("Flush cache");
        await Assert.That(action.Confirmation.Message).IsEqualTo("Clear all cached entries?");
        await Assert.That(action.Confirmation.ConfirmLabel).IsEqualTo("Flush");
        await Assert.That(action.Confirmation.CancelLabel).IsEqualTo("Keep");
        await Assert
            .That(action.AuthorizationMetadata.OfType<IAuthorizeData>().Single().Policy)
            .IsEqualTo("Admins");
    }

    [Test]
    public async Task AddRecordAction_WithDefaults_SetsAllRecordPlacements()
    {
        // Arrange
        var services = new ServiceCollection();
        var sut = services.AddStellarAdmin().AddResource<Rule>();
        sut.UseKey(rule => rule.Id);
        sut.Actions(actions => actions.AddRecordAction<DuplicateRuleHandler>("duplicate"));
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ResourceOptions<Rule>>>().Value;

        // Assert
        var action = await Assert.That(options.Actions.Single()).IsTypeOf<RecordActionOptions>();
        await Assert.That(action!.Name).IsEqualTo("duplicate");
        await Assert.That(action.Label).IsEqualTo("Duplicate");
        await Assert.That(action.Display).IsEqualTo(ResourceActionDisplay.Auto);
        await Assert
            .That(action.Placement)
            .IsEqualTo(
                RecordActionPlacement.Index | RecordActionPlacement.View | RecordActionPlacement.Edit
            );
        await Assert.That(action.Handler).IsNotNull();
    }

    [Test]
    public async Task AddRecordAction_WithFormAndInitializer_ConfiguresFormAndDetectsInitializer()
    {
        // Arrange
        var services = new ServiceCollection();
        var sut = services.AddStellarAdmin().AddResource<Rule>();
        sut.UseKey(rule => rule.Id);
        sut.Actions(actions =>
            actions.AddRecordAction<ArchiveInput, ArchiveRuleHandler>(
                "archive",
                action =>
                {
                    action.Form(form =>
                    {
                        form.Title = "Archive rule";
                        form.Description = "Provide a reason.";
                        form.SubmitLabel = "Archive";
                        form.CancelLabel = "Back";
                        form.UseFactory(() => new ArchiveInput { Notes = "Default note" });
                        form.UseValidator<ArchiveInputValidator>();
                        form.Fields(fields => fields.Add(input => input.Notes));
                    });
                }
            )
        );
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ResourceOptions<Rule>>>().Value;

        // Assert
        var action = (RecordActionOptions)options.Actions.Single();
        var form = await Assert.That(action.Form).IsTypeOf<ActionFormOptions<ArchiveInput>>();
        await Assert.That(action.InputHandler).IsNotNull();
        await Assert.That(action.FormInitializer).IsNotNull();
        await Assert.That(form!.Title).IsEqualTo("Archive rule");
        await Assert.That(form.Description).IsEqualTo("Provide a reason.");
        await Assert.That(form.SubmitLabel).IsEqualTo("Archive");
        await Assert.That(form.CancelLabel).IsEqualTo("Back");
        await Assert.That(form.Fields).HasSingleItem();
        await Assert.That(form.CreateInstance().Notes).IsEqualTo("Default note");
        await Assert.That(form.ValidatorTypes).Contains(typeof(ArchiveInputValidator));
    }

    [Test]
    public async Task Actions_WithSeparateProviders_CreatesIndependentActionOptions()
    {
        // Arrange
        var services = new ServiceCollection();
        var sut = services.AddStellarAdmin().AddResource<Rule>();
        sut.UseKey(rule => rule.Id);
        sut.Actions(actions =>
        {
            actions.AddAction<ClearCacheHandler>("clear-cache", action => action.Confirm());
            actions.AddRecordAction<ArchiveInput, ArchiveRuleHandler>(
                "archive",
                action => action.Form(form => form.Fields(fields => fields.Add(i => i.Notes)))
            );
        });
        using var first = services.BuildServiceProvider();
        using var second = services.BuildServiceProvider();

        // Act
        var firstOptions = first.GetRequiredService<IOptions<ResourceOptions<Rule>>>().Value;
        var secondOptions = second.GetRequiredService<IOptions<ResourceOptions<Rule>>>().Value;

        // Assert
        await Assert
            .That(ReferenceEquals(firstOptions.Actions[0], secondOptions.Actions[0]))
            .IsFalse();
        await Assert
            .That(
                ReferenceEquals(
                    firstOptions.Actions[0].Confirmation,
                    secondOptions.Actions[0].Confirmation
                )
            )
            .IsFalse();
        await Assert
            .That(ReferenceEquals(firstOptions.Actions[1], secondOptions.Actions[1]))
            .IsFalse();
        await Assert
            .That(ReferenceEquals(firstOptions.Actions[1].Form, secondOptions.Actions[1].Form))
            .IsFalse();
    }

    private sealed class Rule
    {
        public int Id { get; set; }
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

    private sealed class ArchiveRuleHandler
        : IRecordActionHandler<Rule, ArchiveInput>,
            IRecordActionFormInitializer<Rule, ArchiveInput>
    {
        public Task<ResourceActionResult> ExecuteAsync(
            RecordActionContext<ArchiveInput> context,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(ResourceActionResult.RedirectToIndex());

        public Task InitializeAsync(
            RecordActionContext<ArchiveInput> context,
            CancellationToken cancellationToken = default
        ) => Task.CompletedTask;
    }

    private sealed class ArchiveInputValidator : IResourceValidator<ArchiveInput>
    {
        public Task ValidateAsync(
            ResourceValidationContext<ArchiveInput> context,
            CancellationToken cancellationToken = default
        ) => Task.CompletedTask;
    }
}
