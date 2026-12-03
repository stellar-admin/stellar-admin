using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.ModelBinding;

public class SliderRangeValueProviderFactoryTests
{
    [Test]
    public async Task BindModelAsync_MarkedRange_BindsOneValuePerThumb()
    {
        // Arrange
        using var context = new RenderingContext();
        var existing = new InputModel();
        var binding = await CreateBindingAsync(
            context,
            existing,
            new()
            {
                ["Input.Prices"] = "200/800",
                ["__sa_slider_range.Input.Prices"] = "true",
                ["Input.Distance"] = "15",
            }
        );
        var sut = binding.Binder;

        // Act
        await sut.BindModelAsync(binding.Context);

        // Assert
        await Assert.That(existing.Prices).IsEquivalentTo(new[] { 200, 800 });
        await Assert.That(existing.Distance).IsEqualTo(15);
        await Assert.That(binding.Context.ModelState.ErrorCount).IsEqualTo(0);
    }

    [Test]
    public async Task BindModelAsync_UnmarkedSlashValue_IsNotSplit()
    {
        // Arrange
        using var context = new RenderingContext();
        var existing = new InputModel();
        var binding = await CreateBindingAsync(
            context,
            existing,
            new() { ["Input.Prices"] = "200/800" }
        );
        var sut = binding.Binder;

        // Act
        await sut.BindModelAsync(binding.Context);

        // Assert
        await Assert.That(binding.Context.ModelState.ErrorCount).IsEqualTo(1);
    }

    private static async Task<(
        IModelBinder Binder,
        ModelBindingContext Context
    )> CreateBindingAsync(
        RenderingContext context,
        InputModel model,
        Dictionary<string, StringValues> form
    )
    {
        context.ViewContext.HttpContext.Request.ContentType = "application/x-www-form-urlencoded";
        context.ViewContext.HttpContext.Request.Form = new FormCollection(form);
        var services = context.ViewContext.HttpContext.RequestServices;
        var metadata = context.Metadata.GetMetadataForType(typeof(InputModel));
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
        public int Distance { get; set; }

        public int[] Prices { get; set; } = [];
    }
}
