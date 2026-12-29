const states = new Map();
const interactionStates = new WeakMap();
const overflowStates = new WeakMap();

const overflowCandidateSelector = "button.e-btn";
const overflowExclusionSelector = [
    ".e-appbar-leading",
    ".e-appbar-title-area",
    ".e-appbar-spacer",
    ".e-appbar-separator",
    ".appbar-search-box",
    ".e-input-group",
    "[role=\"search\"]",
    "[data-appbar-overflow-exclude]",
    ".e-appbar-content nav",
    ".e-appbar-content [role=\"navigation\"]",
    ".e-appbar-content header",
    ".e-appbar-content [aria-current]",
    ".e-toolbar",
    "[role=\"toolbar\"]",
].join(", ");

function getOverflowCandidates(state) {
    const content = state.root.querySelector(".e-appbar-content");
    if (!content) {
        return [];
    }

    return [...content.querySelectorAll(overflowCandidateSelector)].filter(button => {
        if (button.closest(".e-appbar-content") !== content) {
            return false;
        }

        if (button.closest(overflowExclusionSelector)) {
            return false;
        }

        return button.dataset.appbarOverflowed === "true" || !button.hidden;
    });
}

function getActionLabel(state, button) {
    const label = button.getAttribute("aria-label")
        || button.getAttribute("title")
        || button.textContent.trim();

    return label || state.fallbackLabel || "AppBar action";
}

function createMenuItem(state, originalButton) {
    const menuItem = originalButton.cloneNode(true);
    menuItem.removeAttribute("id");
    menuItem.querySelectorAll("[id]").forEach(element => element.removeAttribute("id"));
    menuItem.classList.add("e-appbar-overflow-menuitem");
    menuItem.setAttribute("type", "button");
    menuItem.setAttribute("role", "menuitem");
    menuItem.setAttribute("tabindex", "-1");
    menuItem.setAttribute("aria-label", getActionLabel(state, originalButton));
    menuItem.hidden = false;
    menuItem.removeAttribute("hidden");
    delete menuItem.dataset.appbarOverflowed;
    menuItem._appbarOriginalButton = originalButton;
    menuItem.disabled = originalButton.disabled
        || originalButton.getAttribute("aria-disabled") === "true"
        || originalButton.classList.contains("e-disabled");
    menuItem.addEventListener("click", event => {
        event.preventDefault();
        event.stopPropagation();
        if (menuItem.disabled) {
            return;
        }

        originalButton.click();
        closeOverflowMenu(state, true);
    });
    return menuItem;
}

function syncOverflowMenu(state, candidates) {
    const focusedProxy = state.menu.contains(document.activeElement)
        ? document.activeElement._appbarOriginalButton
        : state.activeOriginalButton;
    state.menu.replaceChildren();
    candidates.filter(button => button.hidden || button.dataset.appbarOverflowed === "true")
        .forEach(button => state.menu.appendChild(createMenuItem(state, button)));

    if (state.open) {
        const replacement = [...state.menu.querySelectorAll("[role=\"menuitem\"]")]
            .find(item => item._appbarOriginalButton === focusedProxy);
        const enabledItems = getEnabledMenuItems(state.menu);
        const next = replacement
            || (state.focusLast ? enabledItems[enabledItems.length - 1] || null : findEnabledMenuItem(state.menu));
        setHostedMenuTabStop(state, next);
        next?.focus();
    }
}

function findEnabledMenuItem(menu) {
    return [...menu.querySelectorAll("[role=\"menuitem\"]")].find(item => !item.disabled) || null;
}

function getEnabledMenuItems(menu) {
    return [...menu.querySelectorAll("[role=\"menuitem\"]")].filter(item => !item.disabled);
}

function setHostedMenuTabStop(state, target) {
    if (!state.host) {
        return;
    }

    getEnabledMenuItems(state.menu).forEach(item => item.setAttribute("tabindex", "-1"));
    target?.setAttribute("tabindex", "0");
}

