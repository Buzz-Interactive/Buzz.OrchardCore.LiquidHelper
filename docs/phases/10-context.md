# Phase 10: Context Selector

## Goal
The context dropdown (Template/Workflow/Widget) changes how Liquid expressions are formatted for content fields. This phase documents the expression generation logic and ensures it's correctly implemented.

## Checklist
- [ ] Template context generates `{{ Model.ContentItem.Content.Part.Field.Prop }}`
- [ ] Workflow context generates `{{ ContentItem.Content.Part.Field.Prop }}`
- [ ] Widget context generates `{% assign ... %}` pattern
- [ ] Context persists during modal session (resets on close)
- [ ] Filters and tags are context-independent (no change)

## Depends On
- Phase 7 (Vue App — context dropdown is already in the UI)

## Context Expression Rules

### Template Context (`template`)

Used in Liquid template overrides (`.liquid` files, admin Templates).

**Root object**: `Model.ContentItem`

```liquid
{{ Model.ContentItem.Content.BlogPost.Subtitle.Text }}
{{ Model.ContentItem.DisplayText }}
{{ Model.ContentItem.ContentItemId }}
```

### Workflow Context (`workflow`)

Used in Workflow activities (email templates, HTTP request bodies, script tasks).

**Root object**: `ContentItem` (no `Model.` prefix)

```liquid
{{ ContentItem.Content.BlogPost.Subtitle.Text }}
{{ ContentItem.DisplayText }}
{{ ContentItem.ContentItemId }}
```

### Widget Context (`widget`)

Used in widget templates where you need to assign a value to a variable before using it (common in layered/zone templates).

**Pattern**: `{% assign %}` + variable name

```liquid
{% assign subtitle = Model.ContentItem.Content.BlogPost.Subtitle.Text %}
{{ subtitle }}
```

The widget context copies the `{% assign %}` line to the clipboard. The user pastes it and then uses the variable name.

## Implementation in Vue App

The `getFieldExpression` function in Phase 7 already handles this. Here's the complete version with all contexts:

```javascript
function getFieldExpression(field) {
    switch (context.value) {
        case 'template':
            return `{{ ${field.templatePath} }}`;

        case 'workflow':
            return `{{ ${field.workflowPath} }}`;

        case 'widget': {
            // Generate a variable name from the field name
            const varName = field.fieldName.charAt(0).toLowerCase()
                + field.fieldName.slice(1);
            return `{% assign ${varName} = ${field.templatePath} %}`;
        }

        default:
            return `{{ ${field.templatePath} }}`;
    }
}
```

## Common Content Item Properties

These are available on all content items regardless of context. They should be shown as a "Common" section in the Content Fields tab:

| Property | Template Path | Workflow Path |
|---|---|---|
| Display Text | `Model.ContentItem.DisplayText` | `ContentItem.DisplayText` |
| Content Item ID | `Model.ContentItem.ContentItemId` | `ContentItem.ContentItemId` |
| Content Item Version ID | `Model.ContentItem.ContentItemVersionId` | `ContentItem.ContentItemVersionId` |
| Content Type | `Model.ContentItem.ContentType` | `ContentItem.ContentType` |
| Published | `Model.ContentItem.Published` | `ContentItem.Published` |
| Latest | `Model.ContentItem.Latest` | `ContentItem.Latest` |
| Created UTC | `Model.ContentItem.CreatedUtc` | `ContentItem.CreatedUtc` |
| Modified UTC | `Model.ContentItem.ModifiedUtc` | `ContentItem.ModifiedUtc` |
| Published UTC | `Model.ContentItem.PublishedUtc` | `ContentItem.PublishedUtc` |
| Owner | `Model.ContentItem.Owner` | `ContentItem.Owner` |
| Author | `Model.ContentItem.Author` | `ContentItem.Author` |

**Implementation note**: These common properties can be added as static entries in the Vue app (not from the API) or included in the API response as a separate section.

## Filter/Tag Context Independence

Filters and tags don't change with context — they're Liquid language constructs:

```liquid
{{ "Hello World" | slugify }}        <!-- same everywhere -->
{% if condition %}...{% endif %}     <!-- same everywhere -->
```

The context dropdown only affects the Content Fields tab.

## Verification

1. Open the Liquid Helper modal
2. Switch to "Content Fields" tab
3. Select "Template" context — verify `Model.ContentItem.Content...` prefix
4. Select "Workflow" context — verify `ContentItem.Content...` prefix
5. Select "Widget" context — verify `{% assign ... %}` format
6. Switch to Filters tab — verify expressions don't change with context
7. Switch to Tags tab — verify expressions don't change with context

## Dependencies on Other Phases
- None — this is a refinement of Phase 7's Vue app logic
