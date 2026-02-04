# Phase 7: Vue.js Modal Application

## Goal
Build a Vue 3 application (loaded via CDN, no build step) that renders inside the Bootstrap modal, fetches the dictionary data, and provides search/filter/copy functionality.

## Checklist
- [ ] Include Vue 3 via CDN in the resource manifest
- [ ] Create `wwwroot/Scripts/liquid-helper.js` with Vue app
- [ ] Search input with live filtering
- [ ] Category tabs: Filters, Tags, Content Fields
- [ ] Each item shows name, description, syntax, copy button
- [ ] Copy-to-clipboard functionality
- [ ] Context selector dropdown (Template/Workflow/Widget)
- [ ] Loading and error states

## Depends On
- Phase 2 (Navbar + Modal shell)
- Phase 6 (API endpoint)

## Implementation

### 1. Update `ResourceManagementOptionsConfiguration.cs`

Add Vue 3 CDN as a dependency:

```csharp
_manifest
    .DefineScript("vuejs")
    .SetUrl("https://unpkg.com/vue@3/dist/vue.global.prod.js")
    .SetCdn("https://unpkg.com/vue@3/dist/vue.global.prod.js")
    .SetVersion("3.4.0");

_manifest
    .DefineScript("liquid-helper")
    .SetUrl("~/Buzz.OrchardCore.LiquidHelper/Scripts/liquid-helper.js")
    .SetDependencies("vuejs")
    .SetVersion("1.0.0");
```

### 2. Update `Views/LiquidHelperNavbar.cshtml`

Add `data-dictionary-url` to the app mount point:

```html
<div id="liquid-helper-app"
     data-dictionary-url="@Url.Action("Dictionary", "LiquidHelperAdmin",
         new { area = "Buzz.OrchardCore.LiquidHelper" })">
</div>
```

### 3. `wwwroot/Scripts/liquid-helper.js`

