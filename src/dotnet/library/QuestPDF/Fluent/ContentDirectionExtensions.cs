using System;
using System.Diagnostics.CodeAnalysis;
using QuestPDF.Elements;
using QuestPDF.Infrastructure;

namespace QuestPDF.Fluent
{
    public static class ContentDirectionExtensions
    {
        internal static IContainer ContentDirection(this IContainer element, ContentDirection direction)
        {
            return element.Element(new ContentDirectionSetter
            {
                ContentDirection = direction
            });
        }
        
        /// <summary>
        /// Sets the left-to-right (LTR) direction for its entire content.
        /// <a href="https://www.questpdf.com/api-reference/content-direction.html">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="contentDirection.ltr.remarks"]/*' />
        public static IContainer ContentDirectionFromLeftToRight(this IContainer element)
        {
            return element.ContentDirection(Infrastructure.ContentDirection.LeftToRight);
        }
        
        /// <summary>
        /// Sets the right-to-left (RTL) direction for its entire content.
        /// <a href="https://www.questpdf.com/api-reference/content-direction.html">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="contentDirection.rtl.remarks"]/*' />
        public static IContainer ContentDirectionFromRightToLeft(this IContainer element)
        {
            return element.ContentDirection(Infrastructure.ContentDirection.RightToLeft);
        }

        #region Obsolete

        [Obsolete("This method has been renamed since version 2026.12. Please use the ContentDirectionFromLeftToRight method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer ContentFromLeftToRight(this IContainer element)
        {
            return element.ContentDirectionFromLeftToRight();
        }

        [Obsolete("This method has been renamed since version 2026.12. Please use the ContentDirectionFromRightToLeft method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer ContentFromRightToLeft(this IContainer element)
        {
            return element.ContentDirectionFromRightToLeft();
        }

        #endregion
    }
}