function positionOverflowMenu(state) {
    const toggleBounds = state.toggle.getBoundingClientRect();
    const menuBounds = state.menu.getBoundingClientRect();
    const viewportWidth = window.innerWidth || document.documentElement.clientWidth;
    const viewportHeight = window.innerHeight || document.documentElement.clientHeight;
    const direction = getComputedStyle(state.root).direction;
    let left = direction === "rtl"
        ? toggleBounds.right - menuBounds.width
        : toggleBounds.left;
    let top = toggleBounds.bottom + 4;

    if (state.root.classList.contains("e-appbar-bottom")) {
        top = toggleBounds.top - menuBounds.height - 4;
    }

    left = Math.max(8, Math.min(left, viewportWidth - menuBounds.width - 8));
    top = Math.max(8, Math.min(top, viewportHeight - menuBounds.height - 8));
    state.menu.style.position = "fixed";
    state.menu.style.left = `${left}px`;
    state.menu.style.right = "auto";
    state.menu.style.top = `${top}px`;
    state.menu.style.bottom = "auto";
    state.menu.style.direction = direction;
}

function openOverflowMenu(state, focusLast = false) {
    const items = getEnabledMenuItems(state.menu);
    if (!items.length) {
        return;
    }

    if (state.host) {
        // Interactive render: SfPopup shows and places the menu; focus moves in once it reports Opened.
        state.open = true;
        state.focusLast = focusLast;
        state.toggle.setAttribute("aria-expanded", "true");
        setHostedMenuTabStop(state, focusLast ? items[items.length - 1] : items[0]);
        state.host.invokeMethodAsync("SetOverflowOpen", true);
        return;
    }

    if (!state.menu.isConnected || state.menu.parentElement?.classList.contains("e-appbar-overflow-layer") !== true) {
        document.body.appendChild(state.menu);
    } else if (state.menu.parentElement) {
        document.body.appendChild(state.menu);
    }
    state.open = true;
    document.addEventListener("scroll", state.onDocumentScroll, true);
    state.menu.hidden = false;
    state.toggle.setAttribute("aria-expanded", "true");
    positionOverflowMenu(state);
    (focusLast ? items[items.length - 1] : items[0]).focus();
}

function closeOverflowMenu(state, returnFocus = false, notifyHost = true) {
    if (!state.open) {
        return;
    }

    if (state.host) {
        state.open = false;
        state.toggle.setAttribute("aria-expanded", "false");
        state.activeOriginalButton = null;
        if (returnFocus && state.toggle.isConnected && !state.toggle.hidden) {
            state.toggle.focus();
        }
        if (notifyHost) {
            state.host.invokeMethodAsync("SetOverflowOpen", false);
        }
        return;
    }

    document.removeEventListener("scroll", state.onDocumentScroll, true);
    state.open = false;
    state.menu.hidden = true;
    if (state.menuHome && state.menu.parentElement === document.body) {
        state.menuHome.appendChild(state.menu);
    }
    state.menu.style.position = "";
    state.menu.style.left = "";
    state.menu.style.right = "";
    state.menu.style.top = "";
    state.menu.style.bottom = "";
    state.menu.style.direction = "";
    state.toggle.setAttribute("aria-expanded", "false");
    state.activeOriginalButton = null;
    if (returnFocus && state.toggle.isConnected && !state.toggle.hidden) {
        state.toggle.focus();
    }
}

function onOverflowMenuKeyDown(state, event) {
    const items = getEnabledMenuItems(state.menu);
    if (!items.length) {
        return;
    }

    const index = items.indexOf(document.activeElement);
    if (event.key === "Escape") {
        event.preventDefault();
        closeOverflowMenu(state, true);
        return;
    }

    if (event.key === "Tab") {
        closeOverflowMenu(state);
        return;
    }

    let nextIndex = index;
    if (event.key === "ArrowDown") {
        nextIndex = (index + 1 + items.length) % items.length;
    } else if (event.key === "ArrowUp") {
        nextIndex = (index - 1 + items.length) % items.length;
    } else if (event.key === "Home") {
        nextIndex = 0;
    } else if (event.key === "End") {
        nextIndex = items.length - 1;
    } else {
        return;
    }

    event.preventDefault();
    setHostedMenuTabStop(state, items[nextIndex]);
    items[nextIndex].focus();
}

