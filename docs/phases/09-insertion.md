# Phase 9: Text Insertion

## Goal
Insert the selected Liquid expression at the cursor position in the previously focused editor (Monaco, textarea, or Trumbowyg). Falls back to clipboard if insertion fails.

## Checklist
- [ ] Monaco insertion via `editor.executeEdits()`
- [ ] Textarea insertion via `selectionStart`/`selectionEnd`
- [ ] Trumbowyg insertion via `document.execCommand('insertText')`
- [ ] Clipboard fallback for failed insertions
- [ ] Visual feedback: "Inserted!" or "Copied to clipboard"

## Depends On
- Phase 8 (Focus Tracking)

## Implementation

### Text Inserter Module

Add to `wwwroot/Scripts/liquid-helper.js`:

```javascript
const TextInserter = {
    /**
     * Insert text into the last focused editor.
     * Returns { success: bool, method: string }
     */
    insert(text) {
        const tracker = window.__liquidHelperFocusTracker;
        const editor = tracker?.getLastEditor();

        if (!editor) {
            return { success: false, method: 'none' };
        }

        switch (editor.type) {
            case 'monaco':
                return this.insertIntoMonaco(editor.instance, text);
            case 'textarea':
                return this.insertIntoTextarea(editor, text);
            case 'trumbowyg':
            case 'contenteditable':
                return this.insertIntoContentEditable(editor, text);
            default:
                return { success: false, method: 'unknown' };
        }
    },

    insertIntoMonaco(editorInstance, text) {
        try {
            const selection = editorInstance.getSelection();
            const op = {
                range: selection,
                text: text,
                forceMoveMarkers: true,
            };

            editorInstance.executeEdits('liquid-helper', [op]);
            editorInstance.focus();

            // Move cursor to end of inserted text
            const position = editorInstance.getPosition();
            editorInstance.setPosition(position);

            return { success: true, method: 'monaco' };
        } catch (err) {
            console.warn('Monaco insertion failed:', err);
            return { success: false, method: 'monaco' };
        }
    },

    insertIntoTextarea(editorInfo, text) {
        try {
            const el = editorInfo.element;
            const start = editorInfo.selectionStart;
            const end = editorInfo.selectionEnd;
            const before = el.value.substring(0, start);
            const after = el.value.substring(end);

            el.value = before + text + after;
            el.focus();

            // Position cursor after inserted text
            const newPos = start + text.length;
            el.selectionStart = newPos;
            el.selectionEnd = newPos;

            // Trigger input event so frameworks notice the change
            el.dispatchEvent(new Event('input', { bubbles: true }));
            el.dispatchEvent(new Event('change', { bubbles: true }));

            return { success: true, method: 'textarea' };
        } catch (err) {
            console.warn('Textarea insertion failed:', err);
            return { success: false, method: 'textarea' };
        }
    },

    insertIntoContentEditable(editorInfo, text) {
        try {
            const el = editorInfo.element;
            el.focus();

            // Restore the saved selection range
            if (editorInfo.range) {
                const selection = window.getSelection();
                selection.removeAllRanges();
                selection.addRange(editorInfo.range);
            }

            // Use execCommand for contenteditable
            // This integrates with the editor's undo stack
            const success = document.execCommand('insertText', false, text);

            if (!success) {
                // Fallback: insert via Range API
                const selection = window.getSelection();
                if (selection.rangeCount > 0) {
                    const range = selection.getRangeAt(0);
                    range.deleteContents();
                    const textNode = document.createTextNode(text);
                    range.insertNode(textNode);
                    // Move cursor after inserted text
                    range.setStartAfter(textNode);
                    range.setEndAfter(textNode);
                    selection.removeAllRanges();
                    selection.addRange(range);
                }
            }

            return { success: true, method: 'contenteditable' };
        } catch (err) {
            console.warn('ContentEditable insertion failed:', err);
            return { success: false, method: 'contenteditable' };
        }
    },
};

window.__liquidHelperTextInserter = TextInserter;
```

### Updated Vue App `insertExpression` Function

```javascript
function insertExpression(text) {
    // Close modal
    const modalEl = document.getElementById('liquidHelperModal');
    const modal = bootstrap.Modal.getInstance(modalEl);
    modal?.hide();

    // Wait for modal to close and focus to restore
    const onHidden = () => {
        modalEl.removeEventListener('hidden.bs.modal', onHidden);

        const inserter = window.__liquidHelperTextInserter;
        const result = inserter.insert(text);

        if (!result.success) {
            // Fallback: copy to clipboard
            copyToClipboard(text, '__inserted__');
            showToast('Copied to clipboard (no editor focused)');
        } else {
            showToast(`Inserted via ${result.method}`);
        }
    };

    modalEl.addEventListener('hidden.bs.modal', onHidden);
}

function showToast(message) {
    // Simple toast notification
    const toast = document.createElement('div');
    toast.className = 'position-fixed bottom-0 end-0 p-3';
    toast.style.zIndex = '9999';
    toast.innerHTML = `
        <div class="toast show" role="alert">
            <div class="toast-body">${message}</div>
        </div>
    `;
    document.body.appendChild(toast);
    setTimeout(() => toast.remove(), 2000);
}
```

## Insertion Flow

```
User clicks "Insert" in modal
         │
         ▼
    Close modal
         │
         ▼
    Modal fires 'hidden.bs.modal'
         │
         ▼
    FocusTracker.restoreFocus()
    (restores cursor in editor)
         │
         ▼
    TextInserter.insert(text)
         │
    ┌────┼────┬────────────┐
    ▼    ▼    ▼            ▼
  Monaco  TA  Trumbowyg  None
    │    │    │            │
    ▼    ▼    ▼            ▼
  exec  value  execCommand  clipboard
  Edits  manip              fallback
```

## Monaco-Specific Notes

- `executeEdits()` is the correct API — it integrates with Monaco's undo/redo stack
- The first argument `'liquid-helper'` is a source identifier for the edit
- `forceMoveMarkers: true` ensures the cursor moves past the inserted text
- If a selection exists, the inserted text replaces it (same as typing)

## Textarea-Specific Notes

- Dispatching `input` and `change` events is important — OC uses data binding in some forms, and without these events, changes may not be detected
- `selectionStart`/`selectionEnd` are saved at modal-open time by the focus tracker

## Trumbowyg-Specific Notes

- Trumbowyg uses a contenteditable `<div>` — standard browser selection APIs apply
- `document.execCommand('insertText')` is deprecated but still works in all browsers and integrates with the browser's undo stack
- The Range API fallback handles cases where `execCommand` fails

## Verification

1. Open a page with a Liquid template editor (Monaco)
2. Position cursor in the middle of some text
3. Click "Liquid" button, select an expression, click "Insert"
4. Confirm: text is inserted at the cursor position in Monaco
5. Press Ctrl+Z — insertion should undo cleanly
6. Repeat steps 2-5 with a textarea
7. Repeat with a Trumbowyg editor
8. Open the modal when no editor is focused — click Insert
9. Confirm: clipboard fallback message appears

## Dependencies on Other Phases
- None — this completes the insertion feature
