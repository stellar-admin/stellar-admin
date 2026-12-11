using Microsoft.AspNetCore.Mvc.Rendering;

namespace StellarAdmin.UI;

/// <summary>
///     Provides extension methods on <see cref="IHtmlHelper" /> for repeater content.
/// </summary>
public static class RepeaterHtmlHelperExtensions
{
    extension(IHtmlHelper htmlHelper)
    {
        /// <summary>
        ///     Returns the item of the repeater row that is being rendered.
        /// </summary>
        /// <remarks>
        ///     Use it inside <c>&lt;sa-repeater&gt;</c> or <c>&lt;sa-repeater-column&gt;</c>, for
        ///     example <c>asp-for="@Html.RepeaterItem&lt;PricingOption&gt;().Amount"</c>.
        /// </remarks>
        /// <typeparam name="T">The type of the row's item.</typeparam>
        /// <returns>The row's item.</returns>
        /// <exception cref="InvalidOperationException">
        ///     No repeater row is being rendered, or the row's item isn't a
        ///     <typeparamref name="T" />.
        /// </exception>
        public T RepeaterItem<T>()
        {
            return htmlHelper.ViewData[RepeaterConsts.ItemKey] switch
            {
                null => throw new InvalidOperationException(
                    "Html.RepeaterItem<T>() is only available inside the content of a repeater."
                ),
                T item => item,
                var value => throw new InvalidOperationException(
                    $"The repeater item is of type '{value.GetType()}', not '{typeof(T)}'."
                ),
            };
        }
    }
}