function scheduleOverflowMeasure(state) {
    if (state.disposed || state.frame) {
        return;
    }

    state.frame = requestAnimationFrame(() => {
        state.frame = 0;
        measureOverflow(state);
    });
}

function syncOverflowSeparators(content) {
    const separators = [...content.querySelectorAll(":scope > .e-appbar-separator")];
    separators.forEach(separator => {
        separator.hidden = false;
        separator.removeAttribute("aria-hidden");
        separator.removeAttribute("hidden");
    });

    separators.forEach(separator => {
        let previous = separator.previousElementSibling;
        while (previous && (previous.hidden
            || previous.matches(".e-appbar-spacer, .e-appbar-separator")
            || previous.dataset.appbarOverflowed === "true")) {
            previous = previous.previousElementSibling;
        }
        let next = separator.nextElementSibling;
        while (next && (next.hidden
            || next.matches(".e-appbar-spacer, .e-appbar-separator")
            || next.dataset.appbarOverflowed === "true")) {
            next = next.nextElementSibling;
        }

        if (!previous || !next) {
            separator.hidden = true;
            separator.setAttribute("aria-hidden", "true");
        }
    });
}

function positionOverflowToggle(state, candidates, search) {
    const rootBounds = state.root.getBoundingClientRect();
    const contentBounds = state.root.querySelector(".e-appbar-content").getBoundingClientRect();
    const direction = getComputedStyle(state.root).direction;
    const lastVisible = candidates.slice().reverse().find(button => !button.hidden);
    let left;

    if (search) {
        const searchBounds = search.getBoundingClientRect();
        left = direction === "rtl" ? searchBounds.left - 48 : searchBounds.right + 8;
    } else if (lastVisible) {
        const actionBounds = lastVisible.getBoundingClientRect();
        left = direction === "rtl" ? actionBounds.left - 48 : actionBounds.right + 8;
    } else {
        left = direction === "rtl" ? contentBounds.left : contentBounds.right - 40;
    }

    left = Math.max(contentBounds.left, Math.min(left, contentBounds.right - 40));
    const inlineStart = direction === "rtl"
        ? rootBounds.right - left - 40
        : left - rootBounds.left;
    state.toggle.style.insetInlineStart = `${inlineStart}px`;
    state.toggle.style.insetInlineEnd = "auto";
}

function doesOverflowToggleOverlap(state, candidates, search) {
    const toggleBounds = state.toggle.getBoundingClientRect();
    const content = state.root.querySelector(".e-appbar-content");
    const candidateSet = new Set(candidates);
    const actionOverlap = candidates.some(button => {
        if (button.hidden) {
            return false;
        }

        const bounds = button.getBoundingClientRect();
        return bounds.width > 0
            && bounds.right > toggleBounds.left
            && bounds.left < toggleBounds.right
            && bounds.bottom > toggleBounds.top
            && bounds.top < toggleBounds.bottom;
    });
    if (actionOverlap) {
        return true;
    }
    if (search) {
        const searchBounds = search.getBoundingClientRect();
        if (searchBounds.width > 0
            && searchBounds.right > toggleBounds.left
            && searchBounds.left < toggleBounds.right
            && searchBounds.bottom > toggleBounds.top
            && searchBounds.top < toggleBounds.bottom) {
            return true;
        }
    }

    return [...content.children].some(child => {
        if (child.matches(".e-appbar-spacer") || (search && child.contains(search))) {
            return false;
        }
        if (candidateSet.has(child) || child.hidden) {
            return false;
        }

        const bounds = child.getBoundingClientRect();
        return bounds.width > 0
            && bounds.right > toggleBounds.left
            && bounds.left < toggleBounds.right
            && bounds.bottom > toggleBounds.top
            && bounds.top < toggleBounds.bottom;
    });
}

