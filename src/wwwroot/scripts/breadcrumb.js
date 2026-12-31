/* eslint-disable no-undef */
// ES module for SfBreadcrumb: width measurement, one ResizeObserver per instance, keyboard scrolling and focus helpers.
// Named exports only (no globals). Measurement only reads layout; it never writes styles (Spec TBC-PERF-001).

const instances = new WeakMap();

const LINK_SELECTOR = 'a[data-tbc-link]';
const CRUMB_SELECTOR = ':scope > ol.e-breadcrumb-list:not(.e-breadcrumb-measure) a.e-breadcrumb-content, ' +
    ':scope > ol.e-breadcrumb-list:not(.e-breadcrumb-measure) button.e-breadcrumb-content, ' +
    ':scope > .e-breadcrumb-scroll a.e-breadcrumb-content, :scope > .e-breadcrumb-scroll button.e-breadcrumb-content';
const TRIGGER_SELECTOR = ':scope > ol.e-breadcrumb-list .e-breadcrumb-collapsed:not([aria-disabled="true"]), ' +
    ':scope > ol.e-breadcrumb-list .e-breadcrumb-menu-trigger:not([aria-disabled="true"])';

function isModified(event) {
    return event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey;
}

function gapOf(list) {
    if (!list) {
        return 0;
    }
    const value = parseFloat(getComputedStyle(list).columnGap);
    return Number.isFinite(value) ? value : 0;
}

function availableOf(root) {
    const style = getComputedStyle(root);
    const start = parseFloat(style.paddingInlineStart);
    const end = parseFloat(style.paddingInlineEnd);
    const list = root.querySelector(':scope > ol.e-breadcrumb-list:not(.e-breadcrumb-measure), :scope > .e-breadcrumb-scroll');
    let listStart = 0;
    let listEnd = 0;
    if (list) {
        const listStyle = getComputedStyle(list);
        listStart = parseFloat(listStyle.paddingInlineStart);
        listEnd = parseFloat(listStyle.paddingInlineEnd);
        listStart = Number.isFinite(listStart) ? listStart : 0;
        listEnd = Number.isFinite(listEnd) ? listEnd : 0;
    }
    return root.clientWidth
        - (Number.isFinite(start) ? start : 0)
        - (Number.isFinite(end) ? end : 0)
        - listStart
        - listEnd;
}

/**
 * Measures every item, separator included, the overflow control and the available width in one pass.
 * @param {HTMLElement} root The breadcrumb nav element.
 */
export function measure(root) {
    if (!root) {
        return null;
    }
    const mirror = root.querySelector(':scope > .e-breadcrumb-measure');
    const gap = gapOf(mirror);
    const itemElements = mirror
        ? Array.from(mirror.querySelectorAll(':scope > li[data-measure-index]'))
        : [];
    const items = itemElements.map((li, index) =>
        li.getBoundingClientRect().width + (index < itemElements.length - 1 ? gap : 0));
    const control = mirror ? mirror.querySelector(':scope > li[data-measure-control]') : null;
    const scroll = root.querySelector(':scope > .e-breadcrumb-scroll');
    return {
        available: availableOf(root),
        items: items,
        control: control ? control.getBoundingClientRect().width + gap : 0,
        overflowing: scroll ? scroll.scrollWidth > scroll.clientWidth + 1 : false
    };
}

/**
 * Starts the per-instance listeners: one ResizeObserver throttled to one callback per animation frame, the link click
 * guard and the Escape guard.
 * @param {HTMLElement} root The breadcrumb nav element.
 * @param {object} dotnet The DotNetObjectReference of the component.
 */
