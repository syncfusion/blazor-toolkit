const INTERACTIVE_TEMPLATE_TARGET = 'a[href],button,input,select,textarea,label,summary,audio[controls],video[controls],[role="button"],[role="link"],[role="checkbox"],[role="radio"],[role="switch"],[tabindex],[contenteditable="true"]';
const SPACE_SCROLL_ROOTS = new WeakSet();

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