function measureOverflow(state) {
    const content = state.root.querySelector(".e-appbar-content");
    if (!content || content.hidden || content.clientWidth === 0 || !state.root.isConnected) {
        closeOverflowMenu(state);
        state.toggle.hidden = true;
        return;
    }

    state.lastWidth = content.clientWidth;
    const candidates = getOverflowCandidates(state);
    candidates.forEach(button => state.resizeObserver?.observe(button));
    const search = content.querySelector(".appbar-search-box");
    if (search) {
        state.resizeObserver?.observe(search);
    }
    candidates.forEach(button => {
        if (button.dataset.appbarOverflowed === "true") {
            button.hidden = false;
            delete button.dataset.appbarOverflowed;
        }
    });
    content.querySelectorAll(":scope > .e-appbar-separator").forEach(separator => {
        separator.hidden = false;
        separator.removeAttribute("aria-hidden");
    });
    state.root.classList.remove("e-appbar-overflow-wrap", "e-appbar-overflow-active");

    const naturalOverflow = content.scrollWidth > content.clientWidth + 1;
    let overflowed = [];

    if (naturalOverflow) {
        state.root.classList.add("e-appbar-overflow-active");
        state.toggle.hidden = false;
        state.toggle.style.visibility = "hidden";
        const needsOverflow = () => content.scrollWidth > content.clientWidth + 1
            || doesOverflowToggleOverlap(state, candidates, search);

        positionOverflowToggle(state, candidates, search);
        for (const button of candidates.slice().reverse()) {
            if (!needsOverflow()) {
                break;
            }

            button.hidden = true;
            button.dataset.appbarOverflowed = "true";
            overflowed.push(button);
            positionOverflowToggle(state, candidates, search);
        }

        if (needsOverflow()) {
            state.root.classList.add("e-appbar-overflow-wrap");
            positionOverflowToggle(state, candidates, search);
        }
    }

    state.toggle.hidden = overflowed.length === 0;
    state.toggle.style.visibility = "";
    syncOverflowSeparators(content);
    if (overflowed.length === 0) {
        state.root.classList.remove("e-appbar-overflow-active");
        closeOverflowMenu(state);
        // Drop the proxies of commands that are back inline so the hidden menu holds no stale copies.
        state.menu.replaceChildren();
    } else {
        syncOverflowMenu(state, candidates);
        if (state.open && state.host) {
            state.host.invokeMethodAsync("UpdateOverflowPosition");
        } else if (state.open) {
            positionOverflowMenu(state);
        }
    }
}