```javascript
(function () {
    'use strict';

    const { createApp, ref, computed, onMounted, watch } = Vue;

    const app = createApp({
        setup() {
            // State
            const loading = ref(true);
            const error = ref(null);
            const searchQuery = ref('');
            const activeTab = ref('filters'); // filters | tags | fields
            const context = ref('template');  // template | workflow | widget
            const copyFeedback = ref(null);   // item name showing "Copied!"

            // Data
            const filters = ref([]);
            const tags = ref([]);
            const contentFields = ref([]);

            // Computed: filtered items
            const filteredFilters = computed(() => {
                if (!searchQuery.value) return filters.value;
                const q = searchQuery.value.toLowerCase();
                return filters.value.filter(f =>
                    f.name.toLowerCase().includes(q) ||
                    f.description.toLowerCase().includes(q) ||
                    f.category.toLowerCase().includes(q)
                );
            });

            const filteredTags = computed(() => {
                if (!searchQuery.value) return tags.value;
                const q = searchQuery.value.toLowerCase();
                return tags.value.filter(t =>
                    t.name.toLowerCase().includes(q) ||
                    t.description.toLowerCase().includes(q) ||
                    t.category.toLowerCase().includes(q)
                );
            });

            const filteredFields = computed(() => {
                if (!searchQuery.value) return contentFields.value;
                const q = searchQuery.value.toLowerCase();
                return contentFields.value.filter(f =>
                    f.fieldName.toLowerCase().includes(q) ||
                    f.partName.toLowerCase().includes(q) ||
                    f.contentType.toLowerCase().includes(q) ||
                    f.fieldDisplayName.toLowerCase().includes(q) ||
                    f.contentTypeDisplayName.toLowerCase().includes(q)
                );
            });

            // Group content fields by content type
            const groupedFields = computed(() => {
                const groups = {};
                for (const field of filteredFields.value) {
                    if (!groups[field.contentType]) {
                        groups[field.contentType] = {
                            displayName: field.contentTypeDisplayName,
                            fields: [],
                        };
                    }
                    groups[field.contentType].fields.push(field);
                }
                return groups;
            });

            // Get expression for a content field based on context
            function getFieldExpression(field) {
                const path = context.value === 'template'
                    ? field.templatePath
                    : field.workflowPath;

                if (context.value === 'widget') {
                    return `{% assign value = ${field.templatePath} %}`;
                }
                return `{{ ${path} }}`;
            }

            // Copy to clipboard
            async function copyToClipboard(text, itemName) {
                try {
                    await navigator.clipboard.writeText(text);
                    copyFeedback.value = itemName;
                    setTimeout(() => {
                        copyFeedback.value = null;
                    }, 1500);
                } catch (err) {
                    // Fallback
                    const textarea = document.createElement('textarea');
                    textarea.value = text;
                    textarea.style.position = 'fixed';
                    textarea.style.opacity = '0';
                    document.body.appendChild(textarea);
                    textarea.select();
                    document.execCommand('copy');
                    document.body.removeChild(textarea);
                    copyFeedback.value = itemName;
                    setTimeout(() => {
                        copyFeedback.value = null;
                    }, 1500);
                }
            }

            // Insert into editor (Phase 9 will expand this)
            function insertExpression(text) {
                // Phase 8/9: insert at cursor in the focused editor
                // For now: copy to clipboard
                copyToClipboard(text, '__inserted__');
            }

            // Fetch data
            async function loadDictionary() {
                loading.value = true;
                error.value = null;

                try {
                    const el = document.getElementById('liquid-helper-app');
                    const url = el?.dataset.dictionaryUrl;

                    if (!url) {
                        throw new Error('Dictionary URL not configured');
                    }

                    const token = document.querySelector(
                        'input[name="__RequestVerificationToken"]'
                    )?.value;

                    const headers = {};
                    if (token) {
                        headers['RequestVerificationToken'] = token;
                    }

                    const response = await fetch(url, { headers });

                    if (!response.ok) {
                        throw new Error(
                            `Failed to load dictionary: ${response.status}`
                        );
                    }

                    const data = await response.json();
                    filters.value = data.filters || [];
                    tags.value = data.tags || [];
                    contentFields.value = data.contentFields || [];
                } catch (err) {
                    error.value = err.message;
                } finally {
                    loading.value = false;
                }
            }

            // Load data when modal opens
            onMounted(() => {
                const modal = document.getElementById('liquidHelperModal');
                if (modal) {
                    modal.addEventListener('shown.bs.modal', () => {
                        if (filters.value.length === 0) {
                            loadDictionary();
                        }
                        // Focus search input
                        const searchInput = modal.querySelector(
                            'input[type="search"]'
                        );
                        searchInput?.focus();
                    });
                }
            });

            return {
                loading, error, searchQuery,
                activeTab, context, copyFeedback,
                filteredFilters, filteredTags,
                filteredFields, groupedFields,
                getFieldExpression,
                copyToClipboard, insertExpression,
                loadDictionary,
            };
        },

        template: `
            <div>
                <!-- Search + Context -->
                <div class="d-flex gap-2 mb-3">
                    <input type="search"
                           class="form-control"
                           placeholder="Search filters, tags, fields..."
                           v-model="searchQuery" />
                    <select class="form-select" style="max-width: 160px"
                            v-model="context">
                        <option value="template">Template</option>
                        <option value="workflow">Workflow</option>
                        <option value="widget">Widget</option>
                    </select>
                </div>

                <!-- Tabs -->
                <ul class="nav nav-tabs mb-3">
                    <li class="nav-item">
                        <button class="nav-link"
                                :class="{ active: activeTab === 'filters' }"
                                @click="activeTab = 'filters'">
                            Filters
                            <span class="badge bg-secondary ms-1">
                                {{ filteredFilters.length }}
                            </span>
                        </button>
                    </li>
                    <li class="nav-item">
                        <button class="nav-link"
                                :class="{ active: activeTab === 'tags' }"
                                @click="activeTab = 'tags'">
                            Tags
                            <span class="badge bg-secondary ms-1">
                                {{ filteredTags.length }}
                            </span>
                        </button>
                    </li>
                    <li class="nav-item">
                        <button class="nav-link"
                                :class="{ active: activeTab === 'fields' }"
                                @click="activeTab = 'fields'">
                            Content Fields
                            <span class="badge bg-secondary ms-1">
                                {{ filteredFields.length }}
                            </span>
                        </button>
                    </li>
                </ul>

                <!-- Loading -->
                <div v-if="loading" class="text-center py-4">
                    <div class="spinner-border spinner-border-sm" role="status">
                        <span class="visually-hidden">Loading...</span>
                    </div>
                    <span class="ms-2">Loading dictionary...</span>
                </div>

                <!-- Error -->
                <div v-else-if="error" class="alert alert-danger">
                    {{ error }}
                    <button class="btn btn-sm btn-outline-danger ms-2"
                            @click="loadDictionary">
                        Retry
                    </button>
                </div>

                <!-- Filters Tab -->
                <div v-else-if="activeTab === 'filters'">
                    <div v-if="filteredFilters.length === 0"
                         class="text-muted text-center py-3">
                        No filters match your search.
                    </div>
                    <div v-for="filter in filteredFilters" :key="filter.name"
                         class="card mb-2">
                        <div class="card-body py-2 px-3">
                            <div class="d-flex justify-content-between
                                        align-items-start">
                                <div>
                                    <strong>{{ filter.name }}</strong>
                                    <span class="badge bg-light text-dark ms-2">
                                        {{ filter.category }}
                                    </span>
                                    <p class="mb-1 small text-muted">
                                        {{ filter.description }}
                                    </p>
                                    <code class="small">
                                        {{ filter.syntax }}
                                    </code>
                                </div>
                                <button class="btn btn-sm btn-outline-primary"
                                        @click="copyToClipboard(
                                            filter.syntax, filter.name)"
                                        :title="copyFeedback === filter.name
                                            ? 'Copied!' : 'Copy'">
                                    {{ copyFeedback === filter.name
                                        ? 'Copied!' : 'Copy' }}
                                </button>
                            </div>
                        </div>
                    </div>
                </div>

                <!-- Tags Tab -->
                <div v-else-if="activeTab === 'tags'">
                    <div v-if="filteredTags.length === 0"
                         class="text-muted text-center py-3">
                        No tags match your search.
                    </div>
                    <div v-for="tag in filteredTags" :key="tag.name"
                         class="card mb-2">
                        <div class="card-body py-2 px-3">
                            <div class="d-flex justify-content-between
                                        align-items-start">
                                <div>
                                    <strong>{{ tag.name }}</strong>
                                    <span class="badge bg-light text-dark ms-2">
                                        {{ tag.category }}
                                    </span>
                                    <span v-if="tag.isBlock"
                                          class="badge bg-info ms-1">
                                        block
                                    </span>
                                    <p class="mb-1 small text-muted">
                                        {{ tag.description }}
                                    </p>
                                    <code class="small">
                                        {{ tag.syntax }}
                                    </code>
                                </div>
                                <button class="btn btn-sm btn-outline-primary"
                                        @click="copyToClipboard(
                                            tag.syntax, tag.name)"
                                        :title="copyFeedback === tag.name
                                            ? 'Copied!' : 'Copy'">
                                    {{ copyFeedback === tag.name
                                        ? 'Copied!' : 'Copy' }}
                                </button>
                            </div>
                        </div>
                    </div>
                </div>

                <!-- Content Fields Tab -->
                <div v-else-if="activeTab === 'fields'">
                    <div v-if="filteredFields.length === 0"
                         class="text-muted text-center py-3">
                        No content fields found. Enable fields in Content
                        Definition by checking "Include in Liquid Helper".
                    </div>
                    <div v-for="(group, typeName) in groupedFields"
                         :key="typeName" class="mb-3">
                        <h6 class="text-muted">
                            {{ group.displayName }}
                        </h6>
                        <div v-for="field in group.fields"
                             :key="typeName + field.fieldName + field.propertyName"
                             class="card mb-2">
                            <div class="card-body py-2 px-3">
                                <div class="d-flex justify-content-between
                                            align-items-start">
                                    <div>
                                        <strong>
                                            {{ field.fieldDisplayName }}
                                        </strong>
                                        <span
                                            class="badge bg-light text-dark ms-2"
                                        >
                                            {{ field.fieldType }}
                                        </span>
                                        <p class="mb-1 small text-muted">
                                            {{ field.partDisplayName }}
                                            → {{ field.propertyName }}
                                        </p>
                                        <code class="small">
                                            {{ getFieldExpression(field) }}
                                        </code>
                                    </div>
                                    <div class="d-flex gap-1">
                                        <button
                                            class="btn btn-sm btn-outline-secondary"
                                            @click="insertExpression(
                                                getFieldExpression(field))"
                                            title="Insert at cursor">
                                            Insert
                                        </button>
                                        <button
                                            class="btn btn-sm btn-outline-primary"
                                            @click="copyToClipboard(
                                                getFieldExpression(field),
                                                field.fieldName)"
                                            :title="copyFeedback === field.fieldName
                                                ? 'Copied!' : 'Copy'">
                                            {{ copyFeedback === field.fieldName
                                                ? 'Copied!' : 'Copy' }}
                                        </button>
                                    </div>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
        `,
    });

    // Mount when DOM is ready
    if (document.getElementById('liquid-helper-app')) {
        app.mount('#liquid-helper-app');
    } else {
        document.addEventListener('DOMContentLoaded', () => {
            if (document.getElementById('liquid-helper-app')) {
                app.mount('#liquid-helper-app');
            }
        });
    }
})();
```

## Design Notes

- **No build step**: Vue 3 is loaded via CDN, the app uses the Options API `setup()` function with `template` string. No `.vue` files, no bundler.
- **Lazy loading**: Data is fetched only when the modal opens for the first time (`shown.bs.modal` event).
- **Search**: Filters across name, description, and category simultaneously.
- **Context selector**: Changes the Liquid expression format for content fields (see Phase 10 for full details).
- **Copy feedback**: Shows "Copied!" briefly after copying.
- **Insert button**: Placeholder — delegates to clipboard for now. Phase 8/9 adds editor-aware insertion.

## Verification

1. Build and enable module
2. Navigate to any admin page
3. Click "Liquid" button in toolbar
4. Confirm: modal opens, data loads, tabs work
5. Type in search box — items filter in real time
6. Click "Copy" — expression copies to clipboard
7. Switch context dropdown — content field expressions change
8. Close and reopen modal — should not re-fetch

## Dependencies on Other Phases
- **Blocks**: Phase 8 (Focus Tracking), Phase 9 (Insertion), Phase 10 (Context logic)
