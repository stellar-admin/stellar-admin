using Microsoft.AspNetCore.Mvc;

namespace StellarAdmin.UI.IntegrationTests.Fixtures;

[Route("select-binding")]
public sealed class SelectBindingController : Controller
{
    public sealed class EditModel
    {
        public string? Category { get; set; } = "books";

        public DayOfWeek? OptionalDay { get; set; } = DayOfWeek.Friday;

        public DayOfWeek RequiredDay { get; set; } = DayOfWeek.Monday;
    }

    [HttpPost("update")]
    public async Task<IActionResult> Update()
    {
        var model = new EditModel();
        var updated = await TryUpdateModelAsync(model, prefix: "Model");

        return Ok(
            new
            {
                updated,
                isValid = ModelState.IsValid,
                category = model.Category,
                optionalDay = model.OptionalDay?.ToString(),
                requiredDay = model.RequiredDay.ToString(),
                requiredDayErrors = ModelState["Model.RequiredDay"]?.Errors.Count ?? 0,
            }
        );
    }
}
