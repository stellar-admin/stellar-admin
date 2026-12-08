# Glossary Map

## Contexts

- [StellarAdmin](./src/StellarAdmin/GLOSSARY.md): the admin panel application layer for managing domain resources, records, forms, widgets, and Entity Framework Core integration
- [StellarAdmin.UI](./src/StellarAdmin.UI/GLOSSARY.md): the standalone UI component library, icon system, and theming vocabulary

## Relationships

- **StellarAdmin → StellarAdmin.UI**: The **Admin Panel** renders its screens, forms, data layouts, and overlays with **Components** and **Themes** from `StellarAdmin.UI`, while `StellarAdmin.UI` has no dependency on `StellarAdmin`.
