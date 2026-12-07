using System.Net;
using System.Text.Json;
using StellarAdmin.Testing;
using StellarAdmin.UI.IntegrationTests.Infrastructure;

namespace StellarAdmin.UI.IntegrationTests.ModelBinding;

public class SelectBindingTests
{
    [Test]
    public async Task Post_SingleSelectMarkerWithoutValue_ClearsExistingNullableProperties()
    {
        // Arrange
        await using var app = await ToastTestHost.CreateAsync();
        using var client = app.CreateClient();
        using var content = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__sa_select.Model.Category"] = "true",
                ["__sa_select.Model.OptionalDay"] = "true",
            }
        );

        // Act
        using var response = await client.PostAsync("/select-binding/update", content);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(json.RootElement.GetProperty("updated").GetBoolean()).IsTrue();
        await Assert.That(json.RootElement.GetProperty("isValid").GetBoolean()).IsTrue();
        await Assert
            .That(json.RootElement.GetProperty("category").ValueKind)
            .IsEqualTo(JsonValueKind.Null);
        await Assert
            .That(json.RootElement.GetProperty("optionalDay").ValueKind)
            .IsEqualTo(JsonValueKind.Null);
        await Assert
            .That(json.RootElement.GetProperty("requiredDay").GetString())
            .IsEqualTo("Monday");
    }

    [Test]
    public async Task Post_SingleSelectMarkerWithValue_BindsPostedValue()
    {
        // Arrange
        await using var app = await ToastTestHost.CreateAsync();
        using var client = app.CreateClient();
        using var content = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Model.Category"] = "music",
                ["__sa_select.Model.Category"] = "true",
                ["Model.OptionalDay"] = "Tuesday",
                ["__sa_select.Model.OptionalDay"] = "true",
            }
        );

        // Act
        using var response = await client.PostAsync("/select-binding/update", content);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(json.RootElement.GetProperty("isValid").GetBoolean()).IsTrue();
        await Assert.That(json.RootElement.GetProperty("category").GetString()).IsEqualTo("music");
        await Assert
            .That(json.RootElement.GetProperty("optionalDay").GetString())
            .IsEqualTo("Tuesday");
    }

    [Test]
    public async Task Post_SingleSelectMarkerWithoutValueForNonNullable_FailsModelBinding()
    {
        // Arrange
        await using var app = await ToastTestHost.CreateAsync();
        using var client = app.CreateClient();
        using var content = new FormUrlEncodedContent(
            new Dictionary<string, string> { ["__sa_select.Model.RequiredDay"] = "true" }
        );

        // Act
        using var response = await client.PostAsync("/select-binding/update", content);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(json.RootElement.GetProperty("updated").GetBoolean()).IsFalse();
        await Assert.That(json.RootElement.GetProperty("isValid").GetBoolean()).IsFalse();
        await Assert
            .That(json.RootElement.GetProperty("requiredDayErrors").GetInt32())
            .IsEqualTo(1);
    }
}
