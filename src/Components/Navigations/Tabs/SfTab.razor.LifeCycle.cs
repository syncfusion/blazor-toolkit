using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfTab<TItem>
    {
        #region Lifecycle

        /// <exclude />
        protected override void OnInitialized()
        {
            base.OnInitialized();
            _overflowPopupVisibleChanged = EventCallback.Factory.Create<bool>(this, HandleOverflowPopupVisibleChanged);
            _overflowPopupOpened = EventCallback.Factory.Create<PopupOpenedEventArgs>(this, HandleOverflowPopupOpened);
            ScopeId = string.IsNullOrEmpty(Id)
                ? "tab-" + (SyncfusionService?.NextTabScopeOrdinal() ?? 1).ToString(CultureInfo.InvariantCulture)
                : Id;
        }

        /// <exclude />
        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            ValidateConfiguration();
            RebuildAndReconcile();
            _lastSelectedIndexParameter = SelectedIndex;
            // A new orientation moves the header and its popup anchor: close an open menu instead of leaving it
            // beside the old position. Selection, pins and mounted panels are untouched.
            TabOrientation orientation = EffectiveOrientation;
            if (orientation != _lastOrientation)
            {
                _lastOrientation = orientation;
                if (_menuKind != MenuKind.None)
                {
                    CloseMenu(returnFocus: false);
                }
            }
        }

        /// <exclude />
        internal override async Task OnAfterScriptRenderedAsync()
        {
            await base.OnAfterScriptRenderedAsync().ConfigureAwait(true);
            if (UrlBinding != TabUrlBindingMode.None && !_navigationSubscribed)
            {
                Navigation.LocationChanged += OnLocationChanged;
                _navigationSubscribed = true;
            }
            if (JSRuntime is not null)
            {
                await GuardJsAsync(async () =>
                {
                    _tabModule = await JSRuntime.InvokeAsync<IJSObjectReference>("import", ModulePath).ConfigureAwait(true);
                }).ConfigureAwait(true);
            }
            if (_tabModule is not null && !IsDisposed)
            {
                _callbackReference = DotNetObjectReference.Create(new TabInteropCallback(this));
                await GuardJsAsync(() => _tabModule.InvokeVoidAsync("init", _rootElement, _headerElement, _contentElement, _callbackReference).AsTask()).ConfigureAwait(true);
                _measuredSignature = ViewSignature();
            }
            await ReadPersistedAsync().ConfigureAwait(true);
            if (_urlInvalidOnInit && !IsControlled && FindView(_selectedKey) is TabEntry normalized)
            {
                _urlInvalidOnInit = false;
                WriteUrl(normalized);
            }
        }

        /// <exclude />
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender).ConfigureAwait(true);
            if (IsDisposed)
            {
                return;
            }
            await ApplyPendingFocusAsync().ConfigureAwait(true);
            await ApplyMenuFocusAsync().ConfigureAwait(true);
            if (_tabModule is null || firstRender)
            {
                return;
            }
            string signature = ViewSignature();
            if (!string.Equals(signature, _measuredSignature, StringComparison.Ordinal))
            {
                _measuredSignature = signature;
                await GuardJsAsync(() => _tabModule.InvokeVoidAsync("measure", _rootElement).AsTask()).ConfigureAwait(true);
            }
            if (!string.Equals(_selectedKey, _panelSyncedKey, StringComparison.Ordinal))
            {
                // A newly shown panel starts with tabindex="0"; the script removes it when the panel has focusable content.
                _panelSyncedKey = _selectedKey;
                await GuardJsAsync(() => _tabModule.InvokeVoidAsync("syncPanel", _rootElement).AsTask()).ConfigureAwait(true);
            }
            if (_scrollIntoViewKey is not null && FindView(_scrollIntoViewKey) is TabEntry entry)
            {
                _scrollIntoViewKey = null;
                await GuardJsAsync(() => _tabModule.InvokeVoidAsync("scrollIntoView", _rootElement, TabId(entry)).AsTask()).ConfigureAwait(true);
            }
        }

        /// <exclude />
        protected override async ValueTask DisposeAsyncCore()
        {
            if (_coreDisposed)
            {
                return;
            }
            _coreDisposed = true;
            if (_navigationSubscribed)
            {
                Navigation.LocationChanged -= OnLocationChanged;
                _navigationSubscribed = false;
            }
            if (_tabModule is not null)
            {
                IJSObjectReference module = _tabModule;
                _tabModule = null;
                await GuardJsAsync(() => module.InvokeVoidAsync("dispose", _rootElement).AsTask()).ConfigureAwait(true);
                await GuardJsAsync(() => module.DisposeAsync().AsTask()).ConfigureAwait(true);
            }
            _callbackReference?.Dispose();
            _callbackReference = null;
            _tabRefs.Clear();
            _menuRefs.Clear();
            await base.DisposeAsyncCore().ConfigureAwait(true);
        }

        #endregion
    }
}
