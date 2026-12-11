using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfAppBar
    {
        #region Events

        /// <summary>
        /// Raised when the back button is activated.
        /// </summary>
        /// <value>An <see cref="EventCallback{TValue}"/> of <see cref="MouseEventArgs"/>. The bar does not navigate.</value>
        [Parameter]
        public EventCallback<MouseEventArgs> OnBack { get; set; }

        /// <summary>
        /// Raised once after the first interactive render, when the host has its classes and the children are projected.
        /// </summary>
        /// <value>An <see cref="EventCallback{TValue}"/> of <see cref="object"/>. The argument is <see langword="null"/>.</value>
        /// <remarks>Later renders do not raise it. It is not raised during prerendering or static server rendering.</remarks>
        [Parameter]
        public EventCallback<object> Created { get; set; }

        /// <summary>
        /// Raised once when the component is disposed, before its scroll listener, contextual registration and script references are released.
        /// </summary>
        /// <value>An <see cref="EventCallback{TValue}"/> of <see cref="object"/>. The argument is <see langword="null"/>.</value>
        /// <remarks>Raised only when <see cref="Created"/> was raised. A second dispose raises nothing.</remarks>
        [Parameter]
        public EventCallback<object> Destroyed { get; set; }

        #endregion
    }
}