export function init(root, dotnet) {
    if (!root || instances.has(root)) {
        return;
    }
    const state = { dotnet: dotnet, frame: 0, lastWidth: -1, observer: null };

    // Unmodified primary clicks on built-in links are handled by .NET, which awaits OnItemClick before navigating.
    // Modified clicks stay native (new tab, download) and are not prevented (TBC-NAV-011, TBC-NAV-014).
    state.onClick = event => {
        const link = event.target instanceof Element ? event.target.closest(LINK_SELECTOR) : null;
        if (link && root.contains(link) && !isModified(event)) {
            event.preventDefault();
        }
    };

    // Escape closes only the breadcrumb overflow: stop it here so an enclosing Dialog stays open (TBC-OVF-021).
    // Arrow, Home and End keys in the menu must not scroll the page.
    state.onKeyDown = event => {
        if (event.key === 'Escape' && root.getAttribute('data-overflow-open') === 'true') {
            event.stopPropagation();
            event.preventDefault();
            state.dotnet.invokeMethodAsync('OnEscapeFromScriptAsync');
            return;
        }
        const inMenu = event.target instanceof Element && event.target.closest('.e-breadcrumb-menu');
        if (inMenu && ['ArrowDown', 'ArrowUp', 'Home', 'End'].includes(event.key)) {
            event.preventDefault();
        }
        const inScroll = event.target instanceof Element && event.target.classList.contains('e-breadcrumb-scroll');
        if (inScroll && (event.key === 'ArrowLeft' || event.key === 'ArrowRight')) {
            event.preventDefault();
        }
    };

    root.addEventListener('click', state.onClick, true);
    root.addEventListener('keydown', state.onKeyDown);

    if (typeof ResizeObserver === 'function') {
        state.observer = new ResizeObserver(() => {
            if (state.frame) {
                return;
            }
            state.frame = requestAnimationFrame(() => {
                state.frame = 0;
                const width = Math.round(availableOf(root));
                // No callback when the width did not change (TBC-PERF-003).
                if (width !== state.lastWidth) {
                    const first = state.lastWidth < 0;
                    state.lastWidth = width;
                    if (!first) {
                        state.dotnet.invokeMethodAsync('OnResizedAsync');
                    }
                }
            });
        });
        state.observer.observe(root);
    }
    instances.set(root, state);
}

/**
 * Scrolls the Scroll region by 40% of its client width toward the inline end or start, accounting for RTL (TBC-KBD-013).
 * @param {HTMLElement} region The scroll region.
 * @param {string} key ArrowLeft or ArrowRight.
 */
export function scrollBy(region, key) {
    if (!region) {
        return;
    }
    const rtl = getComputedStyle(region).direction === 'rtl';
    const towardEnd = (key === 'ArrowRight') !== rtl;
    const amount = region.clientWidth * 0.4;
    // Toward the inline end is a positive scrollLeft change in LTR and a negative one in RTL.
    const left = towardEnd === !rtl ? amount : -amount;
    const reduce = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    region.scrollBy({ left: left, behavior: reduce ? 'auto' : 'smooth' });
}

/** Focuses the first navigable crumb, otherwise the enabled overflow trigger (TBC-KBD-006, TBC-KBD-012). */
export function focusFirst(root) {
    if (!root) {
        return;
    }
    const target = root.querySelector(CRUMB_SELECTOR) || root.querySelector(TRIGGER_SELECTOR);
    if (target) {
        target.focus();
    }
}

/** Focuses the first focusable revealed Collapsed item (TBC-OVF-032). */
export function focusFirstRevealed(root) {
    if (!root) {
        return;
    }
    const target = root.querySelector('li[data-tbc-middle] a, li[data-tbc-middle] button');
    if (target) {
        target.focus();
    }
}

/** Focuses an element by id; the menu may be portaled outside the breadcrumb. */
export function focusById(id) {
    const element = id ? document.getElementById(id) : null;
    if (element) {
        element.focus();
    }
}

/** Removes the listeners and the observer of one instance. */
export function dispose(root) {
    const state = root ? instances.get(root) : null;
    if (!state) {
        return;
    }
    if (state.frame) {
        cancelAnimationFrame(state.frame);
    }
    if (state.observer) {
        state.observer.disconnect();
    }
    root.removeEventListener('click', state.onClick, true);
    root.removeEventListener('keydown', state.onKeyDown);
    instances.delete(root);
}
