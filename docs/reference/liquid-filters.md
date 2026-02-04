# Liquid Filters & Tags Reference

This document contains the complete data to populate `wwwroot/liquid-manifest.json`. Organized by source.

## Filters

### Standard Fluid Filters (Liquid Core)

These are provided by the Fluid template engine that OrchardCore uses.

#### String Filters

| Name | Syntax | Description |
|---|---|---|
| `append` | `{{ value \| append: "suffix" }}` | Appends a string to the end of another |
| `capitalize` | `{{ value \| capitalize }}` | Capitalizes the first word |
| `downcase` | `{{ value \| downcase }}` | Converts to lowercase |
| `upcase` | `{{ value \| upcase }}` | Converts to uppercase |
| `escape` | `{{ value \| escape }}` | HTML-escapes a string |
| `escape_once` | `{{ value \| escape_once }}` | Escapes without double-escaping |
| `lstrip` | `{{ value \| lstrip }}` | Strips leading whitespace |
| `rstrip` | `{{ value \| rstrip }}` | Strips trailing whitespace |
| `strip` | `{{ value \| strip }}` | Strips leading and trailing whitespace |
| `strip_html` | `{{ value \| strip_html }}` | Removes all HTML tags |
| `strip_newlines` | `{{ value \| strip_newlines }}` | Removes all newlines |
| `newline_to_br` | `{{ value \| newline_to_br }}` | Replaces newlines with `<br>` |
| `prepend` | `{{ value \| prepend: "prefix" }}` | Prepends a string |
| `remove` | `{{ value \| remove: "target" }}` | Removes all occurrences |
| `remove_first` | `{{ value \| remove_first: "target" }}` | Removes first occurrence |
| `replace` | `{{ value \| replace: "old", "new" }}` | Replaces all occurrences |
| `replace_first` | `{{ value \| replace_first: "old", "new" }}` | Replaces first occurrence |
| `reverse` | `{{ value \| reverse }}` | Reverses a string or array |
| `size` | `{{ value \| size }}` | Returns length |
| `slice` | `{{ value \| slice: 0, 5 }}` | Returns a substring |
| `split` | `{{ value \| split: "," }}` | Splits string into array |
| `truncate` | `{{ value \| truncate: 50 }}` | Truncates to N characters with ellipsis |
| `truncatewords` | `{{ value \| truncatewords: 10 }}` | Truncates to N words |
| `url_encode` | `{{ value \| url_encode }}` | URL-encodes a string |
| `url_decode` | `{{ value \| url_decode }}` | URL-decodes a string |

#### Math Filters

| Name | Syntax | Description |
|---|---|---|
| `abs` | `{{ value \| abs }}` | Returns absolute value |
| `at_least` | `{{ value \| at_least: 5 }}` | Returns at least N |
| `at_most` | `{{ value \| at_most: 100 }}` | Returns at most N |
| `ceil` | `{{ value \| ceil }}` | Rounds up |
| `divided_by` | `{{ value \| divided_by: 2 }}` | Divides |
| `floor` | `{{ value \| floor }}` | Rounds down |
| `minus` | `{{ value \| minus: 1 }}` | Subtracts |
| `modulo` | `{{ value \| modulo: 3 }}` | Returns remainder |
| `plus` | `{{ value \| plus: 1 }}` | Adds |
| `round` | `{{ value \| round: 2 }}` | Rounds to N decimal places |
| `times` | `{{ value \| times: 2 }}` | Multiplies |

#### Array Filters

| Name | Syntax | Description |
|---|---|---|
| `compact` | `{{ array \| compact }}` | Removes nil values |
| `concat` | `{{ array \| concat: other_array }}` | Concatenates arrays |
| `first` | `{{ array \| first }}` | Returns first element |
| `join` | `{{ array \| join: ", " }}` | Joins array into string |
| `last` | `{{ array \| last }}` | Returns last element |
| `map` | `{{ array \| map: "property" }}` | Extracts property from each item |
| `sort` | `{{ array \| sort }}` | Sorts an array |
| `sort_natural` | `{{ array \| sort_natural }}` | Case-insensitive sort |
| `uniq` | `{{ array \| uniq }}` | Removes duplicates |
| `where` | `{{ array \| where: "prop", "value" }}` | Filters by property value |

