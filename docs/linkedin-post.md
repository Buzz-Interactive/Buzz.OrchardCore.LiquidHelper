Does anyone else forget how to access certain functionality and properties via Liquid when working in the admin of Orchard Core?

I got tired of constantly switching between the docs and the editor, so I built a small module that adds a searchable Liquid reference modal right into the admin toolbar.

It gives you instant access to:

- Filters and tags with syntax examples
- Content field paths for your specific content types
- Context-aware expressions for templates, workflows, and widgets

The filters are discovered at runtime from Fluid's registered filter collection, so it automatically picks up anything registered in your application — even custom filters from third-party modules.

You can insert expressions straight into your editor with one click. No more copy-pasting from docs.

Still early days but it's already saving me a lot of back and forth. Happy to share more if there's interest.

#OrchardCore #Liquid #DotNet #CMS #OpenSource
