using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Liquid Helper",
    Id = "Buzz.OrchardCore.LiquidHelper",
    Author = "Buzz Interactive",
    Website = "https://buzzinteractive.co.uk",
    Version = "1.0.0",
    Description = "Provides a searchable Liquid reference modal in the admin toolbar.",
    Category = "Buzz CMS",
    Dependencies = new[]
    {
        "OrchardCore.Admin",
        "OrchardCore.ContentTypes",
        "OrchardCore.Liquid",
        "OrchardCore.Resources",
        "OrchardCore.Settings"
    }
)]