// host is the .NET callback object in an interactive render, where SfPopup hosts the menu. Static SSR has none.
async function initializeOverflow(root, options, host) {
    if (!root) {
        return;
    }

    let existing = overflowStates.get(root);
    let adoptOpen = false;
    let adoptFocusLast = false;
    if (existing && host && !existing.host) {
        // The page became interactive. Transfer any open intent before replacing the script-only menu state.
        adoptOpen = existing.open;
        adoptFocusLast = existing.focusLast;
        const popupMenu = root.querySelector("[data-appbar-overflow-menu]");
        const detachedMenu = existing.menu !== popupMenu ? existing.menu : null;
        detachOverflow(root);
        if (detachedMenu && !root.contains(detachedMenu)) {
            detachedMenu.remove();
        }
        existing = null;
    }
    if (existing) {
        // The module may already have initialized this bar on first paint; apply the localized options now.
        if (options?.fallbackLabel && existing.fallbackLabel !== options.fallbackLabel) {
            existing.fallbackLabel = options.fallbackLabel;
            scheduleOverflowMeasure(existing);
        }
        return;
    }

    const toggle = root.querySelector("[data-appbar-overflow-toggle]");
    const menu = root.querySelector("[data-appbar-overflow-menu]");
    const content = root.querySelector(".e-appbar-content");
    if (!toggle || !menu || !content) {
        return;
    }
    if (!host && menu.closest(".e-appbar-overflow-popup")) {
        // The SfPopup-hosted menu belongs to the .NET-driven path; SfAppBar initializes it with its host.
        return;
    }

    const state = {
        root,
        toggle,
        menu,
        menuHome: menu.parentElement,
        host: host || null,
        focusLast: adoptFocusLast,
        open: adoptOpen,
        frame: 0,
        activeOriginalButton: null,
        fallbackLabel: options?.fallbackLabel || null,
    };
    state.onToggleClick = () => {
        if (state.open) {
            closeOverflowMenu(state);
        } else {
            openOverflowMenu(state);
        }
    };
    state.onMenuKeyDown = event => onOverflowMenuKeyDown(state, event);
    state.onFocusOut = () => {
        window.setTimeout(() => {
            if (!menu.contains(document.activeElement)) {
                closeOverflowMenu(state);
            }
        });
    };
    state.onDocumentPointerDown = event => {
        // SfPopup reports outside presses in an interactive render.
        if (state.host) {
            return;
        }
        if (!root.contains(event.target) && !menu.contains(event.target)) {
            closeOverflowMenu(state);
        }
    };
    state.onDocumentScroll = () => closeOverflowMenu(state);
    state.onFocusIn = event => {
        state.activeOriginalButton = event.target?._appbarOriginalButton || null;
        if (state.host && event.target?.getAttribute("role") === "menuitem") {
            setHostedMenuTabStop(state, event.target);
        }
    };
    state.onResize = () => scheduleOverflowMeasure(state);

    toggle.addEventListener("click", state.onToggleClick);
    menu.addEventListener("keydown", state.onMenuKeyDown);
    menu.addEventListener("focusout", state.onFocusOut);
    menu.addEventListener("focusin", state.onFocusIn);
    document.addEventListener("pointerdown", state.onDocumentPointerDown);

    if (typeof ResizeObserver !== "undefined") {
        state.resizeObserver = new ResizeObserver(entries => {
            if (entries.some(entry => {
                if (entry.target === root || entry.target === content) {
                    return Math.abs(content.clientWidth - (state.lastWidth || 0)) > 1;
                }

                if (entry.target.classList.contains("appbar-search-box")) {
                    return true;
                }

                return entry.target.matches(overflowCandidateSelector)
                    && !entry.target.hidden
                    && entry.target.dataset.appbarOverflowed !== "true";
            })) {
                scheduleOverflowMeasure(state);
            }
        });
        state.resizeObserver.observe(root);
        state.resizeObserver.observe(content);
        const search = content.querySelector(".appbar-search-box");
        if (search) {
            state.resizeObserver.observe(search);
        }
        getOverflowCandidates(state).forEach(button => state.resizeObserver.observe(button));
    }
    window.addEventListener("resize", state.onResize);
    document.fonts?.ready?.then(() => scheduleOverflowMeasure(state));

    if (typeof MutationObserver !== "undefined") {
        state.mutationObserver = new MutationObserver(() => scheduleOverflowMeasure(state));
        state.mutationObserver.observe(content, {
            childList: true,
            subtree: true,
            attributes: true,
            attributeFilter: ["aria-label", "aria-disabled", "class", "disabled", "title"],
            characterData: true,
        });
    }

    overflowStates.set(root, state);
    state.toggle.setAttribute("aria-expanded", state.open ? "true" : "false");
    measureOverflow(state);
    if (state.open && state.host) {
        await state.host.invokeMethodAsync("SetOverflowOpen", true);
    }
}

// SfPopup reported that the menu is shown and positioned: focus the first item, or the last for ArrowUp.
function focusOverflowMenu(root) {
    const state = overflowStates.get(root);
    if (!state?.open) {
        return;
    }

    const items = getEnabledMenuItems(state.menu);
    const target = state.focusLast ? items[items.length - 1] : items[0];
    setHostedMenuTabStop(state, target);
    target?.focus();
    state.focusLast = false;
}

// SfPopup closed the menu after an outside press. Focus returns to the toggle only if it was in the menu.
function closeOverflowFromHost(root) {
    const state = overflowStates.get(root);
    if (!state) {
        return;
    }

    const active = document.activeElement;
    const focusLost = !active || active === document.body || state.menu.contains(active);
    closeOverflowMenu(state, focusLost, false);
}

function initializeAll() {
    document.querySelectorAll("[data-appbar-overflow-root]").forEach(root => initializeOverflow(root));
}

