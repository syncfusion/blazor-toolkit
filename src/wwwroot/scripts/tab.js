// SfTab interop: one listener set and one ResizeObserver per component instance.
// Never called during prerender; every resource is released by dispose().
const states = new WeakMap();

const NAV_KEYS = ['ArrowLeft', 'ArrowRight', 'Home', 'End'];
const VERTICAL_NAV_KEYS = ['ArrowUp', 'ArrowDown', 'Home', 'End'];
const MENU_KEYS = ['ArrowUp', 'ArrowDown', 'Home', 'End'];

// Left and Right orientations render a vertical tablist: headers stack, measure and scroll on the
// block axis, and only ArrowUp/ArrowDown move between tabs (WAI-ARIA vertical tablist).
function isVertical(root) {
    return root.classList.contains('e-tab-vertical');
}

function navKeys(root) {
    return isVertical(root) ? VERTICAL_NAV_KEYS : NAV_KEYS;
}
// Moves the roving tab stop at once, in the browser, so that a key pressed right after an arrow
// key (Enter, Space) reaches the newly focused tab even before the .NET render arrives, and
// screen readers follow focus without a round trip. .NET applies the same move when it handles
// the key; its focus call then lands on the tab that already has focus.
function moveRovingFocus(root, from, event) {
    if (event.altKey || event.ctrlKey || event.metaKey || event.key === 'F10') {
        return;
    }
    const list = root.querySelector(':scope > .e-tab-header > .e-tab-strip > [role="tablist"]');
    if (!list) {
        return;
    }
    const tabs = Array.from(list.querySelectorAll(':scope > .e-tab-item-wrap > [role="tab"]'))
        .filter((tab) => tab.getAttribute('aria-disabled') !== 'true' && !tab.parentElement.classList.contains('e-tab-overflowed'));
    if (tabs.length === 0) {
        return;
    }
    const rtl = getComputedStyle(root).direction === 'rtl';
    const position = tabs.indexOf(from);
    let target;
    if (event.key === 'Home') {
        target = tabs[0];
    } else if (event.key === 'End') {
        target = tabs[tabs.length - 1];
    } else {
        const step = isVertical(root)
            ? (event.key === 'ArrowDown' ? 1 : -1)
            : ((event.key === 'ArrowRight') !== rtl ? 1 : -1);
        target = position < 0 ? tabs[0] : tabs[(((position + step) % tabs.length) + tabs.length) % tabs.length];
    }
    if (target === from) {
        return;
    }
    for (const tab of list.querySelectorAll(':scope > .e-tab-item-wrap > [role="tab"]')) {
        tab.setAttribute('tabindex', tab === target ? '0' : '-1');
    }
    target.focus();
}

function clearFocusGroup(state) {
    if (state.focusedGroup) {
        state.focusedGroup.classList.remove('e-tab-focus-group');
        state.focusedGroup.style.removeProperty('--e-tab-focus-group-end');
        state.focusedGroup = null;
    }
}

function syncFocusGroup(state, target) {
    clearFocusGroup(state);
    if (!(target instanceof Element) || !target.matches(':focus-visible')) {
        return;
    }
    if (target.closest('.e-tab-action-wrap')) {
        return;
    }
    const root = state.root;
    const itemWrap = target.closest('.e-tab-item-wrap');
    if (!itemWrap) {
        return;
    }
    const associatedAction = Array.from(root.querySelectorAll('.e-tab-action-wrap'))
        .find((wrap) => wrap.dataset.key === itemWrap.dataset.key);
    const itemBounds = itemWrap.getBoundingClientRect();
    const actionBounds = associatedAction?.getBoundingClientRect();
    const rtl = getComputedStyle(root).direction === 'rtl';
    const actionEnd = actionBounds
        ? Math.max(0, rtl ? itemBounds.left - actionBounds.left : actionBounds.right - itemBounds.right)
        : 0;
    itemWrap.classList.add('e-tab-focus-group');
    itemWrap.style.setProperty('--e-tab-focus-group-end', `${actionEnd}px`);
    state.focusedGroup = itemWrap;
}

const RIPPLE_MS = 600;

