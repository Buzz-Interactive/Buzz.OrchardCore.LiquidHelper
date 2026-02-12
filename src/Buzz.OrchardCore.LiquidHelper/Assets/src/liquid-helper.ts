import { createApp, ref, computed, onMounted, type Ref, type ComputedRef } from 'vue';

// ── Type definitions ────────────────────────────────────────────────

interface FilterItem {
    name: string;
    description?: string;
    category: string;
    syntax: string;
    source?: string;
}

interface TagItem {
    name: string;
    description: string;
    category: string;
    syntax: string;
    source?: string;
    isBlock?: boolean;
}

interface ContentField {
    fieldName: string;
    partName: string;
    contentType: string;
    fieldDisplayName: string;
    contentTypeDisplayName: string;
    partDisplayName: string;
    propertyName: string;
    fieldType: string;
    templatePath: string;
}

interface ExtensionItem {
    name: string;
    displayName?: string;
    description?: string;
    category: string;
    subcategory?: string;
    syntax: string;
    badge?: string;
    badgeClass?: string;
}

interface ExtensionCategory {
    name: string;
}

interface Visibility {
    showFilters: boolean;
    showTags: boolean;
    showContentFields: boolean;
    showExtensions: boolean;
    showUndocumented: boolean;
}

interface EditorTargetMonaco {
    type: 'monaco';
    editor: MonacoEditor;
    position: MonacoPosition | null;
    selection: MonacoSelection | null;
}

interface EditorTargetTextarea {
    type: 'textarea';
    element: HTMLTextAreaElement;
    selectionStart: number;
    selectionEnd: number;
}

interface EditorTargetTrumbowyg {
    type: 'trumbowyg';
    element: HTMLElement;
    range: Range | null;
}

type EditorTarget = EditorTargetMonaco | EditorTargetTextarea | EditorTargetTrumbowyg;

interface InsertFeedback {
    key: string;
    type: 'inserted' | 'copied';
}

interface VisibleSection {
    type: string;
    heading: string;
    category?: string;
    subcategory?: string | null;
    items: FilterItem[] | TagItem[] | ContentField[] | ExtensionItem[];
}

interface DictionaryResponse {
    filters?: FilterItem[];
    tags?: TagItem[];
    contentFields?: ContentField[];
    extensionItems?: ExtensionItem[];
    extensionCategories?: ExtensionCategory[];
    visibility?: Visibility;
}

// Monaco editor types (available globally when Monaco is loaded)
interface MonacoPosition {
    lineNumber: number;
    column: number;
}

interface MonacoSelection {
    startLineNumber: number;
    startColumn: number;
    endLineNumber: number;
    endColumn: number;
    isEmpty(): boolean;
}

interface MonacoEditor {
    getDomNode(): HTMLElement | null;
    getPosition(): MonacoPosition;
    getSelection(): MonacoSelection;
    executeEdits(source: string, edits: MonacoEdit[]): void;
    focus(): void;
}

interface MonacoEdit {
    range: MonacoSelection | { startLineNumber: number; startColumn: number; endLineNumber: number; endColumn: number };
    text: string;
    forceMoveMarkers: boolean;
}

declare const monaco: { editor: { getEditors?(): MonacoEditor[] } } | undefined;
declare const bootstrap: { Popover: { getInstance(el: Element): unknown; new(el: Element): unknown } };

// ── App ─────────────────────────────────────────────────────────────