function detachOverflow(root) {
    const state = overflowStates.get(root);
    if (!state) {
        return;
    }

    state.disposed = true;
    if (state.frame) {
        cancelAnimationFrame(state.frame);
    }
    state.resizeObserver?.disconnect();
    state.mutationObserver?.disconnect();
    state.toggle.removeEventListener("click", state.onToggleClick);
    state.menu.removeEventListener("keydown", state.onMenuKeyDown);
    state.menu.removeEventListener("focusout", state.onFocusOut);
    state.menu.removeEventListener("focusin", state.onFocusIn);
    document.removeEventListener("pointerdown", state.onDocumentPointerDown);
    document.removeEventListener("scroll", state.onDocumentScroll, true);
    window.removeEventListener("resize", state.onResize);
    getOverflowCandidates(state).forEach(button => {
        if (button.dataset.appbarOverflowed === "true") {
            button.hidden = false;
            delete button.dataset.appbarOverflowed;
        }
    });
    state.root.classList.remove("e-appbar-overflow-wrap");
    state.root.classList.remove("e-appbar-overflow-active");
    state.toggle.hidden = true;
    state.toggle.style.removeProperty("inset-inline-start");
    state.toggle.style.removeProperty("inset-inline-end");
    state.toggle.style.removeProperty("visibility");
    state.toggle.setAttribute("aria-expanded", "false");
    // A menu inside SfPopup is Blazor's: its popup root owns visibility. A non-host state can hold that menu when it
    // was initialized after the interactive render swapped the layer for SfPopup.
    if (!state.host && !state.menu.closest(".e-appbar-overflow-popup")) {
        state.menu.hidden = true;
    }
    state.menu.replaceChildren();
    overflowStates.delete(root);
}

function attachInteractions(element) {
    if (!element || interactionStates.has(element)) {
        return;
    }

    const listener = (event) => {
        if (event.button !== 0
            || (window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches)) {
            return;
        }

        const target = event.target instanceof Element ? event.target : null;
        if (!target || target.closest("input, textarea, select, [contenteditable=\"true\"]")) {
            return;
        }

        const button = target.closest(".e-btn");
        if (!button
            || !element.contains(button)
            || button.matches(":disabled, [aria-disabled=\"true\"], .e-disabled")) {
            return;
        }

        const bounds = button.getBoundingClientRect();
        const wash = document.createElement("span");
        wash.className = "e-appbar-ripple";
        wash.style.left = (event.clientX - bounds.left) + "px";
        wash.style.top = (event.clientY - bounds.top) + "px";
        button.appendChild(wash);
        window.setTimeout(() => wash.remove(), 1000);
    };

    element.addEventListener("pointerdown", listener);
    interactionStates.set(element, listener);
}

function detachInteractions(element) {
    if (!element) {
        return;
    }

    const listener = interactionStates.get(element);
    if (listener) {
        element.removeEventListener("pointerdown", listener);
        interactionStates.delete(element);
    }
}

function findScrollableAncestor(element) {
    // Read once at attach time, never in the scroll listener.
    for (let parent = element.parentElement; parent && parent !== document.body; parent = parent.parentElement) {
        const overflowY = getComputedStyle(parent).overflowY;
        if (overflowY === "auto" || overflowY === "scroll" || overflowY === "overlay") {
            return parent;
        }
    }

    return null;
}

function resolveTarget(target, element) {
    if (target && typeof target.addEventListener === "function" && target.isConnected !== false) {
        return target;
    }

    return (element && findScrollableAncestor(element))
        || document.scrollingElement
        || document.documentElement;
}

function readOffset(element) {
    const height = element.getBoundingClientRect().height;
    if (height > 0) {
        element.style.setProperty("--e-appbar-offset", height + "px");
    }

    return height;
}

function applyHidden(element, hidden) {
    const bottom = element.closest("footer") !== null;
    element.style.transform = hidden ? (bottom ? "translateY(100%)" : "translateY(-100%)") : "";
    element.style.pointerEvents = hidden ? "none" : "";
}

function show(element) {
    applyHidden(element, false);
    element.classList.remove("e-appbar-hidden");
}

