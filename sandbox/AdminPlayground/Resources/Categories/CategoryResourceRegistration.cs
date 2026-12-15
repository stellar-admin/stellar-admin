using AdminPlayground.Data;
using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Mcp;
using StellarAdmin.UI;

namespace AdminPlayground.Resources.Categories;

internal static class CategoryResourceRegistration
{
    // The product category lookups create categories with this resource's create form
    internal static void AddCategoryResource(this StellarAdminBuilder admin)
    {
        admin.AddEfCoreResource<Category>(resource =>
        {
            resource.SidebarItem(item =>
            {
                item.Group = "Commerce";
                item.Icon = "tags";
                item.Order = 15;
            });
            // Fields that refer to a category show its name, its title by convention, with a description and an
            // avatar. Categories have no image, so the avatar shows the name's initials
            resource.Reference(reference =>
                reference
                    .UseDescription(category => "Category #" + category.Id.ToString())
                    .UseAvatar(category => null)
            );
            resource.Index(index =>
            {
                index.EnableSearch(
                    term => category => category.Name.Contains(term),
                    search => search.Placeholder = "Search categories..."
                );
                index.AddTable(
                    "categories",
                    table =>
                    {
                        table.Columns(columns =>
                            columns.Add(category => category.Name, column => column.Sortable())
                        );
                        table.DefaultSortBy(category => category.Name);
                        table.EnablePaging();
                        table.EnableRowDetails<CategoryProducts, CategoryProductsHandler>(
                            "_CategoryProducts",
                            details =>
                            {
                                details.Toggle = DataGridRowDetailToggle.End;
                                details.ExpandMode = DataGridRowDetailExpandMode.Single;
                            }
                        );
                    }
                );
            });
            resource.AllowCreate(create =>
                create.Fields(fields => fields.Add(category => category.Name))
            );
            resource.AllowEdit(edit =>
                edit.Fields(fields => fields.Add(category => category.Name))
            );
            // The products' category summary links its rows here
            resource.AllowView(view =>
                view.Fields(fields => fields.Add(category => category.Name))
            );
            resource.EnableMcp(mcp =>
            {
                mcp.Description = "Product categories used to organize the storefront catalog.";
                mcp.DefaultSortBy(category => category.Name);
                mcp.Fields(fields => fields.AddAll());
                mcp.EnableSearch(
                    term => category => category.Name.Contains(term),
                    search => search.Description = "Matches category name."
                );
                mcp.AllowCreate(create =>
                    create.Fields(fields =>
                        fields.Add(
                            category => category.Name,
                            f => f.Description = "Display name of the category."
                        )
                    )
                );
                mcp.AllowEdit(edit =>
                    edit.Fields(fields =>
                        fields.Add(
                            category => category.Name,
                            f => f.Description = "Updated display name of the category."
                        )
                    )
                );
                mcp.AllowDelete();
            });
        });
    }
}
