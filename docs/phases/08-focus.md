# Phase 8: Focus Tracking

## Goal
Track which editor element had focus before the modal opened, so we can insert text back into it when the user selects an expression.

## Checklist
- [ ] Capture `document.activeElement` before modal opens
- [ ] Detect editor type: Monaco, textarea, Trumbowyg, or none
- [ ] Store editor reference and cursor position
- [ ] Restore focus after modal closes

## Depends On
- Phase 7 (Vue App)

## Implementation

Add focus tracking to `wwwroot/Scripts/liquid-helper.js`. This is added as a module-level concern, not inside the Vue app — it needs to capture focus *before* the modal steals it.

### Focus Tracker Module

```javascript
// Add this BEFORE the Vue app creation in liquid-helper.js

const FocusTracker = {
    // Last focused element info
    lastEditor: null,  // { type, element, cursorPosition }

    init() {
        const modal = document.getElementById('liquidHelperModal');
        if (!modal) return;

        // Capture focus BEFORE modal opens (show.bs.modal fires first)
        modal.addEventListener('show.bs.modal', () => {
            this.captureActiveEditor();
        });

        // Restore focus when modal closes
        modal.addEventListener('hidden.bs.modal', () => {
            this.restoreFocus();
        });
    },

    captureActiveEditor() {
        const active = document.activeElement;

        // 1. Check for Monaco editor
        const monacoEditor = this.findMonacoEditor(active);
        if (monacoEditor) {
            this.lastEditor = {
                type: 'monaco',
                instance: monacoEditor,
                // Monaco stores its own cursor position
            };
            return;
        }

        // 2. Check for textarea
        if (active && active.tagName === 'TEXTAREA') {
            this.lastEditor = {
                type: 'textarea',
                element: active,
                selectionStart: active.selectionStart,
                selectionEnd: active.selectionEnd,
            };
            return;
        }

        // 3. Check for Trumbowyg
        const trumbowyg = this.findTrumbowygEditor(active);
        if (trumbowyg) {
            this.lastEditor = {
                type: 'trumbowyg',
                element: trumbowyg,
                // Save selection range
                range: this.getSelectionRange(),
            };
            return;
        }

        // 4. Check for any contenteditable
        if (active && active.isContentEditable) {
            this.lastEditor = {
                type: 'contenteditable',
                element: active,
                range: this.getSelectionRange(),
            };
            return;
        }

        // 5. No recognizable editor
        this.lastEditor = null;
    },

    findMonacoEditor(activeElement) {
        // Monaco editors are identified by the .monaco-editor container
        // The global `monaco` object provides access to editor instances
        if (typeof monaco === 'undefined' || !monaco.editor) {
            return null;
        }

        // Find the Monaco editor that contains the active element
        const editors = monaco.editor.getEditors();
        for (const editor of editors) {
            const container = editor.getDomNode();
            if (container && container.contains(activeElement)) {
                return editor;
            }
        }

        // Fallback: if only one Monaco editor exists, use it
        if (editors.length === 1) {
            return editors[0];
        }

        return null;
    },

    findTrumbowygEditor(activeElement) {
        // Trumbowyg creates a contenteditable div with class
        // .trumbowyg-editor inside a .trumbowyg-box container
        if (!activeElement) return null;

        // Check if active element is inside a Trumbowyg editor
        const trumbowygEditor = activeElement.closest('.trumbowyg-editor');
        if (trumbowygEditor) {
            return trumbowygEditor;
        }

        // Check if active element IS a Trumbowyg editor
        if (activeElement.classList?.contains('trumbowyg-editor')) {
            return activeElement;
        }

        return null;
    },

    getSelectionRange() {
        const selection = window.getSelection();
        if (selection && selection.rangeCount > 0) {
            return selection.getRangeAt(0).cloneRange();
        }
        return null;
    },

    restoreFocus() {
        if (!this.lastEditor) return;

        switch (this.lastEditor.type) {
            case 'monaco':
                this.lastEditor.instance.focus();
                break;

            case 'textarea':
                this.lastEditor.element.focus();
                // Restore cursor position
                this.lastEditor.element.selectionStart =
                    this.lastEditor.selectionStart;
                this.lastEditor.element.selectionEnd =
                    this.lastEditor.selectionEnd;
                break;

            case 'trumbowyg':
            case 'contenteditable':
                this.lastEditor.element.focus();
                // Restore selection range
                if (this.lastEditor.range) {
                    const selection = window.getSelection();
                    selection.removeAllRanges();
                    selection.addRange(this.lastEditor.range);
                }
                break;
        }
    },

    getLastEditor() {
        return this.lastEditor;
    },
};

// Initialize focus tracking
FocusTracker.init();

// Make available to the Vue app
window.__liquidHelperFocusTracker = FocusTracker;
```

### Integration with Vue App

In the Vue app's `insertExpression` function, update to use the focus tracker:

```javascript
function insertExpression(text) {
    const tracker = window.__liquidHelperFocusTracker;
    const editor = tracker?.getLastEditor();

    if (!editor) {
        // No editor was focused — clipboard only
        copyToClipboard(text, '__inserted__');
        return;
    }

    // Close modal first, then insert
    const modal = bootstrap.Modal.getInstance(
        document.getElementById('liquidHelperModal')
    );
    modal?.hide();

    // Small delay to let focus restore
    setTimeout(() => {
        // Phase 9 provides the actual insertion logic
        // For now, clipboard fallback
        copyToClipboard(text, '__inserted__');
    }, 100);
}
```

## Editor Detection Summary

| Editor | Detection Method | State to Save |
|---|---|---|
| Monaco | `monaco.editor.getEditors()` + `container.contains(active)` | Editor instance (has its own cursor tracking) |
| Textarea | `active.tagName === 'TEXTAREA'` | `selectionStart`, `selectionEnd` |
| Trumbowyg | `active.closest('.trumbowyg-editor')` | `window.getSelection().getRangeAt(0)` |
| ContentEditable | `active.isContentEditable` | `window.getSelection().getRangeAt(0)` |

## Edge Cases

1. **Multiple Monaco editors**: If the user had focus in one of several Monaco editors, we find the one containing the active element. If none match (e.g., focus was in a toolbar), we fall back to the first editor.

2. **No editor focused**: If the user clicked the navbar button without being in an editor, `lastEditor` is null. The app shows only "Copy" functionality — no "Insert" button.

3. **Modal-in-modal**: Not an issue since Bootstrap prevents nested modals by default.

## Verification

1. Open an admin page with a Liquid template editor (Monaco)
2. Click inside the editor, type some text, position cursor
3. Click the "Liquid" toolbar button
4. Modal opens — close it without selecting anything
5. Confirm: cursor is back in the editor at the same position
6. Repeat with a textarea field and a Trumbowyg editor

## Dependencies on Other Phases
- **Blocks**: Phase 9 (uses focus tracker data for insertion)
