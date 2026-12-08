# StellarAdmin.UI

The standalone UI component library, icon system, and CSS theming vocabulary shared by the **Admin Panel** and standalone applications.

## Language

### Components

**Component**:
A named UI building block shipped by the library, such as a dialog, card, or **Data Grid**.

**Part**:
A structural sub-element of a compound **Component**, such as a dialog's trigger, header, or content.
_Avoid_: Slot, sub-component, primitive

**Slot**:
A named insertion point where a caller projects custom content into a **Component**.
_Avoid_: Placeholder, region

**Table**:
A **Component** for semantic tabular markup without built-in sorting, paging, or row interactions.

**Data Grid**:
An interactive **Component** for tabular data that builds sorting, paging, selection, and expandable row details on top of a **Table**.

**Templated Component**:
A **Component** whose rendered markup comes from an overridable view template, letting applications customize structure while keeping its data contract and **Slots**.
_Avoid_: Templated tag helper

### Icons

**Icon Pack**:
A registered collection of named vector icons together with optional mappings to **Semantic Icon Roles**.

**Semantic Icon Role**:
A named UI meaning—such as close, search, or sort ascending—that **Components** request so icons stay decoupled from any specific **Icon Pack**.
_Avoid_: Icon name, icon key

### Theming

**Theme**:
A cohesive visual style applied across all **Components** through a set of **Theme Variable** values, where the default requires no custom stylesheet.
_Avoid_: Preset

**Theme Variable**:
An author-facing design decision—such as brand colour, corner radius, or density—that customizes a **Theme** and drives its derived **Foundation Tokens**.
_Avoid_: Design token, CSS variable

**Foundation Token**:
A semantic visual value—such as a surface colour, text size, spacing step, or shadow—derived from **Theme Variables** and read directly by **Components**.
_Avoid_: Base token, CSS variable

**Theme Scope**:
A region of a page whose colour mode, density, or **Theme Variables** resolve independently of the surrounding page.

**Theme Override**:
An escape-hatch styling rule targeting a specific **Component** when no **Theme Variable** covers a visual need.
_Avoid_: Custom CSS, hack

**Tailwind Adapter**:
The optional bridge stylesheet that maps Tailwind CSS utilities onto StellarAdmin's **Foundation Tokens** so application markup follows the active **Theme**, density, and colour mode.