// Adds a short color wash at the pointer. Skipped for disabled tabs and under reduced motion.
function playRipple(tab, clientX, clientY) {
    if (tab.getAttribute('aria-disabled') === 'true'
        || (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches)) {
        return;
    }
    const bounds = tab.getBoundingClientRect();
    const wash = document.createElement('span');
    wash.className = 'e-tab-ripple';
    wash.setAttribute('aria-hidden', 'true');
    // Copy the CSS isolation scope (b-xxxx) so the tab's isolated stylesheet styles the wash.
    for (const attribute of tab.attributes) {
        if (attribute.name.startsWith('b-')) {
            wash.setAttribute(attribute.name, '');
        }
    }
    wash.style.left = (clientX - bounds.left) + 'px';
    wash.style.top = (clientY - bounds.top) + 'px';
    tab.appendChild(wash);
    window.setTimeout(() => wash.remove(), RIPPLE_MS);
}

const INTERACTIVE = 'a[href],button,input,select,textarea,summary,[contenteditable=""],[contenteditable="true"],[role="tab"],[role="slider"],[role="scrollbar"]';

const FOCUSABLE = 'a[href],area[href],button:not([disabled]),input:not([disabled]):not([type="hidden"]),select:not([disabled]),textarea:not([disabled]),iframe,summary,[contenteditable=""],[contenteditable="true"],[tabindex]:not([tabindex="-1"])';

// The active panel is a tab stop only when it has no focusable content (Spec.md §7, TBS-FOC-030).
function syncActivePanel(state) {
    const panel = state.content.querySelector(':scope > [role="tabpanel"]:not([hidden])');
    if (!panel) {
        return;
    }
    // Write only on change: the MutationObserver also watches tabindex.
    const hasFocusable = panel.querySelector(FOCUSABLE) !== null;
    if (hasFocusable && panel.hasAttribute('tabindex')) {
        panel.removeAttribute('tabindex');
    } else if (!hasFocusable && panel.getAttribute('tabindex') !== '0') {
        panel.setAttribute('tabindex', '0');
    }
}

function isRtl(root) {
    const owner = root.parentElement ? root.parentElement.closest('[dir]') : null;
    const own = root.getAttribute('dir');
    return (own || (owner ? owner.getAttribute('dir') : '')).toLowerCase() === 'rtl';
}

function observeDirection(state) {
    const ancestor = state.root.parentElement ? state.root.parentElement.closest('[dir]') : null;
    if (state.directionAncestor === ancestor) {
        return;
    }
    state.directionObserver.disconnect();
    state.directionObserver.observe(state.root, { attributes: true, attributeFilter: ['dir'] });
    if (ancestor) {
        state.directionObserver.observe(ancestor, { attributes: true, attributeFilter: ['dir'] });
    }
    state.directionAncestor = ancestor;
}

function measureNow(state) {
    const { root, header, dotnet } = state;
    const list = root.querySelector(':scope > .e-tab-header > .e-tab-strip');
    if (!list) {
        return;
    }
    // A tab's footprint is its trigger plus its close/pin buttons, which live in a sibling group.
    // Horizontal strips add the widths; a vertical strip keeps a tab and its actions on one row,
    // so its footprint is the taller of the two.
    const vertical = isVertical(root);
    const extent = (element) => {
        const bounds = element.getBoundingClientRect();
        return vertical ? bounds.height : bounds.width;
    };
    const actionSizes = new Map();
    const actions = list.querySelector(':scope > .e-tab-actions');
    if (actions) {
        for (const wrap of actions.children) {
            actionSizes.set(wrap.dataset.key, extent(wrap));
        }
    }
    const tablist = list.querySelector(':scope > .e-tab-list');
    const wraps = tablist ? Array.from(tablist.children).filter((child) => child.classList.contains('e-tab-item-wrap')) : [];
    const sizes = wraps.map((wrap) => vertical
        ? Math.max(extent(wrap), actionSizes.get(wrap.dataset.key) || 0)
        : extent(wrap) + (actionSizes.get(wrap.dataset.key) || 0));
    const trigger = header.querySelector(':scope > .e-tab-overflow');
    const triggerSize = trigger ? extent(trigger) : 48;
    const inlineSize = vertical ? header.clientHeight : header.clientWidth;
    dotnet.invokeMethodAsync('OnMeasured', inlineSize, triggerSize, sizes, isRtl(root));
    reportScroll(state);
}

