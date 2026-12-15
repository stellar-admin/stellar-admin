using System.Security.Claims;
using Microsoft.AspNetCore.TestHost;
using StellarAdmin.IntegrationTests.Infrastructure;
using StellarAdmin.Sidebar;
using StellarAdmin.Testing;
using TUnit.Assertions.Enums;

namespace StellarAdmin.IntegrationTests.Sidebar;

public class UserMenuTests
{
    private const string Footer = "[data-slot='sidebar-footer']";

    private const string MenuEntries =
        "#sa-user-menu ui-menu-item, #sa-user-menu ui-menu-separator";

    [Test]
    public async Task AnonymousRequest_ShowsNoUserMenu()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            configureServices: TestAuthenticationHandler.Register
        );
        using var client = sut.GetTestClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin");

        // Assert
        await Assert.That(document.QuerySelector(Footer)).IsNull();
    }

    [Test]
    public async Task SignedInUser_ShowsNameInitialsAndLogOut()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            configureServices: TestAuthenticationHandler.Register
        );
        using var client = sut.GetTestClient();
        TestAuthenticationHandler.SignIn(client, "Ada Lovelace");

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin");

        // Assert
        var footer = document.RequiredElement(Footer);
        await Assert
            .That(
                footer
                    .RequiredElement("[data-slot='sidebar-menu-button'] .sa-user-menu-name")
                    .TextContent
            )
            .IsEqualTo("Ada Lovelace");
        await Assert
            .That(
                footer
                    .RequiredElement(
                        "[data-slot='sidebar-menu-button'] [data-slot='avatar-fallback'] [aria-hidden='true']"
                    )
                    .TextContent
            )
            .IsEqualTo("AL");
        await Assert
            .That(document.TextContents(MenuEntries))
            .IsEquivalentTo(["", "Log out"], CollectionOrdering.Matching);

        var logout = footer.RequiredElement("form ui-menu-item[as-child] > button[type='submit']");
        await Assert.That(logout.ParentElement!.HasAttribute("destructive")).IsTrue();
        await Assert
            .That(logout.Closest("form")!.GetAttribute("action"))
            .IsEqualTo("/stellaradmin/logout");
        await Assert
            .That(logout.Closest("form")!.QuerySelector("input[name='__RequestVerificationToken']"))
            .IsNotNull();
    }

    [Test]
    public async Task ConfiguredClaims_ShowDescriptionAndPicture()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            configureAdmin: admin =>
                admin.ConfigureUserMenu(menu =>
                {
                    menu.NameClaimType = "nickname";
                    menu.DescriptionClaimType = "department";
                    menu.AvatarClaimType = "photo";
                }),
            configureServices: TestAuthenticationHandler.Register
        );
        using var client = sut.GetTestClient();
        TestAuthenticationHandler.SignIn(
            client,
            "ada",
            new Dictionary<string, string>
            {
                ["nickname"] = "Countess",
                ["department"] = "Analytics",
                ["photo"] = "https://example.com/ada.png",
            }
        );

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin");

        // Assert
        var button = document.RequiredElement($"{Footer} [data-slot='sidebar-menu-button']");
        await Assert
            .That(button.TextContents(".sa-user-menu-identity > span"))
            .IsEquivalentTo(["Countess", "Analytics"], CollectionOrdering.Matching);
        await Assert
            .That(button.RequiredElement("[data-slot='avatar-image']").GetAttribute("src"))
            .IsEqualTo("https://example.com/ada.png");
        await Assert
            .That(
                button
                    .RequiredElement("ui-avatar > ui-avatar-fallback [aria-hidden='true']")
                    .TextContent
            )
            .IsEqualTo("CO");
    }

    [Test]
    public async Task DescriptionClaimWithSeveralValues_ShowsThemAll()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            configureAdmin: admin =>
                admin.ConfigureUserMenu(menu => menu.DescriptionClaimType = ClaimTypes.Role),
            configureServices: TestAuthenticationHandler.Register
        );
        using var client = sut.GetTestClient();
        TestAuthenticationHandler.SignIn(client, "Ada Lovelace", "Sales", "Finance", "Sales");

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin");

        // Assert
        await Assert
            .That(
                document.TextContents(
                    $"{Footer} [data-slot='sidebar-menu-button'] .sa-user-menu-identity > span"
                )
            )
            .IsEquivalentTo(["Ada Lovelace", "Sales, Finance"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task DefaultClaims_ShowEmailUnderName()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            configureServices: TestAuthenticationHandler.Register
        );
        using var client = sut.GetTestClient();
        TestAuthenticationHandler.SignIn(
            client,
            "Ada Lovelace",
            new Dictionary<string, string> { [ClaimTypes.Email] = "ada@voyager.travel" }
        );

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin");

        // Assert
        await Assert
            .That(
                document.TextContents(
                    $"{Footer} [data-slot='sidebar-menu-button'] .sa-user-menu-identity > span"
                )
            )
            .IsEquivalentTo(["Ada Lovelace", "ada@voyager.travel"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Items_RenderInAddedOrderBeforeLogOut()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            configureAdmin: admin =>
                admin.ConfigureUserMenu(menu =>
                    menu.Add(UserMenuItem.Url("Help", "~/help", item => item.Icon = "life-buoy"))
                        .Add(UserMenuItem.Separator())
                        .Add(UserMenuItem.Url("Status", "https://status.example.com"))
                        .Add(UserMenuItem.Separator())
                ),
            configureServices: TestAuthenticationHandler.Register
        );
        using var client = sut.GetTestClient();
        TestAuthenticationHandler.SignIn(client, "ada");

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin");

        // Assert
        await Assert
            .That(document.TextContents(MenuEntries))
            .IsEquivalentTo(["", "Help", "", "Status", "", "Log out"], CollectionOrdering.Matching);
        var help = document.RequiredElement("#sa-user-menu ui-menu-item[as-child] > a");
        await Assert.That(help.GetAttribute("href")).IsEqualTo("/help");
        await Assert.That(help.QuerySelector("svg")).IsNotNull();
    }

    [Test]
    public async Task LogoutPath_PostsToHostEndpoint()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            configureAdmin: admin =>
                admin.ConfigureUserMenu(menu =>
                    menu.Add(UserMenuItem.Action("Profile", "Index", "Home", "StellarAdmin"))
                        .Logout(logout => logout.Path = "~/Identity/Account/Logout")
                ),
            configureServices: TestAuthenticationHandler.Register
        );
        using var client = sut.GetTestClient();
        TestAuthenticationHandler.SignIn(client, "ada");

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin");

        // Assert
        await Assert
            .That(document.TextContents(MenuEntries))
            .IsEquivalentTo(["", "Profile", "Log out"], CollectionOrdering.Matching);
        await Assert
            .That(
                document
                    .RequiredElement("#sa-user-menu ui-menu-item[as-child] > a")
                    .GetAttribute("href")
            )
            .IsEqualTo("/stellaradmin");
        var form = document.RequiredElement("#sa-user-menu form");
        await Assert.That(form.GetAttribute("action")).IsEqualTo("/Identity/Account/Logout");
        await Assert
            .That(form.QuerySelector("input[name='__RequestVerificationToken']"))
            .IsNotNull();
    }

    [Test]
    [Arguments(
        "Development",
        new[] { "", "Account", "No page /Account/Manage/Index in area Identity", "Log out" }
    )]
    [Arguments("Production", new[] { "", "Log out" })]
    public async Task ItemWithoutRoute_ShowsProblemInDevelopmentOnly(
        string environmentName,
        string[] expectedEntries
    )
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            configureAdmin: admin =>
                admin.ConfigureUserMenu(menu =>
                    menu.Add(UserMenuItem.Page("Account", "/Account/Manage/Index", "Identity"))
                ),
            configureServices: TestAuthenticationHandler.Register,
            environmentName: environmentName
        );
        using var client = sut.GetTestClient();
        TestAuthenticationHandler.SignIn(client, "ada");

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin");

        // Assert
        await Assert
            .That(
                document.TextContents(
                    "#sa-user-menu ui-menu-separator, #sa-user-menu [data-link-problem] .sa-sidebar-problem-text > span, #sa-user-menu button[type='submit']"
                )
            )
            .IsEquivalentTo(expectedEntries, CollectionOrdering.Matching);
    }

    [Test]
    public async Task ClearedItems_ShowOnlyLogOut()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            configureAdmin: admin =>
                admin.ConfigureUserMenu(menu =>
                    menu.Add(UserMenuItem.Url("Help", "~/help")).Clear()
                ),
            configureServices: TestAuthenticationHandler.Register
        );
        using var client = sut.GetTestClient();
        TestAuthenticationHandler.SignIn(client, "ada");

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin");

        // Assert
        await Assert
            .That(document.TextContents(MenuEntries))
            .IsEquivalentTo(["", "Log out"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task HiddenLogout_ShowsNoLogOut()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            configureAdmin: admin =>
                admin.ConfigureUserMenu(menu => menu.Logout(logout => logout.Show = false)),
            configureServices: TestAuthenticationHandler.Register
        );
        using var client = sut.GetTestClient();
        TestAuthenticationHandler.SignIn(client, "ada");

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin");

        // Assert
        await Assert.That(document.QuerySelector(Footer)).IsNotNull();
        await Assert.That(document.TextContents(MenuEntries)).IsEmpty();
    }

    [Test]
    public async Task LogoutWithoutIcon_ShowsTextOnly()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            configureAdmin: admin =>
                admin.ConfigureUserMenu(menu => menu.Logout(logout => logout.Icon = null)),
            configureServices: TestAuthenticationHandler.Register
        );
        using var client = sut.GetTestClient();
        TestAuthenticationHandler.SignIn(client, "ada");

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin");

        // Assert
        var button = document.RequiredElement("#sa-user-menu button[type='submit']");
        await Assert.That(button.TextContent.Trim()).IsEqualTo("Log out");
        await Assert.That(button.QuerySelector("svg")).IsNull();
    }
}
