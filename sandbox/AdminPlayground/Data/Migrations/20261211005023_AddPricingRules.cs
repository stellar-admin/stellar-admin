using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AdminPlayground.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPricingRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PricingRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Active = table.Column<bool>(type: "INTEGER", nullable: false),
                    Carriers = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    DateChanged = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IsArchive = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    Markets = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    Options = table.Column<string>(type: "TEXT", nullable: false),
                    RuleId = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PricingRules", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "PricingRules",
                columns: new[] { "Id", "Active", "Carriers", "DateChanged", "IsArchive", "IsDeleted", "Markets", "Name", "Notes", "Options", "RuleId", "UserName" },
                values: new object[,]
                {
                    { new Guid("11111111-1111-1111-1111-111111111101"), true, "NZ QF", new DateTime(2026, 1, 10, 9, 0, 0, 0, DateTimeKind.Utc), true, false, "AU NZ", "Trans-Tasman Checked Bag", "Initial launch pricing for Trans-Tasman routes.", "[{\"pieces\":1,\"weight\":23,\"amount\":45.00,\"currency\":\"AUD\",\"name\":\"Checked bag\"}]", new Guid("11111111-1111-1111-1111-111111111101"), "alice@voyager.test" },
                    { new Guid("11111111-1111-1111-1111-111111111102"), true, "AA QF", new DateTime(2026, 1, 20, 11, 0, 0, 0, DateTimeKind.Utc), true, false, "AU US", "Trans-Pacific Long-Haul Baggage", "Baseline long-haul baggage table.", "[{\"pieces\":1,\"weight\":23,\"amount\":75.00,\"currency\":\"USD\",\"name\":\"First checked bag\"}]", new Guid("11111111-1111-1111-1111-111111111102"), "carol@voyager.test" },
                    { new Guid("11111111-1111-1111-1111-111111111103"), true, "BA LH QF", new DateTime(2026, 2, 28, 10, 20, 0, 0, DateTimeKind.Utc), false, false, "DE FR GB", "Europe Premium Baggage", "Initial European heavy-bag rule.", "[{\"pieces\":1,\"weight\":32,\"amount\":110.00,\"currency\":\"EUR\",\"name\":\"Heavy bag (32 kg)\"}]", new Guid("11111111-1111-1111-1111-111111111103"), "alice@voyager.test" },
                    { new Guid("11111111-1111-1111-1111-111111111104"), true, "JQ QF VA", new DateTime(2026, 1, 5, 7, 0, 0, 0, DateTimeKind.Utc), true, false, "AU", "Domestic Winter Baggage Promo", "Launched domestic promo tariff.", "[{\"pieces\":1,\"weight\":20,\"amount\":25.00,\"currency\":\"AUD\",\"name\":\"Promo bag\"}]", new Guid("11111111-1111-1111-1111-111111111104"), "bob@voyager.test" },
                    { new Guid("11111111-1111-1111-1111-111111111105"), false, "JL QF SQ", new DateTime(2026, 2, 18, 13, 10, 0, 0, DateTimeKind.Utc), false, false, "JP SG", "Asia Sports Equipment", "Drafted pending partner sign-off.", "[{\"pieces\":1,\"weight\":30,\"amount\":120.00,\"currency\":\"AUD\",\"name\":\"Ski or surf bag\"}]", new Guid("11111111-1111-1111-1111-111111111105"), "carol@voyager.test" },
                    { new Guid("11111111-1111-1111-1111-111111111106"), true, "QF", new DateTime(2026, 1, 12, 8, 0, 0, 0, DateTimeKind.Utc), true, false, "AU NZ", "Retired Charter Baggage", "Created for seasonal charter program.", "[{\"pieces\":1,\"weight\":23,\"amount\":40.00,\"currency\":\"AUD\",\"name\":\"Charter bag\"}]", new Guid("11111111-1111-1111-1111-111111111106"), "alice@voyager.test" },
                    { new Guid("22222222-2222-2222-2222-222222222201"), true, "JQ NZ QF", new DateTime(2026, 2, 14, 14, 30, 0, 0, DateTimeKind.Utc), true, false, "AU NZ", "Trans-Tasman Checked Bag", "Added JQ and second-bag tier after Q1 carrier review.", "[{\"pieces\":1,\"weight\":23,\"amount\":50.00,\"currency\":\"AUD\",\"name\":\"Checked bag\"},{\"pieces\":2,\"weight\":46,\"amount\":90.00,\"currency\":\"AUD\",\"name\":null}]", new Guid("11111111-1111-1111-1111-111111111101"), "bob@voyager.test" },
                    { new Guid("22222222-2222-2222-2222-222222222202"), true, "AA QF UA", new DateTime(2026, 3, 5, 16, 45, 0, 0, DateTimeKind.Utc), false, false, "AU CA US", "Trans-Pacific Long-Haul Baggage", "Added UA and Canada market with 2-piece option.", "[{\"pieces\":1,\"weight\":23,\"amount\":80.00,\"currency\":\"USD\",\"name\":\"First checked bag\"},{\"pieces\":2,\"weight\":46,\"amount\":150.00,\"currency\":\"USD\",\"name\":\"Second checked bag\"}]", new Guid("11111111-1111-1111-1111-111111111102"), "carol@voyager.test" },
                    { new Guid("22222222-2222-2222-2222-222222222204"), false, "JQ QF VA", new DateTime(2026, 3, 1, 9, 0, 0, 0, DateTimeKind.Utc), false, false, "AU", "Domestic Winter Baggage Promo", "Paused promo after campaign end date.", "[{\"pieces\":1,\"weight\":20,\"amount\":25.00,\"currency\":\"AUD\",\"name\":\"Promo bag\"}]", new Guid("11111111-1111-1111-1111-111111111104"), "bob@voyager.test" },
                    { new Guid("22222222-2222-2222-2222-222222222206"), false, "QF", new DateTime(2026, 2, 1, 17, 0, 0, 0, DateTimeKind.Utc), false, true, "AU NZ", "Retired Charter Baggage", "Charter program discontinued.", "[{\"pieces\":1,\"weight\":23,\"amount\":40.00,\"currency\":\"AUD\",\"name\":\"Charter bag\"}]", new Guid("11111111-1111-1111-1111-111111111106"), "alice@voyager.test" },
                    { new Guid("33333333-3333-3333-3333-333333333301"), true, "JQ NZ QF VA", new DateTime(2026, 3, 2, 8, 15, 0, 0, DateTimeKind.Utc), false, false, "AU FJ NZ", "Trans-Tasman Checked Bag", "Included VA and Fiji market; adjusted peak season tariff.", "[{\"pieces\":1,\"weight\":23,\"amount\":55.00,\"currency\":\"AUD\",\"name\":\"Checked bag\"},{\"pieces\":2,\"weight\":46,\"amount\":95.00,\"currency\":\"AUD\",\"name\":\"Extra bag\"}]", new Guid("11111111-1111-1111-1111-111111111101"), "alice@voyager.test" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_PricingRules_DateChanged",
                table: "PricingRules",
                column: "DateChanged");

            migrationBuilder.CreateIndex(
                name: "IX_PricingRules_IsArchive_IsDeleted",
                table: "PricingRules",
                columns: new[] { "IsArchive", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_PricingRules_RuleId",
                table: "PricingRules",
                column: "RuleId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PricingRules");
        }
    }
}
