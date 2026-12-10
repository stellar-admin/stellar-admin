using Microsoft.EntityFrameworkCore;
using StellarAdmin.Resources;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests.Fixtures;

public sealed class AncillariesSetting
{
    public int Id { get; set; }

    public string Domain { get; set; } = "";

    public string Provider { get; set; } = "";
}

public sealed class AncillariesDbContext(DbContextOptions<AncillariesDbContext> options)
    : DbContext(options)
{
    public DbSet<AncillariesSetting> AncillariesSettings => Set<AncillariesSetting>();
}

// Mirrors FluentValidation's async IValidator<T> / ValidationResult / ValidationFailure shape
public sealed record ExternalValidationFailure(string PropertyName, string ErrorMessage);

public sealed class ExternalValidationResult(IReadOnlyList<ExternalValidationFailure> errors)
{
    public IReadOnlyList<ExternalValidationFailure> Errors { get; } = errors;

    public bool IsValid => Errors.Count == 0;
}

public interface IExternalValidator<in T>
{
    Task<ExternalValidationResult> ValidateAsync(
        T instance,
        CancellationToken cancellationToken = default
    );
}

public sealed class ExternalResourceValidator<TResource>(
    IEnumerable<IExternalValidator<TResource>> validators
) : IResourceValidator<TResource>
{
    public async Task ValidateAsync(
        ResourceValidationContext<TResource> context,
        CancellationToken cancellationToken
    )
    {
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(context.Resource, cancellationToken);
            foreach (var error in result.Errors)
            {
                context.Fail(error.PropertyName, error.ErrorMessage);
            }
        }
    }
}

public sealed class AncillariesSettingValidator(AncillariesDbContext db)
    : IExternalValidator<AncillariesSetting>
{
    public async Task<ExternalValidationResult> ValidateAsync(
        AncillariesSetting instance,
        CancellationToken cancellationToken = default
    )
    {
        var errors = new List<ExternalValidationFailure>();

        if (string.IsNullOrWhiteSpace(instance.Provider))
        {
            errors.Add(new(nameof(AncillariesSetting.Provider), "Provider is required."));
        }
        else if (instance.Provider == "Blocked")
        {
            errors.Add(new(nameof(AncillariesSetting.Provider), "Provider is not allowed."));
        }

        var domains = SplitDomains(instance.Domain);
        if (domains.Count == 0)
        {
            errors.Add(new(nameof(AncillariesSetting.Domain), "Select at least one domain."));
        }
        else if (!string.IsNullOrWhiteSpace(instance.Provider))
        {
            var existing = await db
                .AncillariesSettings.AsNoTracking()
                .Where(setting =>
                    setting.Provider == instance.Provider && setting.Id != instance.Id
                )
                .Select(setting => setting.Domain)
                .ToListAsync(cancellationToken);

            var taken = existing
                .SelectMany(SplitDomains)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var overlaps = domains
                .Where(taken.Contains)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (overlaps.Count > 0)
            {
                errors.Add(
                    new(
                        nameof(AncillariesSetting.Domain),
                        $"Domains already configured for {instance.Provider}: {string.Join(", ", overlaps)}."
                    )
                );
            }

            if (instance.Provider == "Beta" && domains.Count > 2)
            {
                errors.Add(new("", "Beta allows at most two domains per setting."));
            }
        }

        return new ExternalValidationResult(errors);
    }

    private static List<string> SplitDomains(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? []
            : [.. value.Split(' ', StringSplitOptions.RemoveEmptyEntries)];
}
