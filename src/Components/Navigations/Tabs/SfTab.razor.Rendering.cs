using System.Text;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfTab<TItem>
    {
        private string RootClass
        {
            get
            {
                StringBuilder classes = new("e-tab");
                _ = classes.Append(HeaderStyle switch
                {
                    TabHeaderStyle.Fill => " e-tab-style-fill",
                    TabHeaderStyle.Background => " e-tab-style-background",
                    TabHeaderStyle.Default => " e-tab-style-default",
                    _ => " e-tab-style-default",
                });
                _ = classes.Append(EffectiveOrientation switch
                {
                    TabOrientation.Bottom => " e-tab-bottom",
                    TabOrientation.Left => " e-tab-left e-tab-vertical",
                    TabOrientation.Right => " e-tab-right e-tab-vertical",
                    TabOrientation.Top => " e-tab-top",
                    _ => " e-tab-top",
                });
                if (Disabled)
                {
                    _ = classes.Append(" e-tab-disabled-root");
                }
                if (_isRtl)
                {
                    _ = classes.Append(" e-tab-rtl");
                }
                if (!string.IsNullOrWhiteSpace(CssClass))
                {
                    _ = classes.Append(' ').Append(CssClass);
                }
                return classes.ToString();
            }
        }

        /// <summary>Gets the orientation in use: an undefined value is treated as <see cref="TabOrientation.Top"/>.</summary>
        internal TabOrientation EffectiveOrientation => Enum.IsDefined(Orientation) ? Orientation : TabOrientation.Top;

        /// <summary>Gets a value indicating whether the headers form a vertical list (Left or Right).</summary>
        internal bool IsVertical => EffectiveOrientation is TabOrientation.Left or TabOrientation.Right;

        private string? RootStyle
        {
            get
            {
                string? width = string.IsNullOrWhiteSpace(Width) ? null : "width:" + Width + ";";
                string? height = string.IsNullOrWhiteSpace(Height) ? null : "height:" + Height + ";";
                return width is null && height is null ? null : width + height;
            }
        }

        private string ItemWrapClass(TabEntry entry, bool selected)
        {
            StringBuilder classes = new("e-tab-item-wrap");
            if (selected)
            {
                _ = classes.Append(" e-tab-item-wrap-active");
            }
            if (HasTabActions(entry))
            {
                _ = classes.Append(" e-tab-item-wrap-has-actions");
            }
            if (IsOverflowed(entry.Key))
            {
                _ = classes.Append(" e-tab-overflowed");
            }
            if (_dropKey == entry.Key && _dragKey is not null && _dragKey != entry.Key)
            {
                _ = classes.Append(IsValidDrop(entry) ? " e-tab-drop-target" : " e-tab-drop-invalid");
            }
            if (_dragKey == entry.Key)
            {
                _ = classes.Append(" e-tab-dragging");
            }
            return classes.ToString();
        }

        private string TabClass(TabEntry entry, bool selected)
        {
            StringBuilder classes = new("e-tab-item");
            if (selected)
            {
                _ = classes.Append(" e-tab-active");
            }
            if (entry.Disabled || Disabled)
            {
                _ = classes.Append(" e-tab-disabled");
            }
            if (IsPinned(entry))
            {
                _ = classes.Append(" e-tab-pinned");
            }
            if (!string.IsNullOrWhiteSpace(entry.CssClass))
            {
                _ = classes.Append(' ').Append(entry.CssClass);
            }
            return classes.ToString();
        }

        private string OrderStyle(int position, int slot)
        {
            string index = ((position * 2) + slot).ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (IsVertical)
            {
                // A vertical strip has one row per tab: the tab in column 1 and its actions in column 2.
                string row = (position + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
                return "order:" + index + ";grid-row:" + row + ";grid-column:" + (slot + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            string column = ((position * 2) + slot + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return "order:" + index + ";grid-column:" + column;
        }

        private string? StripStyle => View.Count == 0
            ? null
            : IsVertical
                ? "grid-template-columns:auto auto;grid-template-rows:repeat(" + View.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",auto)"
                : "grid-template-columns:repeat(" + (View.Count * 2).ToString(System.Globalization.CultureInfo.InvariantCulture) + ",auto)";

        private static Dictionary<string, object> ControlAttributes(string label, string testId)
        {
            return new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["aria-label"] = label,
                ["title"] = label,
                ["data-testid"] = testId,
            };
        }

        private bool HasTabActions(TabEntry entry)
        {
            return (AllowPin && !entry.Disabled && !Disabled) || IsClosable(entry);
        }

        private string ActionWrapClass(TabEntry entry, bool selected)
        {
            StringBuilder classes = new("e-tab-action-wrap");
            if (selected)
            {
                _ = classes.Append(" e-tab-action-wrap-active");
            }
            if (IsOverflowed(entry.Key))
            {
                _ = classes.Append(" e-tab-overflowed");
            }
            return classes.ToString();
        }

        // Close and pin sit outside the tablist, so aria-describedby names the tab they act on.
        private Dictionary<string, object> TabActionAttributes(TabEntry entry, string label, string testId)
        {
            Dictionary<string, object> attributes = ControlAttributes(label, testId);
            attributes["aria-describedby"] = TabId(entry);
            return attributes;
        }

        private Dictionary<string, object> PinAttributes(TabEntry entry, bool pinned)
        {
            Dictionary<string, object> attributes = TabActionAttributes(
                entry,
                pinned ? Format("Tab_Unpin", "Unpin {0}", entry.HeaderText) : Format("Tab_Pin", "Pin {0}", entry.HeaderText),
                "tab-pin");
            attributes["aria-pressed"] = pinned ? "true" : "false";
            return attributes;
        }

        private Dictionary<string, object> OverflowTriggerAttributes()
        {
            Dictionary<string, object> attributes = ControlAttributes(GetString("Tab_MoreTabs", "More tabs"), "tab-overflow");
            attributes["aria-haspopup"] = "menu";
            attributes["aria-expanded"] = _menuKind == MenuKind.Overflow ? "true" : "false";
            attributes["aria-controls"] = MenuId;
            attributes["onkeydown"] = Microsoft.AspNetCore.Components.EventCallback.Factory.Create<Microsoft.AspNetCore.Components.Web.KeyboardEventArgs>(this, OnOverflowTriggerKeyDown);
            return attributes;
        }
    }
}
