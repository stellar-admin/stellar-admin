using StellarAdmin;
using StellarAdmin.Mcp;
using StellarAdmin.UI;

namespace AdminPlayground.Resources.Customers;

internal static class CustomerResourceRegistration
{
    internal static void AddCustomerResource(this StellarAdminBuilder admin)
    {
        admin.AddResource<Customer>(resource =>
        {
            resource.SidebarItem(item =>
            {
                item.Group = "Commerce";
                item.Icon = "contact";
                item.Order = 20;
            });
            resource.UseDataSource<CustomerDataSource>();
            resource.AllowDelete();
            resource.UseKey(customer => customer.Id);
            resource.Index(index =>
            {
                index.AddTable(
                    "customers",
                    table =>
                    {
                        table.Columns(columns =>
                        {
                            columns.Add(customer => customer.Name);
                            columns.Add(customer => customer.Email);
                        });
                        // Renders with the index, from the customer already loaded for the row
                        table.EnableRowDetails(
                            "_CustomerSummary",
                            details =>
                            {
                                details.RowClick = true;
                                details.Emphasis = DataGridRowDetailEmphasis.Rail;
                            }
                        );
                    }
                );
            });
            resource.AllowCreate<CreateCustomerModel, CreateCustomerHandler>(create =>
                create.Fields(fields =>
                {
                    fields.AddSection(
                        "Customer details",
                        section =>
                            section.AddGroup(group =>
                            {
                                group.Columns(2);
                                group.Add(model => model.Name);
                                group.Add(model => model.Email);
                            })
                    );
                    fields.AddSection(
                        "Password",
                        section =>
                            section.AddGroup(group =>
                            {
                                group.Columns(2);
                                group.Add(model => model.Password);
                                group.Add(model => model.PasswordConfirmation);
                            })
                    );
                })
            );
            resource.AllowEdit<EditCustomerModel, EditCustomerHandler>(edit =>
                edit.Fields(fields =>
                {
                    fields.Add(model => model.DisplayName);
                    fields.Add(model => model.Email);
                })
            );
            // Read-only over MCP even though the UI uses custom create/edit form models
            resource.EnableMcp(mcp =>
            {
                mcp.Description =
                    "Customer directory backed by a custom in-memory data source (read-only over MCP).";
                mcp.DefaultSortBy(customer => customer.Name);
                mcp.EnableSearch(search => search.Description = "Searches customer name and email.");
                mcp.Fields(fields =>
                {
                    fields.AddAll();
                    fields.Configure(
                        customer => customer.Name,
                        field =>
                        {
                            field.Filterable = true;
                            field.Sortable = true;
                        }
                    );
                    fields.Configure(
                        customer => customer.Email,
                        field =>
                        {
                            field.Filterable = true;
                            field.Sortable = true;
                        }
                    );
                });
            });
        });
    }
}