#### Date Filters

| Name | Syntax | Description |
|---|---|---|
| `date` | `{{ value \| date: "%Y-%m-%d" }}` | Formats a date |

#### Type Filters

| Name | Syntax | Description |
|---|---|---|
| `default` | `{{ value \| default: "fallback" }}` | Returns fallback if value is falsy |
| `json` | `{{ value \| json }}` | Serializes to JSON string |

### OrchardCore Liquid Filters

These are added by OrchardCore modules.

#### Content Filters (`OrchardCore.Contents`)

| Name | Syntax | Description |
|---|---|---|
| `display_text` | `{{ ContentItem \| display_text }}` | Returns the content item's display text |
| `content_item_id` | `{{ ContentItem \| content_item_id }}` | Returns the content item ID |
| `display_url` | `{{ ContentItem \| display_url }}` | Returns the display URL for a content item |

#### Shape Filters (`OrchardCore.DisplayManagement`)

| Name | Syntax | Description |
|---|---|---|
| `shape_render` | `{{ shape \| shape_render }}` | Renders a shape to HTML |
| `shape_build_display` | `{{ ContentItem \| shape_build_display: "Detail" }}` | Builds a display shape for a content item |
| `shape_stringify` | `{{ shape \| shape_stringify }}` | Converts a shape to string |
| `shape_properties` | `{{ shape \| shape_properties: key: "value" }}` | Sets properties on a shape |

#### URL Filters (`OrchardCore.Liquid`)

| Name | Syntax | Description |
|---|---|---|
| `href` | `{{ "~/path" \| href }}` | Resolves a virtual path to an absolute URL |
| `absolute_url` | `{{ path \| absolute_url }}` | Converts to absolute URL |
| `asset_url` | `{{ "image.jpg" \| asset_url }}` | Returns the media asset URL |

#### String Filters (`OrchardCore.Liquid`)

| Name | Syntax | Description |
|---|---|---|
| `slugify` | `{{ value \| slugify }}` | Converts to URL-safe slug |
| `html_classify` | `{{ value \| html_classify }}` | Converts to CSS class-safe string |
| `markdownify` | `{{ value \| markdownify }}` | Converts Markdown to HTML |
| `raw` | `{{ value \| raw }}` | Outputs without HTML encoding |
| `sanitize_html` | `{{ value \| sanitize_html }}` | Sanitizes HTML (removes dangerous tags) |

#### Localization Filters (`OrchardCore.Localization`)

| Name | Syntax | Description |
|---|---|---|
| `t` | `{{ "Hello" \| t }}` | Translates a string using PO localization |
| `culture_name` | `{{ Model \| culture_name }}` | Returns the current culture name |
| `culture_dir` | `{{ Model \| culture_dir }}` | Returns text direction (ltr/rtl) |

#### Utility Filters (`OrchardCore.Liquid`)

| Name | Syntax | Description |
|---|---|---|
| `console_log` | `{{ Model \| console_log }}` | Outputs to browser console (debug) |
| `local` | `{{ value \| local }}` | Converts UTC date to local time |
| `utc` | `{{ value \| utc }}` | Converts to UTC |

#### Taxonomy Filters (`OrchardCore.Taxonomies`)

| Name | Syntax | Description |
|---|---|---|
| `inherited_terms` | `{{ TaxonomyField \| inherited_terms }}` | Returns terms and their ancestors |
| `taxonomy_terms` | `{{ TaxonomyField \| taxonomy_terms }}` | Returns selected taxonomy terms |

#### User Filters (`OrchardCore.Users`)

| Name | Syntax | Description |
|---|---|---|
| `has_claim` | `{{ User \| has_claim: "Permission", "value" }}` | Checks if user has a claim |
| `has_role` | `{{ User \| has_role: "Admin" }}` | Checks if user has a role |
| `is_authenticated` | `{{ User \| is_authenticated }}` | Checks if user is authenticated |
| `user_id` | `{{ User \| user_id }}` | Returns the user's ID |

