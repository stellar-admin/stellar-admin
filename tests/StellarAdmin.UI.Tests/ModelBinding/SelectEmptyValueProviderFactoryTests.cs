using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.ModelBinding;

public class SelectEmptyValueProviderFactoryTests
{
    [Test]
    public async Task BindModelAsync_MarkerOnly_ClearsExistingNullableProperties()
    {
        // Arrange
        using var context = new RenderingContext();
        var existing = new InputModel
        {
            Category = "books",
            Count = 5,
            Day = DayOfWeek.Friday,
        };
        var binding = await CreateBindingAsync(
            context,
            typeof(InputModel),
            existing,
            new()
            {
                ["__sa_select.Input.Category"] = "true",
                ["__sa_select.Input.Count"] = "true",
                ["__sa_select.Input.Day"] = "true",
            }
        );
        var sut = binding.Binder;

        // Act
        await sut.BindModelAsync(binding.Context);

        // Assert
        await Assert.That(existing.Category).IsNull();
        await Assert.That(existing.Count).IsNull();
        await Assert.That(existing.Day).IsNull();
        await Assert.That(binding.Context.ModelState["Input.Category"]?.RawValue).IsEqualTo("");
        await Assert.That(binding.Context.ModelState["Input.Count"]?.RawValue).IsEqualTo("");
        await Assert.That(binding.Context.ModelState["Input.Day"]?.RawValue).IsEqualTo("");
        await Assert.That(binding.Context.ModelState.ErrorCount).IsEqualTo(0);
    }

    [Test]
    public async Task BindModelAsync_MarkerWithPostedValue_BindsPostedValue()
    {
        // Arrange
        using var context = new RenderingContext();
        var existing = new InputModel { Category = "books", Day = DayOfWeek.Friday };
        var binding = await CreateBindingAsync(
            context,
            typeof(InputModel),
            existing,
            new()
            {
                ["Input.Category"] = "music",
                ["__sa_select.Input.Category"] = "true",
                ["Input.Day"] = "Monday",
                ["__sa_select.Input.Day"] = "true",
            }
        );
        var sut = binding.Binder;

        // Act
        await sut.BindModelAsync(binding.Context);

        // Assert
        await Assert.That(existing.Category).IsEqualTo("music");
        await Assert.That(existing.Day).IsEqualTo(DayOfWeek.Monday);
        await Assert.That(binding.Context.ModelState.ErrorCount).IsEqualTo(0);
    }

    [Test]
    public async Task BindModelAsync_OmittedMarker_PreservesExistingProperties()
    {
        // Arrange
        using var context = new RenderingContext();
        var existing = new InputModel { Category = "books", Day = DayOfWeek.Friday };
        var binding = await CreateBindingAsync(
            context,
            typeof(InputModel),
            existing,
            new() { ["Input.Title"] = "Updated" }
        );
        var sut = binding.Binder;

        // Act
        await sut.BindModelAsync(binding.Context);

        // Assert
        await Assert.That(existing.Category).IsEqualTo("books");
        await Assert.That(existing.Day).IsEqualTo(DayOfWeek.Friday);
        await Assert.That(existing.Title).IsEqualTo("Updated");
    }

    [Test]
    public async Task BindModelAsync_MarkerOnlyForNonNullableValueType_RecordsEmptySubmissionError()
    {
        // Arrange
        using var context = new RenderingContext();
        var existing = new RequiredModel { RequiredDay = DayOfWeek.Wednesday };
        var binding = await CreateBindingAsync(
            context,
            typeof(RequiredModel),
            existing,
            new() { ["__sa_select.Input.RequiredDay"] = "true" }
        );
        var sut = binding.Binder;

        // Act
        await sut.BindModelAsync(binding.Context);

        // Assert
        await Assert
            .That(binding.Context.ModelState["Input.RequiredDay"]?.AttemptedValue)
            .IsEqualTo("");
        await Assert
            .That(binding.Context.ModelState["Input.RequiredDay"]?.Errors.Count)
            .IsEqualTo(1);
    }

    [Test]
    public async Task BindModelAsync_QueryBoundProperty_DoesNotClearFromFormMarker()
    {
        // Arrange
        using var context = new RenderingContext();
        var existing = new QueryModel { Category = "books" };
        var binding = await CreateBindingAsync(
            context,
            typeof(QueryModel),
            existing,
            new() { ["__sa_select.Input.Category"] = "true" }
        );
        var sut = binding.Binder;

        // Act
        await sut.BindModelAsync(binding.Context);

        // Assert
        await Assert.That(existing.Category).IsEqualTo("books");
    }

    private static async Task<(
        IModelBinder Binder,
        ModelBindingContext Context
    )> CreateBindingAsync(
        RenderingContext context,
        Type modelType,
        object? model,
        Dictionary<string, StringValues> form
    )
    {
        context.ViewContext.HttpContext.Request.ContentType = "application/x-www-form-urlencoded";
        context.ViewContext.HttpContext.Request.Form = new FormCollection(form);
        var services = context.ViewContext.HttpContext.RequestServices;
        var metadata = context.Metadata.GetMetadataForType(modelType);
        var valueProvider = await CompositeValueProvider.CreateAsync(
            context.ViewContext,
            services.GetRequiredService<IOptions<MvcOptions>>().Value.ValueProviderFactories
        );
        var bindingContext = DefaultModelBindingContext.CreateBindingContext(
            context.ViewContext,
            valueProvider,
            metadata,
            null,
            "Input"
        );
        bindingContext.Model = model;
        var binder = services
            .GetRequiredService<IModelBinderFactory>()
            .CreateBinder(
                new ModelBinderFactoryContext { Metadata = metadata, CacheToken = metadata }
            );
        return (binder, bindingContext);
    }

    public class InputModel
    {
        public string? Category { get; set; }

        public int? Count { get; set; }

        public DayOfWeek? Day { get; set; }

        public string? Title { get; set; }
    }

    public class QueryModel
    {
        [FromQuery]
        public string? Category { get; set; }
    }

    public class RequiredModel
    {
        public DayOfWeek RequiredDay { get; set; }
    }
}