function reportScroll(state) {
    const list = state.root.querySelector(':scope > .e-tab-header > .e-tab-strip');
    if (!list) {
        return;
    }
    const vertical = isVertical(state.root);
    const max = vertical ? list.scrollHeight - list.clientHeight : list.scrollWidth - list.clientWidth;
    const offset = Math.abs(vertical ? list.scrollTop : list.scrollLeft);
    const canStart = offset > 1;
    const canEnd = max - offset > 1;
    if (canStart !== state.canStart || canEnd !== state.canEnd) {
        state.canStart = canStart;
        state.canEnd = canEnd;
        state.dotnet.invokeMethodAsync('OnScrollState', canStart, canEnd);
    }
}

function schedule(state, work) {
    if (state.frame) {
        return;
    }
    state.frame = requestAnimationFrame(() => {
        state.frame = 0;
        if (states.has(state.root)) {
            work(state);
        }
    });
}

function hasHorizontalScroller(target, boundary) {
    for (let node = target; node && node !== boundary; node = node.parentElement) {
        const style = getComputedStyle(node);
        if ((style.overflowX === 'auto' || style.overflowX === 'scroll') && node.scrollWidth > node.clientWidth) {
            return true;
        }
    }
    return false;
}

const MENU_GAP = 4;
const MENU_MARGIN = 8;
const MENU_MIN_HEIGHT = 88;

// Places an open overflow or actions menu with position: fixed beside its anchor, so no ancestor
// with overflow can clip it or grow a scrollbar for it. It opens below the anchor, or above when
// there is more room there, and stays inside the viewport. Runs from the MutationObserver, which
// fires before paint, so the menu never shows at its fallback position.
function placeMenu(state) {
    const { root, header } = state;
    // The "More tabs" menu is placed by SfPopup; only the actions menu is placed here.
    const menu = header.querySelector(':scope > .e-tab-actions-menu > .e-tab-overflow-menu');
    if (!menu) {
        trackViewport(state, false);
        return;
    }
    const host = menu.parentElement;
    const anchorId = host.getAttribute('data-anchor');
    const anchor = anchorId ? root.ownerDocument.getElementById(anchorId) : host;
    if (!anchor) {
        return;
    }
    const rtl = isRtl(root);
    const style = menu.style;
    style.position = 'fixed';
    style.inset = 'auto';
    style.left = '0px';
    style.top = '0px';
    style.maxBlockSize = '';
    // A transformed ancestor makes fixed relative to itself: measure that offset and remove it.
    const origin = menu.getBoundingClientRect();
    const box = anchor.getBoundingClientRect();
    const viewWidth = root.ownerDocument.documentElement.clientWidth;
    const viewHeight = window.innerHeight;
    const below = viewHeight - box.bottom - MENU_GAP - MENU_MARGIN;
    const above = box.top - MENU_GAP - MENU_MARGIN;
    const natural = menu.offsetHeight;
    const downward = natural <= below || below >= above;
    const room = Math.max(downward ? below : above, MENU_MIN_HEIGHT);
    const height = Math.min(natural, room);
    if (natural > room) {
        style.maxBlockSize = `${room}px`;
    }
    const width = menu.offsetWidth;
    // The overflow menu lines up with the trigger's end edge; the actions menu with the tab's start edge.
    const alignEnd = !anchorId;
    let left = alignEnd !== rtl ? box.right - width : box.left;
    left = Math.min(Math.max(left, MENU_MARGIN), Math.max(MENU_MARGIN, viewWidth - MENU_MARGIN - width));
    const top = downward ? box.bottom + MENU_GAP : box.top - MENU_GAP - height;
    style.left = `${left - origin.left}px`;
    style.top = `${top - origin.top}px`;
    menu.setAttribute('data-placement', downward ? 'below' : 'above');
    trackViewport(state, true);
}

// While a menu is open, page scrolling and resizing move its anchor: follow it.
function trackViewport(state, on) {
    if (on === !!state.viewportTracked) {
        return;
    }
    state.viewportTracked = on;
    if (on) {
        window.addEventListener('scroll', state.onViewportChange, { capture: true, passive: true });
        window.addEventListener('resize', state.onViewportChange, { passive: true });
    } else {
        window.removeEventListener('scroll', state.onViewportChange, { capture: true });
        window.removeEventListener('resize', state.onViewportChange);
        if (state.menuFrame) {
            cancelAnimationFrame(state.menuFrame);
            state.menuFrame = 0;
        }
    }
}