const app = createApp({
    setup() {
        // State
        const loading: Ref<boolean> = ref(true);
        const error: Ref<string | null> = ref(null);
        const searchQuery: Ref<string> = ref('');
        const activeTab: Ref<string> = ref('all');
        const copyFeedback: Ref<string | null> = ref(null);

        // Focus tracking — stores the editor that was focused before the modal opened
        const lastEditor: Ref<EditorTarget | null> = ref(null);

        // Insert feedback — tracks which field's Insert button to show feedback on
        const insertFeedback: Ref<InsertFeedback | null> = ref(null);

        // Data
        const filters: Ref<FilterItem[]> = ref([]);
        const tags: Ref<TagItem[]> = ref([]);
        const contentFields: Ref<ContentField[]> = ref([]);
        const extensionItems: Ref<ExtensionItem[]> = ref([]);
        const extensionCategories: Ref<ExtensionCategory[]> = ref([]);

        // Visibility flags from site settings
        const visibility: Ref<Visibility> = ref({
            showFilters: true,
            showTags: true,
            showContentFields: true,
            showExtensions: true,
            showUndocumented: true,
        });

        // Sort OC-sourced items before Fluid items
        function ocFirst(a: { source?: string }, b: { source?: string }): number {
            const aOc = a.source && a.source.startsWith('OrchardCore') ? 0 : 1;
            const bOc = b.source && b.source.startsWith('OrchardCore') ? 0 : 1;
            return aOc - bOc;
        }

        // Documented filters only (excludes undocumented)
        const filteredFilters: ComputedRef<FilterItem[]> = computed(() => {
            let list = filters.value.filter((f) => f.source !== 'Unknown');
            if (searchQuery.value) {
                const q = searchQuery.value.toLowerCase();
                list = list.filter(
                    (f) =>
                        f.name.toLowerCase().includes(q) ||
                        (f.description && f.description.toLowerCase().includes(q)) ||
                        f.category.toLowerCase().includes(q),
                );
            }
            return list.slice().sort(ocFirst);
        });

        // Undocumented filters only
        const undocumentedFilters: ComputedRef<FilterItem[]> = computed(() => {
            let list = filters.value.filter((f) => f.source === 'Unknown');
            if (searchQuery.value) {
                const q = searchQuery.value.toLowerCase();
                list = list.filter(
                    (f) =>
                        f.name.toLowerCase().includes(q) ||
                        f.category.toLowerCase().includes(q),
                );
            }
            return list.slice().sort((a, b) => a.name.localeCompare(b.name));
        });

        // Count of undocumented filters
        const undocumentedCount: ComputedRef<number> = computed(() => {
            return undocumentedFilters.value.length;
        });

        const filteredTags: ComputedRef<TagItem[]> = computed(() => {
            let list = tags.value;
            if (searchQuery.value) {
                const q = searchQuery.value.toLowerCase();
                list = list.filter(
                    (t) =>
                        t.name.toLowerCase().includes(q) ||
                        t.description.toLowerCase().includes(q) ||
                        t.category.toLowerCase().includes(q),
                );
            }
            return list.slice().sort(ocFirst);
        });

        const filteredFields: ComputedRef<ContentField[]> = computed(() => {
            if (!searchQuery.value) return contentFields.value;
            const q = searchQuery.value.toLowerCase();
            return contentFields.value.filter(
                (f) =>
                    f.fieldName.toLowerCase().includes(q) ||
                    f.partName.toLowerCase().includes(q) ||
                    f.contentType.toLowerCase().includes(q) ||
                    f.fieldDisplayName.toLowerCase().includes(q) ||
                    f.contentTypeDisplayName.toLowerCase().includes(q),
            );
        });

        const filteredExtensionItems: ComputedRef<ExtensionItem[]> = computed(() => {
            let list = extensionItems.value;
            if (searchQuery.value) {
                const q = searchQuery.value.toLowerCase();
                list = list.filter(
                    (item) =>
                        item.name.toLowerCase().includes(q) ||
                        (item.displayName && item.displayName.toLowerCase().includes(q)) ||
                        (item.description && item.description.toLowerCase().includes(q)) ||
                        item.category.toLowerCase().includes(q) ||
                        (item.subcategory && item.subcategory.toLowerCase().includes(q)),
                );
            }
            return list;
        });

        // Get items for a specific extension category
        function extensionCategoryItems(category: string): ExtensionItem[] {
            return filteredExtensionItems.value.filter((item) => item.category === category);
        }

        // Get count for extension category
        function extensionCategoryCount(category: string): number {
            return extensionCategoryItems(category).length;
        }

        // Get unique subcategories within an extension category
        function extensionSubcategories(category: string): string[] {
            const items = extensionCategoryItems(category);
            const seen = new Set<string>();
            const subs: string[] = [];
            for (const item of items) {
                const sub = item.subcategory || '';
                if (!seen.has(sub)) {
                    seen.add(sub);
                    subs.push(sub);
                }
            }
            return subs;
        }

        // Get items within a subcategory of an extension category
        function extensionSubcategoryItems(category: string, subcategory: string): ExtensionItem[] {
            return extensionCategoryItems(category).filter(
                (item) => (item.subcategory || '') === subcategory,
            );
        }

        // Unique categories from filters, preserving manifest order
        const filterCategories: ComputedRef<string[]> = computed(() => {
            const seen = new Set<string>();
            const cats: string[] = [];
            for (const f of filters.value) {
                if (!seen.has(f.category)) {
                    seen.add(f.category);
                    cats.push(f.category);
                }
            }
            return cats;
        });

        // Unique categories from tags, preserving manifest order
        const tagCategories: ComputedRef<string[]> = computed(() => {
            const seen = new Set<string>();
            const cats: string[] = [];
            for (const t of tags.value) {
                if (!seen.has(t.category)) {
                    seen.add(t.category);
                    cats.push(t.category);
                }
            }
            return cats;
        });

        // Count of search-filtered items per category
        function categoryCount(type: string, category: string): number {
            const source = type === 'filter' ? filteredFilters.value : filteredTags.value;
            return source.filter((x) => x.category === category).length;
        }

        // Items to display based on activeTab + searchQuery + visibility settings
        const visibleItems: ComputedRef<VisibleSection[]> = computed(() => {
            const tab = activeTab.value;
            const vis = visibility.value;
            const items: VisibleSection[] = [];

            // Undocumented tab - show only undocumented filters
            if (tab === 'undocumented') {
                if (vis.showUndocumented) {
                    const uf = undocumentedFilters.value;
                    if (uf.length) items.push({ type: 'undocumented', heading: 'Undocumented Filters', items: uf });
                }
                return items;
            }

            if ((tab === 'all' || tab.startsWith('filter:')) && vis.showFilters) {
                let f = filteredFilters.value;
                if (tab.startsWith('filter:'))
                    f = f.filter((x) => x.category === tab.slice(7));
                if (f.length) items.push({ type: 'filters', heading: 'Filters', items: f });
            }

            if ((tab === 'all' || tab.startsWith('tag:')) && vis.showTags) {
                let t = filteredTags.value;
                if (tab.startsWith('tag:'))
                    t = t.filter((x) => x.category === tab.slice(4));
                if (t.length) items.push({ type: 'tags', heading: 'Tags', items: t });
            }

            if ((tab === 'all' || tab === 'fields') && vis.showContentFields) {
                const cf = filteredFields.value;
                if (cf.length) items.push({ type: 'fields', heading: 'Content Fields', items: cf });
            }

            // Extension categories
            if (vis.showExtensions) {
                if (tab === 'all') {
                    for (const cat of extensionCategories.value) {
                        const extItems = extensionCategoryItems(cat.name);
                        if (extItems.length) {
                            items.push({
                                type: 'extension',
                                heading: cat.name,
                                category: cat.name,
                                items: extItems,
                            });
                        }
                    }
                } else if (tab.startsWith('ext:')) {
                    // Parse tab format: 'ext:Category' or 'ext:Category:Subcategory'
                    const extParts = tab.slice(4).split(':');
                    const catName = extParts[0];
                    const subName = extParts.length > 1 ? extParts.slice(1).join(':') : null;

                    let extItems: ExtensionItem[];
                    let heading: string;
                    if (subName !== null) {
                        extItems = extensionSubcategoryItems(catName, subName);
                        heading = subName || catName;
                    } else {
                        extItems = extensionCategoryItems(catName);
                        heading = catName;
                    }

                    if (extItems.length) {
                        items.push({
                            type: 'extension',
                            heading: heading,
                            category: catName,
                            subcategory: subName,
                            items: extItems,
                        });
                    }
                }
            }

            return items;
        });

        // Whether the current view has zero visible items
        const noResults: ComputedRef<boolean> = computed(() => {
            return visibleItems.value.length === 0;
        });

        // Get expression for a content field
        function getFieldExpression(field: ContentField): string {
            return '{{ ' + field.templatePath + ' }}';
        }

        // Copy to clipboard
        async function copyToClipboard(text: string, itemName: string | null): Promise<void> {
            try {
                await navigator.clipboard.writeText(text);
            } catch {
                const textarea = document.createElement('textarea');
                textarea.value = text;
                textarea.style.position = 'fixed';
                textarea.style.opacity = '0';
                document.body.appendChild(textarea);
                textarea.select();
                document.execCommand('copy');
                document.body.removeChild(textarea);
            }
            copyFeedback.value = itemName;
            setTimeout(() => {
                copyFeedback.value = null;
            }, 1500);
        }

        // Capture the focused editor element before the modal steals focus.
        function captureEditorFocus(): void {
            const active = document.activeElement as HTMLElement | null;

            // 1. Monaco — active element will be inside .monaco-editor
            const monacoContainer = active ? active.closest('.monaco-editor') : null;
            if (monacoContainer && typeof monaco !== 'undefined' && monaco.editor) {
                const editors = monaco.editor.getEditors
                    ? monaco.editor.getEditors()
                    : [];
                for (let i = 0; i < editors.length; i++) {
                    const domNode = editors[i].getDomNode();
                    if (domNode && monacoContainer.contains(domNode)) {
                        lastEditor.value = {
                            type: 'monaco',
                            editor: editors[i],
                            position: editors[i].getPosition(),
                            selection: editors[i].getSelection(),
                        };
                        return;
                    }
                }
            }

            // 2. Trumbowyg — contenteditable div inside .trumbowyg-box
            const trumbowygEl = active
                ? active.closest('.trumbowyg-editor')
                : null;
            if (trumbowygEl) {
                const sel = window.getSelection();
                const range =
                    sel && sel.rangeCount > 0
                        ? sel.getRangeAt(0).cloneRange()
                        : null;
                lastEditor.value = {
                    type: 'trumbowyg',
                    element: trumbowygEl as HTMLElement,
                    range: range,
                };
                return;
            }

            // 3. Plain textarea
            if (active && active.tagName === 'TEXTAREA') {
                const ta = active as HTMLTextAreaElement;
                lastEditor.value = {
                    type: 'textarea',
                    element: ta,
                    selectionStart: ta.selectionStart,
                    selectionEnd: ta.selectionEnd,
                };
                return;
            }

            // No recognised editor
            lastEditor.value = null;
        }

        // Insert text into the editor that was focused before the modal opened.
        function insertExpression(text: string, feedbackKey: string): void {
            const target = lastEditor.value;

            function showFeedback(type: 'inserted' | 'copied'): void {
                insertFeedback.value = { key: feedbackKey, type: type };
                setTimeout(() => {
                    insertFeedback.value = null;
                }, 1500);
            }

            if (!target) {
                copyToClipboard(text, null);
                showFeedback('copied');
                return;
            }

            try {
                if (target.type === 'monaco') {
                    insertIntoMonaco(target, text);
                } else if (target.type === 'textarea') {
                    insertIntoTextarea(target, text);
                } else if (target.type === 'trumbowyg') {
                    insertIntoTrumbowyg(target, text);
                } else {
                    copyToClipboard(text, null);
                    showFeedback('copied');
                    return;
                }
                showFeedback('inserted');
            } catch {
                copyToClipboard(text, null);
                showFeedback('copied');
            }
        }

        function getInsertLabel(feedbackKey: string): string {
            if (insertFeedback.value && insertFeedback.value.key === feedbackKey) {
                return insertFeedback.value.type === 'inserted'
                    ? 'Inserted!'
                    : 'Copied!';
            }
            return 'Insert';
        }

        function insertIntoMonaco(target: EditorTargetMonaco, text: string): void {
            const editor = target.editor;
            const pos = target.position || editor.getPosition();
            const sel = target.selection;

            const range = sel && !sel.isEmpty()
                ? sel
                : {
                    startLineNumber: pos.lineNumber,
                    startColumn: pos.column,
                    endLineNumber: pos.lineNumber,
                    endColumn: pos.column,
                };

            editor.executeEdits('liquid-helper', [
                { range: range, text: text, forceMoveMarkers: true },
            ]);
            editor.focus();
        }

        function insertIntoTextarea(target: EditorTargetTextarea, text: string): void {
            const el = target.element;
            const start = target.selectionStart;
            const end = target.selectionEnd;
            const value = el.value;

            el.value = value.substring(0, start) + text + value.substring(end);
            el.selectionStart = el.selectionEnd = start + text.length;

            // Trigger input event so frameworks pick up the change
            el.dispatchEvent(new Event('input', { bubbles: true }));
            el.focus();
        }

        function insertIntoTrumbowyg(target: EditorTargetTrumbowyg, text: string): void {
            const el = target.element;
            el.focus();

            if (target.range) {
                const sel = window.getSelection();
                if (sel) {
                    sel.removeAllRanges();
                    sel.addRange(target.range);
                }
            }

            document.execCommand('insertText', false, text);
        }

        // Fetch data
        async function loadDictionary(): Promise<void> {
            loading.value = true;
            error.value = null;

            try {
                const el = document.getElementById('liquid-helper-app') as HTMLElement | null;
                const baseUrl = el?.dataset.dictionaryUrl;
                const routeScope = el?.dataset.routeScope;

                if (!baseUrl) {
                    throw new Error('Dictionary URL not configured');
                }

                // Append scope parameter if available
                let url = baseUrl;
                if (routeScope) {
                    const separator = baseUrl.indexOf('?') >= 0 ? '&' : '?';
                    url = baseUrl + separator + 'scope=' + encodeURIComponent(routeScope);
                }

                const tokenInput = document.querySelector(
                    'input[name="__RequestVerificationToken"]',
                ) as HTMLInputElement | null;
                const token = tokenInput ? tokenInput.value : '';

                const headers: Record<string, string> = {};
                if (token) {
                    headers['RequestVerificationToken'] = token;
                }

                const response = await fetch(url, { headers });

                if (!response.ok) {
                    throw new Error(
                        'Failed to load dictionary: ' + response.status,
                    );
                }

                const data: DictionaryResponse = await response.json();
                filters.value = data.filters || [];
                tags.value = data.tags || [];
                contentFields.value = data.contentFields || [];
                extensionItems.value = data.extensionItems || [];
                extensionCategories.value = data.extensionCategories || [];
                if (data.visibility) {
                    visibility.value = data.visibility;
                }
            } catch (err) {
                error.value = (err as Error).message;
            } finally {
                loading.value = false;
            }
        }

        // Load data when modal opens
        onMounted(() => {
            const modal = document.getElementById('liquidHelperModal');
            if (modal) {
                // Capture editor focus BEFORE the modal steals it
                modal.addEventListener('show.bs.modal', () => {
                    captureEditorFocus();
                });

                modal.addEventListener('shown.bs.modal', () => {
                    if (filters.value.length === 0) {
                        loadDictionary();
                    }
                    // Initialise Bootstrap popovers inside the modal
                    const popovers = modal.querySelectorAll('[data-bs-toggle="popover"]');
                    popovers.forEach((el) => {
                        if (!bootstrap.Popover.getInstance(el)) {
                            new bootstrap.Popover(el);
                        }
                    });
                    const searchInput = modal.querySelector(
                        'input[type="search"]',
                    ) as HTMLInputElement | null;
                    if (searchInput) searchInput.focus();
                });
            }
        });

        return {
            loading,
            error,
            searchQuery,
            activeTab,
            copyFeedback,
            insertFeedback,
            lastEditor,
            visibility,
            filteredFilters,
            filteredTags,
            filteredFields,
            filteredExtensionItems,
            undocumentedFilters,
            undocumentedCount,
            filterCategories,
            tagCategories,
            extensionCategories,
            visibleItems,
            categoryCount,
            extensionCategoryCount,
            extensionSubcategories,
            extensionSubcategoryItems,
            noResults,
            getFieldExpression,
            copyToClipboard,
            insertExpression,
            getInsertLabel,
            loadDictionary,
        };
    },

    template:
        /* html */
        `
            <div>
                <div v-if="loading" class="text-center py-4">
                    <div class="spinner-border spinner-border-sm" role="status">
                        <span class="visually-hidden">Loading...</span>
                    </div>
                    <span class="ms-2">Loading dictionary...</span>
                </div>
                <div v-else-if="error" class="alert alert-danger">
                    {{ error }}
                    <button class="btn btn-sm btn-outline-danger ms-2"
                            @click="loadDictionary">
                        Retry
                    </button>
                </div>
                <div v-else class="row">
                    <div class="col-sm-3 col-md-3 col-lg-2">
                        <div class="mb-3">
                            <input type="search" class="form-control" placeholder="Search..." v-model="searchQuery">
                        </div>
                        <ul class="nav nav-pills flex-column">
                            <li class="nav-item">
                                <button class="nav-link" :class="{ active: activeTab === 'all' }"
                                        @click="activeTab = 'all'">
                                    <span class="nav-label">All</span>
                                </button>
                            </li>

                            <template v-if="visibility.showFilters">
                                <li class="nav-section-heading">Filters</li>
                                <li class="nav-item" v-for="cat in filterCategories" :key="'fc-' + cat">
                                    <button class="nav-link" :class="{ active: activeTab === 'filter:' + cat }"
                                            :title="cat"
                                            @click="activeTab = 'filter:' + cat">
                                        <span class="nav-label">{{ cat }}</span>
                                        <span class="badge">{{ categoryCount('filter', cat) }}</span>
                                    </button>
                                </li>
                            </template>

                            <template v-if="visibility.showTags">
                                <li class="nav-section-heading">Tags</li>
                                <li class="nav-item" v-for="cat in tagCategories" :key="'tc-' + cat">
                                    <button class="nav-link" :class="{ active: activeTab === 'tag:' + cat }"
                                            :title="cat"
                                            @click="activeTab = 'tag:' + cat">
                                        <span class="nav-label">{{ cat }}</span>
                                        <span class="badge">{{ categoryCount('tag', cat) }}</span>
                                    </button>
                                </li>
                            </template>

                            <template v-if="visibility.showContentFields">
                                <li class="nav-section-heading">Content</li>
                                <li class="nav-item">
                                    <button class="nav-link" :class="{ active: activeTab === 'fields' }"
                                            @click="activeTab = 'fields'">
                                        <span class="nav-label">Fields</span>
                                        <span class="badge">{{ filteredFields.length }}</span>
                                    </button>
                                </li>
                            </template>

                            <template v-if="visibility.showExtensions">
                                <template v-for="cat in extensionCategories" :key="'ext-header-' + cat.name">
                                    <li class="nav-section-heading">{{ cat.name }}</li>
                                    <li class="nav-item" v-for="sub in extensionSubcategories(cat.name)" :key="'ext-' + cat.name + '-' + sub">
                                        <button class="nav-link" :class="{ active: activeTab === 'ext:' + cat.name + ':' + sub }"
                                                :title="sub || '(No group)'"
                                                @click="activeTab = 'ext:' + cat.name + ':' + sub">
                                            <span class="nav-label">{{ sub || '(No group)' }}</span>
                                            <span class="badge">{{ extensionSubcategoryItems(cat.name, sub).length }}</span>
                                        </button>
                                    </li>
                                    <li class="nav-item" v-if="extensionSubcategories(cat.name).length === 0">
                                        <button class="nav-link" :class="{ active: activeTab === 'ext:' + cat.name }"
                                                @click="activeTab = 'ext:' + cat.name">
                                            <span class="nav-label">All</span>
                                            <span class="badge">{{ extensionCategoryCount(cat.name) }}</span>
                                        </button>
                                    </li>
                                </template>
                            </template>

                            <template v-if="visibility.showUndocumented && undocumentedCount > 0">
                                <li class="nav-section-heading">Other</li>
                                <li class="nav-item">
                                    <button class="nav-link" :class="{ active: activeTab === 'undocumented' }"
                                            @click="activeTab = 'undocumented'">
                                        <span class="nav-label">Undocumented</span>
                                        <span class="badge">{{ undocumentedCount }}</span>
                                    </button>
                                </li>
                            </template>
                        </ul>
                    </div>
                    <div class="col-sm-9 col-md-9 col-lg-10">
                        <div v-for="section in visibleItems" :key="section.type + section.heading">
                            <h6 v-if="activeTab === 'all'" class="text-muted mb-2">{{ section.heading }}</h6>
                            <div class="row row-cols-1 row-cols-md-2 row-cols-xl-3 g-2 mb-3">
                                <template v-if="section.type === 'filters'">
                                    <div class="col" v-for="item in section.items" :key="'f-' + item.name">
                                        <div class="card h-100" :class="{ 'lh-card-oc': item.source && item.source.startsWith('OrchardCore') }">
                                            <div class="card-body py-2 px-3 d-flex flex-column">
                                                <div class="d-flex align-items-center mb-1">
                                                    <strong class="lh-card-name">{{ item.name }}</strong>
                                                    <span class="badge bg-light text-dark ms-auto">{{ item.category }}</span>
                                                    <button class="lh-copy-btn ms-2" :class="{ copied: copyFeedback === item.name }"
                                                            title="Copy to clipboard"
                                                            @click="copyToClipboard(item.syntax, item.name)">
                                                        <i :class="copyFeedback === item.name ? 'fa-solid fa-check' : 'fa-regular fa-copy'"></i>
                                                    </button>
                                                </div>
                                                <p v-if="item.description" class="lh-card-desc">{{ item.description }}</p>
                                                <span v-if="item.source" class="lh-card-source">{{ item.source }}</span>
                                                <div class="lh-card-footer">
                                                    <code class="lh-card-code">{{ item.syntax }}</code>
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </template>
                                <template v-if="section.type === 'tags'">
                                    <div class="col" v-for="item in section.items" :key="'t-' + item.name">
                                        <div class="card h-100" :class="{ 'lh-card-oc': item.source && item.source.startsWith('OrchardCore') }">
                                            <div class="card-body py-2 px-3 d-flex flex-column">
                                                <div class="d-flex align-items-center mb-1">
                                                    <strong class="lh-card-name">{{ item.name }}</strong>
                                                    <div class="d-flex gap-1 ms-auto">
                                                        <span v-if="item.isBlock" class="badge bg-info">block</span>
                                                        <span class="badge bg-light text-dark">{{ item.category }}</span>
                                                    </div>
                                                    <button class="lh-copy-btn ms-2" :class="{ copied: copyFeedback === item.name }"
                                                            title="Copy to clipboard"
                                                            @click="copyToClipboard(item.syntax, item.name)">
                                                        <i :class="copyFeedback === item.name ? 'fa-solid fa-check' : 'fa-regular fa-copy'"></i>
                                                    </button>
                                                </div>
                                                <p class="lh-card-desc">{{ item.description }}</p>
                                                <span v-if="item.source" class="lh-card-source">{{ item.source }}</span>
                                                <div class="lh-card-footer">
                                                    <code class="lh-card-code">{{ item.syntax }}</code>
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </template>
                                <template v-if="section.type === 'fields'">
                                    <div class="col" v-for="field in section.items"
                                         :key="'cf-' + field.contentType + field.fieldName + field.propertyName">
                                        <div class="card h-100">
                                            <div class="card-body py-2 px-3 d-flex flex-column">
                                                <div class="d-flex align-items-center mb-1">
                                                    <strong class="lh-card-name">{{ field.fieldDisplayName }}</strong>
                                                    <span class="badge bg-light text-dark ms-auto">{{ field.fieldType }}</span>
                                                    <button class="lh-copy-btn ms-2" :class="{ copied: copyFeedback === field.fieldName }"
                                                            title="Copy to clipboard"
                                                            @click="copyToClipboard(getFieldExpression(field), field.fieldName)">
                                                        <i :class="copyFeedback === field.fieldName ? 'fa-solid fa-check' : 'fa-regular fa-copy'"></i>
                                                    </button>
                                                </div>
                                                <p class="lh-card-desc">{{ field.partDisplayName }} &rarr; {{ field.propertyName }}</p>
                                                <div class="lh-card-footer">
                                                    <code class="lh-card-code">{{ getFieldExpression(field) }}</code>
                                                    <button class="btn btn-primary lh-insert-btn ms-auto"
                                                            @click="insertExpression(getFieldExpression(field), field.contentType + field.fieldName + field.propertyName)">
                                                        {{ getInsertLabel(field.contentType + field.fieldName + field.propertyName) }}
                                                    </button>
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </template>
                                <template v-if="section.type === 'extension'">
                                    <!-- When viewing a specific subcategory, render items directly -->
                                    <template v-if="section.subcategory !== undefined">
                                        <div class="col" v-for="item in section.items"
                                             :key="'ext-' + item.category + '-' + item.name">
                                            <div class="card h-100">
                                                <div class="card-body py-2 px-3 d-flex flex-column">
                                                    <div class="d-flex align-items-center mb-1">
                                                        <strong class="lh-card-name">{{ item.displayName || item.name }}</strong>
                                                        <span v-if="item.badge" class="badge ms-auto" :class="item.badgeClass || 'bg-info'">{{ item.badge }}</span>
                                                        <button class="lh-copy-btn ms-2" :class="{ copied: copyFeedback === item.name }"
                                                                title="Copy to clipboard"
                                                                @click="copyToClipboard(item.syntax, item.name)">
                                                            <i :class="copyFeedback === item.name ? 'fa-solid fa-check' : 'fa-regular fa-copy'"></i>
                                                        </button>
                                                    </div>
                                                    <p v-if="item.description" class="lh-card-desc">{{ item.description }}</p>
                                                    <div class="lh-card-footer">
                                                        <code class="lh-card-code">{{ item.syntax }}</code>
                                                        <button class="btn btn-primary lh-insert-btn ms-auto"
                                                                @click="insertExpression(item.syntax, 'ext-' + item.category + item.name)">
                                                            {{ getInsertLabel('ext-' + item.category + item.name) }}
                                                        </button>
                                                    </div>
                                                </div>
                                            </div>
                                        </div>
                                    </template>
                                    <!-- When viewing whole category (e.g., from "All"), show subcategory headers -->
                                    <template v-else v-for="subcategory in extensionSubcategories(section.category)" :key="'sub-' + section.category + '-' + subcategory">
                                        <div class="col-12" v-if="subcategory">
                                            <h6 class="text-muted mt-2 mb-1">{{ subcategory }} <span class="badge bg-secondary">{{ extensionSubcategoryItems(section.category, subcategory).length }}</span></h6>
                                        </div>
                                        <div class="col" v-for="item in extensionSubcategoryItems(section.category, subcategory)"
                                             :key="'ext-' + item.category + '-' + item.name + '-' + subcategory">
                                            <div class="card h-100">
                                                <div class="card-body py-2 px-3 d-flex flex-column">
                                                    <div class="d-flex align-items-center mb-1">
                                                        <strong class="lh-card-name">{{ item.displayName || item.name }}</strong>
                                                        <span v-if="item.badge" class="badge ms-auto" :class="item.badgeClass || 'bg-info'">{{ item.badge }}</span>
                                                        <button class="lh-copy-btn ms-2" :class="{ copied: copyFeedback === item.name }"
                                                                title="Copy to clipboard"
                                                                @click="copyToClipboard(item.syntax, item.name)">
                                                            <i :class="copyFeedback === item.name ? 'fa-solid fa-check' : 'fa-regular fa-copy'"></i>
                                                        </button>
                                                    </div>
                                                    <p v-if="item.description" class="lh-card-desc">{{ item.description }}</p>
                                                    <div class="lh-card-footer">
                                                        <code class="lh-card-code">{{ item.syntax }}</code>
                                                        <button class="btn btn-primary lh-insert-btn ms-auto"
                                                                @click="insertExpression(item.syntax, 'ext-' + item.category + item.name)">
                                                            {{ getInsertLabel('ext-' + item.category + item.name) }}
                                                        </button>
                                                    </div>
                                                </div>
                                            </div>
                                        </div>
                                    </template>
                                </template>
                                <template v-if="section.type === 'undocumented'">
                                    <div class="col" v-for="item in section.items" :key="'u-' + item.name">
                                        <div class="card h-100 lh-card-undocumented">
                                            <div class="card-body py-2 px-3 d-flex flex-column">
                                                <div class="d-flex align-items-center mb-1">
                                                    <strong class="lh-card-name">{{ item.name }}</strong>
                                                    <span class="badge bg-light text-dark ms-auto">{{ item.category }}</span>
                                                    <button class="lh-copy-btn ms-2" :class="{ copied: copyFeedback === item.name }"
                                                            title="Copy to clipboard"
                                                            @click="copyToClipboard(item.syntax, item.name)">
                                                        <i :class="copyFeedback === item.name ? 'fa-solid fa-check' : 'fa-regular fa-copy'"></i>
                                                    </button>
                                                </div>
                                                <div class="lh-card-footer">
                                                    <code class="lh-card-code">{{ item.syntax }}</code>
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </template>
                            </div>
                        </div>
                        <div v-if="noResults" class="text-muted text-center py-4">
                            No items match your search.
                        </div>
                    </div>
                </div>
            </div>
        `,
});

function init(): void {
    // Move the modal to <body> so it escapes the navbar stacking context.
    const modal = document.getElementById('liquidHelperModal');
    if (modal && modal.parentElement !== document.body) {
        document.body.appendChild(modal);
    }

    if (document.getElementById('liquid-helper-app')) {
        app.mount('#liquid-helper-app');
    }
}

if (document.getElementById('liquid-helper-app')) {
    init();
} else {
    document.addEventListener('DOMContentLoaded', init);
}
