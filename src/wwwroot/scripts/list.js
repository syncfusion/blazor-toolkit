const INTERACTIVE_TEMPLATE_TARGET = 'a[href],button,input,select,textarea,label,summary,audio[controls],video[controls],[role="button"],[role="link"],[role="checkbox"],[role="radio"],[role="switch"],[tabindex],[contenteditable="true"]';
const SPACE_SCROLL_ROOTS = new WeakSet();
const TOUCH_DRAG_REGISTRATIONS = new Map();
const TOUCH_DRAG_LONG_PRESS_MS = 350;
const TOUCH_DRAG_MOVEMENT_PX = 8;
let activeTouchDrag = null;

export function watchTouchDrag(rootId, dotNetRef) {
    const root = document.getElementById(rootId);
    if (!root) {
        return;
    }

    const existing = TOUCH_DRAG_REGISTRATIONS.get(rootId);
    if (existing) {
        existing.dotNetRef = dotNetRef;
        return;
    }

    TOUCH_DRAG_REGISTRATIONS.set(rootId, { root, dotNetRef });
    if (TOUCH_DRAG_REGISTRATIONS.size === 1) {
        document.addEventListener('touchstart', onTouchStart, { capture: true, passive: true });
        document.addEventListener('touchend', onTouchEnd, true);
        document.addEventListener('touchcancel', onTouchCancel, true);
    }
}

export function unwatchTouchDrag(rootId) {
    const registration = TOUCH_DRAG_REGISTRATIONS.get(rootId);
    if (!registration) {
        return;
    }

    if (activeTouchDrag?.root === registration.root) {
        void cancelTouchDrag(activeTouchDrag);
    }
    TOUCH_DRAG_REGISTRATIONS.delete(rootId);
    if (TOUCH_DRAG_REGISTRATIONS.size === 0) {
        document.removeEventListener('touchstart', onTouchStart, true);
        document.removeEventListener('touchend', onTouchEnd, true);
        document.removeEventListener('touchcancel', onTouchCancel, true);
    }
}

function onTouchStart(event) {
    if (activeTouchDrag) {
        void cancelTouchDrag(activeTouchDrag);
        return;
    }
    if (event.touches.length !== 1) {
        return;
    }

    const touch = event.touches[0];
    const row = document.elementFromPoint(touch.clientX, touch.clientY)?.closest('[data-testid="list-item"]');
    const root = row?.closest('[data-testid="list-root"]');
    const registration = root && TOUCH_DRAG_REGISTRATIONS.get(root.id);
    const key = row?.getAttribute('data-key');
    if (!registration || !key || root.getAttribute('aria-disabled') === 'true'
        || row.getAttribute('aria-disabled') === 'true') {
        return;
    }

    const drag = activeTouchDrag = { root, dotNetRef: registration.dotNetRef, row, key, id: touch.identifier, x: touch.clientX, y: touch.clientY };
    drag.timer = window.setTimeout(() => {
        if (activeTouchDrag === drag) {
            document.removeEventListener('touchmove', onTouchMovePending, true);
            drag.armed = true;
            document.addEventListener('touchmove', onTouchMove, { capture: true, passive: false });
        }
    }, TOUCH_DRAG_LONG_PRESS_MS);
    document.addEventListener('touchmove', onTouchMovePending, { capture: true, passive: true });
}

function onTouchMovePending(event) {
    const drag = activeTouchDrag;
    if (!drag || drag.armed || event.touches.length !== 1 || event.touches[0].identifier !== drag.id) {
        return;
    }

    const touch = event.touches[0];
    if (Math.hypot(touch.clientX - drag.x, touch.clientY - drag.y) >= TOUCH_DRAG_MOVEMENT_PX) {
        clearTouchDrag(drag);
    }
}

function onTouchMove(event) {
    const drag = activeTouchDrag;
    if (!drag || event.touches.length !== 1 || event.touches[0].identifier !== drag.id) {
        return;
    }

    const touch = event.touches[0];
    const dx = touch.clientX - drag.x;
    const dy = touch.clientY - drag.y;
    if (Math.hypot(dx, dy) < TOUCH_DRAG_MOVEMENT_PX) {
        return;
    }

    if (!event.cancelable) {
        void cancelTouchDrag(drag);
        return;
    }

    event.preventDefault();
    drag.pointerX = touch.clientX;
    drag.pointerY = touch.clientY;
    if (!drag.startPromise) {
        drag.startPromise = drag.dotNetRef.invokeMethodAsync('OnTouchDragStartAsync', drag.key, drag.x, drag.y)
            .then(started => {
                if (activeTouchDrag !== drag) {
                    return;
                }
                drag.started = started;
                if (started) {
                    startClientFeedback(drag);
                    updateTouchDropTarget(drag);
                }
                else {
                    clearTouchDrag(drag);
                }
            }).catch(error => {
                console.error('SfList touch drag start failed.', error);
                clearTouchDrag(drag);
            });
        return;
    }
    if (drag.started) {
        updateTouchDropTarget(drag);
    }
}

function updateTouchDropTarget(drag) {
    if (activeTouchDrag !== drag) {
        return;
    }
    const hit = document.elementFromPoint(drag.pointerX, drag.pointerY);
    const row = hit?.closest('[data-testid="list-item"]');
    const empty = !row && hit?.closest('[data-testid="list-empty"]');
    const targetRoot = (row || empty)?.closest('[data-testid="list-root"]');
    const target = targetRoot && TOUCH_DRAG_REGISTRATIONS.get(targetRoot.id);
    const valid = target && targetRoot.getAttribute('aria-disabled') !== 'true'
        && (!row || row.getAttribute('aria-disabled') !== 'true');

    drag.targetRef = valid ? target.dotNetRef : null;
    drag.targetKey = valid && row ? row.getAttribute('data-key') : null;
    const targetRow = valid && row && !(targetRoot === drag.root && drag.targetKey === drag.key) ? row : null;
    updateClientFeedback(drag, targetRow, valid && empty ? empty : null, drag.pointerX, drag.pointerY);
}