function attach(element, target, liftOnScroll, hideOnScroll, dotNetRef) {
    if (!element) {
        return;
    }

    if (states.has(element)) {
        update(element, target, liftOnScroll, hideOnScroll, dotNetRef);
        return;
    }

    if (!target && !element.dataset.eAppbarScrollTargetPending) {
        element.dataset.eAppbarScrollTargetPending = "true";
        requestAnimationFrame(() => {
            delete element.dataset.eAppbarScrollTargetPending;
            attach(element, target, liftOnScroll, hideOnScroll, dotNetRef);
        });
        return;
    }

    const scrollTarget = resolveTarget(target, element);
    if (target && scrollTarget !== target && dotNetRef) {
        dotNetRef.invokeMethodAsync("OnScrollTargetMissing");
    }

    const initialTop = scrollTarget.scrollTop || 0;
    const initiallyLifted = liftOnScroll && initialTop > 0;
    const state = {
        element,
        target: scrollTarget,
        liftOnScroll,
        hideOnScroll,
        lastTop: initialTop,
        shownAtTop: initialTop,
        height: readOffset(element),
        hidden: false,
        lifted: initiallyLifted,
        frame: 0,
        observer: null,
    };

    if (hideOnScroll && typeof ResizeObserver !== "undefined") {
        state.observer = new ResizeObserver(() => {
            const height = readOffset(element);
            state.height = height;
        });
        state.observer.observe(element);
    }

    state.onScroll = () => {
        if (state.frame) {
            return;
        }

        state.frame = requestAnimationFrame(() => {
            state.frame = 0;
            const top = state.target.scrollTop || 0;
            const height = state.height > 0 ? state.height : readOffset(element);
            if (height > 0) {
                state.height = height;
            }

            const lifted = state.liftOnScroll && top > 0;
            state.lifted = lifted;
            element.classList.toggle("e-appbar-lifted", lifted);

            if (state.hideOnScroll && height > 0 && !element.contains(document.activeElement)) {
                if (top < state.lastTop || top === 0) {
                    state.hidden = false;
                    state.shownAtTop = top;
                } else if (top - state.shownAtTop >= height) {
                    state.hidden = true;
                }
            }

            applyHidden(element, state.hidden);
            element.classList.toggle("e-appbar-hidden", state.hidden);
            if (dotNetRef) {
                dotNetRef.invokeMethodAsync("OnScrollStateChanged", lifted, state.hidden);
            }
            state.lastTop = top;
        });
    };

    // Focus entering a hidden bar shows it (WCAG 2.4.11), so keyboard users never land on an off-screen control.
    state.onFocusIn = () => {
        if (!state.hidden) {
            return;
        }

        state.hidden = false;
        state.shownAtTop = state.target.scrollTop || 0;
        state.lastTop = state.shownAtTop;
        show(element);
        if (state.dotNetRef) {
            state.dotNetRef.invokeMethodAsync("OnScrollStateChanged", state.lifted, false);
        }
    };
    state.dotNetRef = dotNetRef;
    element.addEventListener("focusin", state.onFocusIn);
    scrollTarget.addEventListener("scroll", state.onScroll, { passive: true });
    readOffset(element);
    element.classList.toggle("e-appbar-lifted", initiallyLifted);
    states.set(element, state);
    if (initiallyLifted && dotNetRef) {
        dotNetRef.invokeMethodAsync("OnScrollStateChanged", true, false);
    }
}

