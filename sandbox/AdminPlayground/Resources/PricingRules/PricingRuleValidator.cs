using AdminPlayground.Data;
using AdminPlayground.Resources.AncillariesSettings;
using Microsoft.EntityFrameworkCore;
using StellarAdmin.Resources;

namespace AdminPlayground.Resources.PricingRules;

public sealed class PricingRuleValidator(ApplicationDbContext db)
    : IExternalValidator<PricingRule>
{
    public async Task<ExternalValidationResult> ValidateAsync(
        PricingRule instance,
        CancellationToken cancellationToken = default
    )
    {
        var errors = new List<ExternalValidationFailure>();

        if (string.IsNullOrWhiteSpace(instance.Name))
        {
            errors.Add(new(nameof(PricingRule.Name), "Name is required."));
        }
        else
        {
            var normalizedName = instance.Name.Trim();
            var duplicateExists = await db
                .PricingRules.AsNoTracking()
                .AnyAsync(
                    rule =>
                        !rule.IsArchive
                        && !rule.IsDeleted
                        && rule.RuleId != instance.RuleId
                        && rule.Name.ToLower() == normalizedName.ToLower(),
                    cancellationToken
                );

            if (duplicateExists)
            {
                errors.Add(
                    new(
                        nameof(PricingRule.Name),
                        $"An active or inactive rule named '{normalizedName}' already exists."
                    )
                );
            }
        }

        var carriers = PricingRuleFormatting.ParseCodes(instance.Carriers);
        if (carriers.Length == 0)
        {
            errors.Add(new(nameof(PricingRule.Carriers), "Select at least one carrier."));
        }

        var markets = PricingRuleFormatting.ParseCodes(instance.Markets);
        var invalidMarkets = markets.Where(code => code.Length != 2 || !code.All(char.IsLetter)).ToList();
        if (invalidMarkets.Count > 0)
        {
            errors.Add(
                new(
                    nameof(PricingRule.Markets),
                    $"Market codes must be 2-letter ISO codes. Invalid: {string.Join(", ", invalidMarkets)}."
                )
            );
        }

        var options = PricingRuleFormatting.DeserializeOptions(instance.Options);
        for (var i = 0; i < options.Count; i++)
        {
            var option = options[i];
            var row = i + 1;

            if (option.Pieces <= 0)
            {
                errors.Add(
                    new(
                        nameof(PricingRule.Options),
                        $"Option {row}: pieces must be greater than zero."
                    )
                );
            }

            if (option.Weight <= 0)
            {
                errors.Add(
                    new(
                        nameof(PricingRule.Options),
                        $"Option {row}: weight must be greater than zero."
                    )
                );
            }

            if (option.Amount < 0)
            {
                errors.Add(
                    new(
                        nameof(PricingRule.Options),
                        $"Option {row}: amount cannot be negative."
                    )
                );
            }

            var currency = (option.Currency ?? "").Trim();
            if (currency.Length != 3 || !currency.All(char.IsLetter))
            {
                errors.Add(
                    new(
                        nameof(PricingRule.Options),
                        $"Option {row}: currency must be a 3-letter code (e.g. AUD)."
                    )
                );
            }
        }

        return new ExternalValidationResult(errors);
    }
}

public sealed class EditPricingRuleValidator(IExternalValidator<PricingRule> ruleValidator)
    : IResourceValidator<EditPricingRuleModel>
{
    public async Task ValidateAsync(
        ResourceValidationContext<EditPricingRuleModel> context,
        CancellationToken cancellationToken
    )
    {
        var model = context.Resource;
        var candidate = new PricingRule
        {
            Id = model.Id,
            RuleId = model.RuleId,
            Name = model.Name,
            Carriers = model.Carriers,
            Markets = model.Markets,
            Active = model.Active,
            Options = model.Options,
            Notes = model.Notes,
        };

        var result = await ruleValidator.ValidateAsync(candidate, cancellationToken);
        foreach (var error in result.Errors)
        {
            context.Fail(error.PropertyName, error.ErrorMessage);
        }

        if (string.IsNullOrWhiteSpace(model.Notes))
        {
            context.Fail(
                nameof(EditPricingRuleModel.Notes),
                "Provide a note explaining why this version was created."
            );
        }
    }
}