export function init(root, header, content, dotnet) {
    if (!root || states.has(root)) {
        return;
    }
    const state = { root, header, content, dotnet, frame: 0, canStart: undefined, canEnd: undefined, swipe: null };

    state.onKeyDown = (event) => {
        const target = event.target;
        if (!(target instanceof Element)) {
            return;
        }
        // Only keys aimed at this instance's own tabs or menu: a nested SfTab handles its own keys.
        if (target.closest('.e-tab') !== root) {
            return;
        }
        const actionWrap = target.closest('.e-tab-action-wrap');
        if (actionWrap && navKeys(root).includes(event.key) && !event.altKey && !event.ctrlKey && !event.metaKey) {
            const list = root.querySelector(':scope > .e-tab-header > .e-tab-strip > [role="tablist"]');
            const owner = list && Array.from(list.children)
                .find((wrap) => wrap.dataset.key === actionWrap.dataset.key)
                ?.querySelector('[role="tab"]');
            if (owner) {
                event.preventDefault();
                moveRovingFocus(root, owner, event);
            }
            return;
        }
        // Headers precede all action groups in the DOM, so enter the focused tab's actions explicitly.
        if (target.getAttribute('role') === 'tab'
            && event.key === 'Tab'
            && !event.shiftKey
            && !event.altKey
            && !event.ctrlKey
            && !event.metaKey) {
            const item = target.closest('.e-tab-item-wrap');
            const actions = root.querySelector(':scope > .e-tab-header > .e-tab-strip > .e-tab-actions');
            const actionWrap = actions && item
                ? Array.from(actions.children).find((wrap) => wrap.dataset.key === item.dataset.key)
                : null;
            const action = actionWrap?.querySelector('button:not([disabled])');
            if (action) {
                event.preventDefault();
                action.focus();
            }
        } else if (target.getAttribute('role') === 'tab' && (navKeys(root).includes(event.key) || (event.shiftKey && event.key === 'F10'))) {
            event.preventDefault();
            moveRovingFocus(root, target, event);
        } else if (target.getAttribute('role') === 'menuitem' && MENU_KEYS.includes(event.key)) {
            event.preventDefault();
        }
    };
    state.onFocusIn = (event) => {
        syncFocusGroup(state, event.target);
    };
    state.onFocusOut = (event) => {
        if (!root.contains(event.relatedTarget)) {
            clearFocusGroup(state);
        }
    };
    state.onScroll = () => schedule(state, reportScroll);
    state.onViewportChange = (event) => {
        // Scrolling inside the menu itself does not move it.
        if (state.menuFrame || (event && event.target instanceof Element && event.target.closest('.e-tab-overflow-menu'))) {
            return;
        }
        state.menuFrame = requestAnimationFrame(() => {
            state.menuFrame = 0;
            if (states.has(root)) {
                placeMenu(state);
            }
        });
    };
    state.onPointerDown = (event) => {
        if (event.pointerType === 'mouse' || !(event.target instanceof Element)) {
            state.swipe = null;
            return;
        }
        const target = event.target;
        if (target.closest('.e-tab') !== root || target.closest(INTERACTIVE) || hasHorizontalScroller(target, content)) {
            state.swipe = null;
            return;
        }
        state.swipe = { x: event.clientX, y: event.clientY, id: event.pointerId };
    };
    state.onPointerUp = (event) => {
        const swipe = state.swipe;
        state.swipe = null;
        if (!swipe || swipe.id !== event.pointerId) {
            return;
        }
        dotnet.invokeMethodAsync('OnSwipe', event.clientX - swipe.x, event.clientY - swipe.y);
    };
    state.onPointerCancel = () => {
        state.swipe = null;
    };

    // Fluent ripple on a pointer press of an enabled tab of this instance. The same wash as the
    // Toolbar (playRipple in toolbar.js), done here so it needs no .NET round trip.
    state.onHeaderPointerDown = (event) => {
        const tab = event.target instanceof Element ? event.target.closest('[role="tab"]') : null;
        if (tab && tab.closest('.e-tab') === root) {
            playRipple(tab, event.clientX, event.clientY);
        }
    };
    header.addEventListener('keydown', state.onKeyDown);
    header.addEventListener('pointerdown', state.onHeaderPointerDown, { passive: true });
    root.addEventListener('focusin', state.onFocusIn);
    root.addEventListener('focusout', state.onFocusOut);
    content.addEventListener('pointerdown', state.onPointerDown, { passive: true });
    content.addEventListener('pointerup', state.onPointerUp, { passive: true });
    content.addEventListener('pointercancel', state.onPointerCancel, { passive: true });
    const list = root.querySelector(':scope > .e-tab-header > .e-tab-strip');
    state.list = list;
    if (list) {
        list.addEventListener('scroll', state.onScroll, { passive: true });
    }
    state.observer = new ResizeObserver(() => {
        syncFocusGroup(state, root.ownerDocument.activeElement);
        schedule(state, measureNow);
        placeMenu(state);
    });
    state.observer.observe(header);
    state.directionObserver = new MutationObserver(() => {
        observeDirection(state);
        schedule(state, measureNow);
    });
    observeDirection(state);
    // Panel content can appear later (lazy or async content): re-check the active panel's tab stop.
    // The same observer watches the header, so an opened menu is placed before it paints.
    state.panelObserver = new MutationObserver((records) => {
        if (records.some((record) => record.type === 'childList' && header.contains(record.target))) {
            placeMenu(state);
        }
        schedulePanelSync(state);
    });
    state.panelObserver.observe(content, { childList: true, subtree: true, attributes: true, attributeFilter: ['hidden', 'disabled', 'tabindex'] });
    state.panelObserver.observe(header, { childList: true, subtree: true });
    states.set(root, state);
    measureNow(state);
    syncActivePanel(state);
}

