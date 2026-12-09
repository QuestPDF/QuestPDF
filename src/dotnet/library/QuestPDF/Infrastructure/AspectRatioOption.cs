using QuestPDF.Fluent;

namespace QuestPDF.Infrastructure
{
    public enum AspectRatioOption
    {
        /// <summary>
        /// Adjusts content to occupy the full width available.
        /// </summary>
        /// <remarks>
        /// Used as the default setting in the library.
        /// </remarks>
        FitWidth,
        
        /// <summary>
        /// Adjusts content to fill the available height.
        /// </summary>
        /// <remarks>
        /// Often used with height-constraining elements such as: <see cref="ConstrainedExtensions.Height(IContainer, float)">Height</see>, <see cref="ConstrainedExtensions.MaxHeight(IContainer, float)">MaxHeight</see>, etc.
        /// </remarks>
        FitHeight,
        
        /// <summary>
        /// Adjusts content to fill the available area while maintaining its aspect ratio. This may result in the content fully occupying either the width or height, depending on its dimensions.
        /// </summary>
        /// <remarks>
        /// Often used with constraining elements such as: <see cref="ConstrainedExtensions.Width(IContainer, float)">Width</see>, <see cref="ConstrainedExtensions.MaxWidth(IContainer, float)">MaxWidth</see>, <see cref="ConstrainedExtensions.Height(IContainer, float)">Height</see>, <see cref="ConstrainedExtensions.MaxHeight(IContainer, float)">MaxHeight</see>, etc.
        /// Previously named <c>FitArea</c>.
        /// </remarks>
        Contain,

        /// <summary>
        /// Renamed to <see cref="Contain" />, which works the same way.
        /// </summary>
        [System.Obsolete("This option has been renamed since version 2026.12. Please use the Contain option.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        FitArea = Contain
    }
}