#### Query Filters (`OrchardCore.Queries`)

| Name | Syntax | Description |
|---|---|---|
| `query` | `{{ "QueryName" \| query }}` | Executes a named query and returns results |

---

## Tags

### Standard Fluid Tags (Liquid Core)

#### Control Flow

| Name | Syntax | Block | Description |
|---|---|---|---|
| `if` | `{% if condition %}...{% endif %}` | Yes | Conditional block |
| `elsif` | `{% elsif condition %}` | — | Else-if branch |
| `else` | `{% else %}` | — | Else branch |
| `unless` | `{% unless condition %}...{% endunless %}` | Yes | Negated conditional |
| `case` / `when` | `{% case var %}{% when "val" %}...{% endcase %}` | Yes | Switch statement |

#### Iteration

| Name | Syntax | Block | Description |
|---|---|---|---|
| `for` | `{% for item in array %}...{% endfor %}` | Yes | Loop over array |
| `break` | `{% break %}` | No | Exit a for loop |
| `continue` | `{% continue %}` | No | Skip to next iteration |
| `cycle` | `{% cycle "odd", "even" %}` | No | Alternates between values |
| `tablerow` | `{% tablerow item in array %}...{% endtablerow %}` | Yes | Generates HTML table rows |

#### Variable

| Name | Syntax | Block | Description |
|---|---|---|---|
| `assign` | `{% assign var = value %}` | No | Assigns a value to a variable |
| `capture` | `{% capture var %}...{% endcapture %}` | Yes | Captures block output into a variable |
| `increment` | `{% increment counter %}` | No | Increments and outputs a counter |
| `decrement` | `{% decrement counter %}` | No | Decrements and outputs a counter |

#### Output

| Name | Syntax | Block | Description |
|---|---|---|---|
| `comment` | `{% comment %}...{% endcomment %}` | Yes | Ignores enclosed content |
| `raw` | `{% raw %}...{% endraw %}` | Yes | Outputs Liquid syntax literally |

### OrchardCore Tags

| Name | Syntax | Block | Description |
|---|---|---|---|
| `cache` | `{% cache "key" %}...{% endcache %}` | Yes | Caches block output |
| `shape` | `{% shape "ShapeName" prop: val %}` | No | Renders a shape |
| `zone` | `{% zone "ZoneName" %}...{% endzone %}` | Yes | Adds content to a layout zone |
| `render_section` | `{% render_section "SectionName" %}` | No | Renders a named section |
| `page_title` | `{% page_title "Title" %}` | No | Sets the page title |
| `render_body` | `{% render_body %}` | No | Renders the body content |
| `resources` | `{% resources type: "script" %}` | No | Renders registered resources |
| `script` | `{% script %}...{% endscript %}` | Yes | Registers an inline script |
| `style` | `{% style %}...{% endstyle %}` | Yes | Registers an inline style |
| `a` | `{% a href: "url", class: "btn" %}Text{% enda %}` | Yes | Anchor tag helper |
| `helper` | `{% helper "HelperName", param: val %}` | No | Invokes a Razor tag helper |
| `httpcontext` | `{% httpcontext %}` | No | Access HttpContext properties |
| `liquid` | `{% liquid assign x = 1 %}` | No | Multi-statement Liquid tag (disabled by default in 3.x) |

---

## JSON Manifest Structure

Use this structure for `wwwroot/liquid-manifest.json`:

```json
{
  "filters": [
    {
      "name": "slugify",
      "description": "Converts a string to a URL-safe slug.",
      "syntax": "{{ value | slugify }}",
      "example": "{{ \"Hello World\" | slugify }} → hello-world",
      "category": "String",
      "source": "OrchardCore.Liquid"
    }
  ],
  "tags": [
    {
      "name": "if",
      "description": "Conditional block — renders content when condition is truthy.",
      "syntax": "{% if condition %}...{% endif %}",
      "example": "{% if Model.ContentItem.Published %}Published{% endif %}",
      "category": "Control Flow",
      "source": "Fluid",
      "isBlock": true
    }
  ]
}
```

Populate the full JSON from the tables above. Each filter/tag should have a concrete, OrchardCore-relevant example where possible.