function schedulePanelSync(state) {
    if (state.panelFrame) {
        return;
    }
    state.panelFrame = requestAnimationFrame(() => {
        state.panelFrame = 0;
        if (states.has(state.root)) {
            syncActivePanel(state);
        }
    });
}

export function syncPanel(root) {
    const state = states.get(root);
    if (state) {
        syncActivePanel(state);
    }
}

export function measure(root) {
    const state = states.get(root);
    if (state) {
        schedule(state, measureNow);
    }
}

export function scrollPage(root, direction) {
    const state = states.get(root);
    if (!state || !state.list) {
        return;
    }
    if (isVertical(root)) {
        state.list.scrollBy({ top: direction * state.list.clientHeight * 0.8, behavior: 'smooth' });
        return;
    }
    const sign = isRtl(root) ? -1 : 1;
    state.list.scrollBy({ left: direction * sign * state.list.clientWidth * 0.8, behavior: 'smooth' });
}

export function scrollIntoView(root, tabId) {
    const tab = root.ownerDocument.getElementById(tabId);
    if (tab && root.contains(tab)) {
        tab.scrollIntoView({ block: 'nearest', inline: 'nearest' });
    }
}

function area(kind) {
    return kind === 'local' ? window.localStorage : window.sessionStorage;
}

// Storage errors propagate to .NET, which raises PersistenceFailed.
export function storageGet(kind, key) {
    return area(kind).getItem(key);
}

export function storageSet(kind, key, value) {
    area(kind).setItem(key, value);
}

export function dispose(root) {
    const state = states.get(root);
    if (!state) {
        return;
    }
    states.delete(root);
    if (state.frame) {
        cancelAnimationFrame(state.frame);
    }
    if (state.panelFrame) {
        cancelAnimationFrame(state.panelFrame);
    }
    state.observer.disconnect();
    state.directionObserver.disconnect();
    state.panelObserver.disconnect();
    trackViewport(state, false);
    state.header.removeEventListener('keydown', state.onKeyDown);
    state.header.removeEventListener('pointerdown', state.onHeaderPointerDown);
    root.removeEventListener('focusin', state.onFocusIn);
    root.removeEventListener('focusout', state.onFocusOut);
    clearFocusGroup(state);
    state.content.removeEventListener('pointerdown', state.onPointerDown);
    state.content.removeEventListener('pointerup', state.onPointerUp);
    state.content.removeEventListener('pointercancel', state.onPointerCancel);
    if (state.list) {
        state.list.removeEventListener('scroll', state.onScroll);
    }
    state.dotnet = null;
}

// Test hook: number of live instances, used by the lifecycle leak checks.
export function liveCount() {
    let count = 0;
    document.querySelectorAll('.e-tab').forEach((element) => {
        if (states.has(element)) {
            count++;
        }
    });
    return count;
}
