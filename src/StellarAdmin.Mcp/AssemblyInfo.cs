using Microsoft.AspNetCore.Mvc.ApplicationParts;

// StellarAdmin.Mcp registers its own controller and compiled views explicitly in AddMcp()
// so applications that reference the package without calling AddMcp() are unaffected.
[assembly: ProvideApplicationPartFactory(typeof(NullApplicationPartFactory))]
