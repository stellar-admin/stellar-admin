using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Questionnaire;

public class QuestionnaireTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDefaults_RendersUiSaQuestionnaireAndModuleScript()
    {
        // Arrange
        var viewContext = new ViewContext { HttpContext = new DefaultHttpContext() };
        var sut = new QuestionnaireTagHelper { ViewContext = viewContext };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            outputAttributes: [new TagHelperAttribute("id", "onboarding")]
        );

        // Assert
        var root = html.QuerySelector("ui-sa-questionnaire[data-slot=questionnaire]");
        await Assert.That(root).IsNotNull();
        await Assert.That(root?.Id).IsEqualTo("onboarding");
        await Assert.That(root?.ClassName).IsEqualTo("sa-questionnaire existing-class");
        await Assert.That(html.QuerySelector("sel-questionnaire")).IsNull();

        var script = html.QuerySelector("script[type=module]");
        await Assert.That(script).IsNotNull();
        await Assert
            .That(script?.GetAttribute("src"))
            .IsEqualTo("/_content/StellarAdmin.UI/js/questionnaire.js");
    }

    [Test]
    public async Task ProcessAsync_WhenRenderedTwiceInSameRequest_EmitsModuleScriptOnce()
    {
        // Arrange
        var viewContext = new ViewContext { HttpContext = new DefaultHttpContext() };
        var first = new QuestionnaireTagHelper { ViewContext = viewContext };
        var second = new QuestionnaireTagHelper { ViewContext = viewContext };

        // Act
        using var firstHtml = await TagHelperRenderer.RenderAsync(first);
        using var secondHtml = await TagHelperRenderer.RenderAsync(second);

        // Assert
        await Assert.That(firstHtml.QuerySelectorAll("script[type=module]").Length).IsEqualTo(1);
        await Assert.That(secondHtml.QuerySelectorAll("script[type=module]").Length).IsEqualTo(0);
    }
}
