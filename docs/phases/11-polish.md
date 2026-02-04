# Phase 11: Polish

## Goal
Final pass to improve CSS consistency, error handling, loading states, and clipboard fallback UX.

## Checklist
- [ ] CSS scoping — prefix all custom classes with `lh-`
- [ ] Admin theme consistency — match OC admin look and feel
- [ ] Error handling for API fetch failures
- [ ] Loading spinner while data loads
- [ ] Empty-state messages for each tab
- [ ] Clipboard fallback visual feedback
- [ ] Keyboard navigation support (arrow keys in list, Enter to select)
- [ ] Search input auto-focus when modal opens
- [ ] Accessibility: aria labels, screen reader text

## Depends On
- All previous phases

## CSS (`wwwroot/Styles/liquid-helper.css`)

```css
/* Liquid Helper — scoped styles */

/* Toolbar button */
#liquid-helper-btn {
    white-space: nowrap;
}

/* Modal adjustments */
#liquidHelperModal .modal-body {
    max-height: 60vh;
    overflow-y: auto;
}

/* Card items */
#liquidHelperModal .card {
    border: 1px solid var(--bs-border-color, #dee2e6);
    transition: border-color 0.15s;
}

#liquidHelperModal .card:hover {
    border-color: var(--bs-primary, #0d6efd);
}

/* Code blocks */
#liquidHelperModal code {
    background: var(--bs-gray-100, #f8f9fa);
    padding: 2px 6px;
    border-radius: 3px;
    font-size: 0.85em;
    word-break: break-all;
}

/* Search input */
#liquidHelperModal input[type="search"] {
    border-radius: 0.375rem;
}

/* Tab badges */
#liquidHelperModal .nav-link .badge {
    font-size: 0.7em;
    vertical-align: middle;
}

/* Copy feedback animation */
.lh-copy-btn.lh-copied {
    color: var(--bs-success, #198754) !important;
    border-color: var(--bs-success, #198754) !important;
}

/* Toast notification */
.lh-toast {
    position: fixed;
    bottom: 1rem;
    right: 1rem;
    z-index: 10000;
    background: var(--bs-dark, #212529);
    color: white;
    padding: 0.75rem 1.25rem;
    border-radius: 0.375rem;
    font-size: 0.875rem;
    box-shadow: 0 0.5rem 1rem rgba(0, 0, 0, 0.15);
    animation: lh-toast-in 0.3s ease;
}

.lh-toast.lh-toast-out {
    animation: lh-toast-out 0.3s ease forwards;
}

@keyframes lh-toast-in {
    from { opacity: 0; transform: translateY(1rem); }
    to { opacity: 1; transform: translateY(0); }
}

@keyframes lh-toast-out {
    from { opacity: 1; transform: translateY(0); }
    to { opacity: 0; transform: translateY(1rem); }
}

/* Empty state */
.lh-empty-state {
    padding: 2rem 1rem;
    text-align: center;
    color: var(--bs-secondary, #6c757d);
}

.lh-empty-state i {
    font-size: 2rem;
    margin-bottom: 0.5rem;
    display: block;
}

/* Loading skeleton */
.lh-skeleton {
    background: linear-gradient(
        90deg,
        var(--bs-gray-200, #e9ecef) 25%,
        var(--bs-gray-100, #f8f9fa) 50%,
        var(--bs-gray-200, #e9ecef) 75%
    );
    background-size: 200% 100%;
    animation: lh-shimmer 1.5s infinite;
    border-radius: 0.375rem;
    height: 1rem;
    margin-bottom: 0.5rem;
}

@keyframes lh-shimmer {
    0% { background-position: 200% 0; }
    100% { background-position: -200% 0; }
}
```

## Error Handling Improvements

Update the Vue app's `loadDictionary` function:

```javascript
async function loadDictionary() {
    loading.value = true;
    error.value = null;

    try {
        const el = document.getElementById('liquid-helper-app');
        const url = el?.dataset.dictionaryUrl;

        if (!url) {
            throw new Error(
                'Dictionary URL not configured. ' +
                'Ensure the module is properly installed.'
            );
        }

        const response = await fetch(url, {
            headers: getRequestHeaders(),
        });

        if (response.status === 401 || response.status === 403) {
            throw new Error(
                'Access denied. Please ensure you are logged in as an admin.'
            );
        }

        if (!response.ok) {
            throw new Error(
                `Server error (${response.status}). ` +
                'Please try again or check the server logs.'
            );
        }

        const data = await response.json();
        filters.value = data.filters || [];
        tags.value = data.tags || [];
        contentFields.value = data.contentFields || [];
    } catch (err) {
        if (err.name === 'TypeError' && err.message.includes('fetch')) {
            error.value = 'Network error. Please check your connection.';
        } else {
            error.value = err.message;
        }
    } finally {
        loading.value = false;
    }
}
```

## Keyboard Navigation

```javascript
// Add to Vue app setup()
function handleKeydown(event) {
    // Escape closes modal (Bootstrap handles this)
    // Ctrl+K or / focuses search
    if ((event.ctrlKey && event.key === 'k') || event.key === '/') {
        const searchInput = document.querySelector(
            '#liquidHelperModal input[type="search"]'
        );
        if (searchInput && document.activeElement !== searchInput) {
            event.preventDefault();
            searchInput.focus();
        }
    }
}

onMounted(() => {
    document.addEventListener('keydown', handleKeydown);
});
```

## Accessibility

Update template elements to include ARIA attributes:

```html
<input type="search"
       class="form-control"
       placeholder="Search filters, tags, fields..."
       v-model="searchQuery"
       aria-label="Search Liquid filters, tags, and content fields"
       role="searchbox" />

<ul class="nav nav-tabs mb-3" role="tablist">
    <li class="nav-item" role="presentation">
        <button class="nav-link" role="tab"
                :aria-selected="activeTab === 'filters'"
                ...>
```

## Toast Notification (Improved)

```javascript
function showToast(message) {
    // Remove existing toast
    document.querySelector('.lh-toast')?.remove();

    const toast = document.createElement('div');
    toast.className = 'lh-toast';
    toast.setAttribute('role', 'status');
    toast.setAttribute('aria-live', 'polite');
    toast.textContent = message;
    document.body.appendChild(toast);

    setTimeout(() => {
        toast.classList.add('lh-toast-out');
        setTimeout(() => toast.remove(), 300);
    }, 2000);
}
```

## Verification

1. Check all visual elements match OC admin theme
2. Test with browser dark mode — CSS variables should adapt
3. Disconnect network, open modal — error message appears with retry button
4. Empty search results — helpful empty-state message shown
5. Click Copy — toast notification appears and fades
6. Press `/` or Ctrl+K — search input focuses
7. Run accessibility audit (Lighthouse or axe) — no critical issues
8. Tab through all interactive elements — focus ring visible, logical order

## Dependencies on Other Phases
- None — this is the final phase