function update(element, target, liftOnScroll, hideOnScroll, dotNetRef) {
    const state = states.get(element);
    if (!state) {
        attach(element, target, liftOnScroll, hideOnScroll, dotNetRef);
        return;
    }

    const hideWasEnabled = state.hideOnScroll;
    const wasHidden = state.hidden;
    const scrollTarget = resolveTarget(target, element);
    if (target && scrollTarget !== target && dotNetRef) {
        dotNetRef.invokeMethodAsync("OnScrollTargetMissing");
    }

    if (state.target !== scrollTarget) {
        state.target.removeEventListener("scroll", state.onScroll);
        state.target = scrollTarget;
        state.lastTop = scrollTarget.scrollTop || 0;
        state.shownAtTop = state.lastTop;
        scrollTarget.addEventListener("scroll", state.onScroll, { passive: true });
    }

    state.liftOnScroll = liftOnScroll;
    state.hideOnScroll = hideOnScroll;
    state.dotNetRef = dotNetRef;
    if (hideWasEnabled && !hideOnScroll) {
        state.hidden = false;
        state.shownAtTop = scrollTarget.scrollTop || 0;
        state.lastTop = state.shownAtTop;
        show(element);
    }

    const top = scrollTarget.scrollTop || 0;
    const lifted = state.liftOnScroll && top > 0;
    const changed = state.lifted !== lifted || wasHidden !== state.hidden;
    state.lifted = lifted;
    element.classList.toggle("e-appbar-lifted", lifted);
    if (changed && dotNetRef) {
        dotNetRef.invokeMethodAsync("OnScrollStateChanged", lifted, state.hidden);
    }
}

const contextualFocusStates = new WeakMap();

// Hiding the own content (hidden + inert) for a contextual swap blurs its focused element before handOff runs,
// so the last focused element is remembered unless focus left it while the own content was still shown.
let lastFocused = null;
document.addEventListener("focusin", event => {
    lastFocused = event.target;
}, true);
document.addEventListener("focusout", event => {
    const own = event.target?.closest?.(".e-appbar-content");
    if (event.target === lastFocused && !(own && (own.hidden || own.inert))) {
        lastFocused = null;
    }
}, true);

const focusableSelector = ":is(a[href], button:not([disabled]), input:not([disabled]):not([type=\"hidden\"]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex=\"-1\"]))";

function isInsideHiddenOrInert(element) {
    return element.closest("[hidden], [inert]");
}

function findFocusable(root) {
    if (!root) {
        return null;
    }

    return [...root.querySelectorAll(focusableSelector)].find(element =>
        element.isConnected && !isInsideHiddenOrInert(element));
}

function handOff(ownContent, contextualContent) {
    if (!ownContent || !contextualContent) {
        return "outside";
    }

    const focused = document.activeElement;
    const blurredBySwap = (!focused || focused === document.body)
        && lastFocused?.isConnected && ownContent.contains(lastFocused);
    if (!ownContent.contains(focused) && !blurredBySwap) {
        return "outside";
    }

    const activeElement = ownContent.contains(focused) ? focused : lastFocused;

    const first = findFocusable(contextualContent);
    if (!first) {
        contextualFocusStates.set(ownContent, { saved: activeElement });
        return "no-focusable";
    }

    contextualFocusStates.set(ownContent, { saved: activeElement });
    first.focus();
    return "moved";
}

function restoreFocus(ownContent) {
    if (!ownContent) {
        return;
    }

    const state = contextualFocusStates.get(ownContent);
    contextualFocusStates.delete(ownContent);

    // Focus moves back only when the hand-off moved it in and it has not since left the bar.
    const active = document.activeElement;
    const focusStayedInBar = !active || active === document.body || ownContent.parentElement?.contains(active);
    if (!state || !focusStayedInBar) {
        return;
    }

    if (state.saved?.isConnected) {
        if (!isInsideHiddenOrInert(state.saved)) {
            state.saved.focus();
            return;
        }
    }

    const first = findFocusable(ownContent);
    if (first) {
        first.focus();
    }
}

function detach(element) {
    const state = states.get(element);
    if (!state) {
        return;
    }

    state.target.removeEventListener("scroll", state.onScroll);
    element.removeEventListener("focusin", state.onFocusIn);
    if (state.observer) {
        state.observer.disconnect();
    }
    if (state.frame) {
        cancelAnimationFrame(state.frame);
    }

    element.classList.remove("e-appbar-hidden", "e-appbar-lifted");
    applyHidden(element, false);
    states.delete(element);
}

if (typeof document !== "undefined") {
    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initializeAll, { once: true });
    } else {
        initializeAll();
    }
}

export {
    attach,
    update,
    detach,
    show,
    handOff,
    restoreFocus,
    attachInteractions,
    detachInteractions,
    initializeAll,
    initializeOverflow,
    detachOverflow,
    focusOverflowMenu,
    closeOverflowFromHost,
};