async function onTouchEnd(event) {
    const drag = activeTouchDrag;
    if (!drag) {
        return;
    }
    if (drag.startPromise) {
        await drag.startPromise;
    }
    if (activeTouchDrag === drag && drag.started) {
        clearClientFeedback(drag);
        const touch = event.changedTouches[0];
        const endRef = drag.targetRef || drag.dotNetRef;
        endRef.invokeMethodAsync(
            'OnTouchDragEndAsync',
            drag.targetRef ? drag.targetKey : null,
            touch?.clientX ?? drag.x,
            touch?.clientY ?? drag.y).catch(error => console.error('SfList touch drag end failed.', error));
    }
    clearTouchDrag(drag);
}

function onTouchCancel() {
    const drag = activeTouchDrag;
    if (!drag) {
        return;
    }
    cancelTouchDrag(drag);
}

function startClientFeedback(drag) {
    drag.row.classList.add('e-list-item-dragging');
    drag.preview = drag.root.querySelector('[data-testid="list-drag-preview"]');
    positionPreview(drag.preview, drag.x, drag.y);
}

function updateClientFeedback(drag, row, empty, x, y) {
    drag.lastTargetRow?.classList.remove('e-list-item-drop-target');
    drag.lastEmptyTarget?.classList.remove('e-list-empty-drop-target');
    drag.lastTargetRow = row;
    drag.lastEmptyTarget = empty;
    row?.classList.add('e-list-item-drop-target');
    empty?.classList.add('e-list-empty-drop-target');
    positionPreview(drag.preview, x, y);
}

function positionPreview(preview, x, y) {
    if (preview) {
        preview.style.left = `${x + 12}px`;
        preview.style.top = `${y + 12}px`;
    }
}

function clearClientFeedback(drag) {
    drag.row.classList.remove('e-list-item-dragging');
    drag.lastTargetRow?.classList.remove('e-list-item-drop-target');
    drag.lastEmptyTarget?.classList.remove('e-list-empty-drop-target');
}

function clearTouchDrag(drag) {
    if (drag.timer !== undefined) {
        window.clearTimeout(drag.timer);
    }
    document.removeEventListener('touchmove', onTouchMovePending, true);
    document.removeEventListener('touchmove', onTouchMove, true);
    if (activeTouchDrag === drag) {
        activeTouchDrag = null;
    }
}

async function cancelTouchDrag(drag) {
    if (drag.startPromise) {
        await drag.startPromise;
    }
    if (activeTouchDrag !== drag) {
        return;
    }
    if (drag.started) {
        clearClientFeedback(drag);
        drag.dotNetRef.invokeMethodAsync('OnTouchDragEndAsync', null, drag.x, drag.y)
            .catch(error => console.error('SfList touch drag cancellation failed.', error));
    }
    clearTouchDrag(drag);
}

export function preventSpaceScroll(rootId) {
    const root = document.getElementById(rootId);
    if (!root || SPACE_SCROLL_ROOTS.has(root)) {
        return;
    }

    root.addEventListener('keydown', event => {
        if (event.key !== ' ' || root.getAttribute('aria-disabled') === 'true') {
            return;
        }

        const row = event.target.closest && event.target.closest('.e-list-item');
        if (row === event.target && root.contains(row) && row.getAttribute('aria-disabled') !== 'true') {
            const checkbox = row.querySelector('.e-list-checkbox');
            if (checkbox && !checkbox.disabled) {
                event.preventDefault();
            }
        }
    }, true);
    SPACE_SCROLL_ROOTS.add(root);
}

export function focus(rootId, key) {
    const root = document.getElementById(rootId);
    if (!root) {
        return;
    }

    const item = key ? root.querySelector('[data-key="' + cssEscape(key) + '"]') : null;
    const target = item || root;
    if (typeof target.focus === 'function') {
        target.focus();
    }
}

export function scrollIntoView(rootId, key) {
    const root = document.getElementById(rootId);
    if (!root || !key) {
        return;
    }

    const item = root.querySelector('[data-key="' + cssEscape(key) + '"]');
    if (item && typeof item.scrollIntoView === 'function') {
        item.scrollIntoView({ block: 'nearest' });
    }
}

export function watchDragEnd(dotNetRef) {
    const end = () => {
        document.removeEventListener('pointerup', end);
        document.removeEventListener('pointercancel', end);
        dotNetRef.invokeMethodAsync('OnDocumentPointerUp').catch(() => { });
    };
    document.addEventListener('pointerup', end);
    document.addEventListener('pointercancel', end);
}

export function isRtl(rootId) {
    const root = document.getElementById(rootId);
    return !!root && window.getComputedStyle(root).direction === 'rtl';
}

export function isInteractiveTemplateClick(rootId, key, clientX, clientY, detail) {
    const root = document.getElementById(rootId);
    const row = root && root.querySelector('[data-key="' + cssEscape(key) + '"]');
    const target = detail === 0 ? document.activeElement : document.elementFromPoint(clientX, clientY);
    if (!row || !target || !row.contains(target)) {
        return false;
    }

    const template = target.closest('.e-list-template');
    if (!template || !row.contains(template)) {
        return false;
    }

    const interactive = target.closest(INTERACTIVE_TEMPLATE_TARGET);
    return !!interactive && template.contains(interactive);
}

function cssEscape(value) {
    if (window.CSS && typeof window.CSS.escape === 'function') {
        return window.CSS.escape(value);
    }

    return String(value).replace(/["\\]/g, '\\$&');
}
