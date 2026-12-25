using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Elements;
using QuestPDF.Elements.Table;
using QuestPDF.Infrastructure;

namespace QuestPDF.Fluent
{
    /// <summary>
    /// Defines the table columns and the width of each one, one call per column, from the first column to the last.
    /// </summary>
    public sealed class TableColumnsDescriptor
    {
        internal List<TableColumnDefinition> Columns { get; } = new();
        
        internal TableColumnsDescriptor()
        {
            
        }
        
        /// <summary>
        /// Defines a column with a fixed width.
        /// </summary>
        /// <param name="width">The length in points. To use another unit, convert the number, for example <c>2.Cm()</c>, <c>5.Mm()</c> or <c>0.5.Inch()</c>.</param>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.remarks"]/*' />
        public void Fixed(float width)
        {
            if (width < 0)
                throw new ArgumentOutOfRangeException(nameof(width), "The fixed column width cannot be negative.");
            
            Columns.Add(new TableColumnDefinition(constantSize: width, relativeSize: 0));
        }
        
        /// <summary>
        /// Defines a column that takes a share of the width left by fixed columns, in proportion to its weight.
        /// <a href="https://www.questpdf.com/api-reference/table/basics.html#columns-definition">Learn more</a>
        /// </summary>
        /// <example>
        /// For a table 100 points wide with three columns: a flex column of weight 1, a flex column of weight 5, and a fixed column of 10 points, they will span 15 points, 75 points, and 10 points respectively.
        /// </example>
        /// <param name="weight">Decides how the width left by fixed columns is shared between flex columns. A column of weight 2 is twice as wide as a column of weight 1.</param>
        public void Flex(float weight = 1)
        {
            if (weight <= 0)
                throw new ArgumentOutOfRangeException(nameof(weight), "Flex column weight must be greater than zero.");
            
            Columns.Add(new TableColumnDefinition(constantSize: 0, relativeSize: weight));
        }
    }
    
    [Obsolete("This class has been deprecated since version 2026.12, together with the ColumnsDefinition method. Please use the Columns method instead.")]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public sealed class TableColumnsDefinitionDescriptor
    {
        internal List<TableColumnDefinition> Columns { get; } = new();
        
        internal TableColumnsDefinitionDescriptor()
        {
            
        }
        
        /// <summary>
        /// Defines a column of constant size that occupies the specified horizontal space.
        /// </summary>
        /// <returns>The container of the newly created column.</returns>
        [Obsolete("This method has been renamed since version 2026.12. Please use the Fixed method inside the Columns method, with a value in points, for example: columns.Fixed(50) or columns.Fixed(2.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void ConstantColumn(float width, Unit unit = Unit.Point)
        {
            if (width <= 0)
                throw new ArgumentOutOfRangeException(nameof(width), "Constant column width must be greater than zero.");

            ComplexColumn(constantWidth: width.ToPoints(unit));
        }
        
        /// <summary>
        /// Defines a column with a relative size that adjusts its width in relation to other relative columns.
        /// <a href="https://www.questpdf.com/api-reference/table/basics.html#columns-definition">Learn more</a>
        /// </summary>
        /// <example>
        /// For a table 100 points wide with three columns: a relative size of 1, a relative size of 5, and a constant size of 10 points, they will span 15 points, 75 points, and 10 points respectively.
        /// </example>
        /// <returns>The container for the newly defined column.</returns>
        [Obsolete("This method has been renamed since version 2026.12. Please use the Flex method inside the Columns method, for example: columns.Flex() or columns.Flex(2).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void RelativeColumn(float width = 1)
        {
            if (width <= 0)
                throw new ArgumentOutOfRangeException(nameof(width), "Relative column width must be greater than zero.");
            
            ComplexColumn(relativeWidth: width);
        }
        
        private void ComplexColumn(float constantWidth = 0, float relativeWidth = 0)
        {
            var columnDefinition = new TableColumnDefinition(constantWidth, relativeWidth);
            Columns.Add(columnDefinition);
        }
    }

    public sealed class TableCellDescriptor
    {
        private ICollection<TableCell> Cells { get; }

        internal TableCellDescriptor(ICollection<TableCell> cells)
        {
            Cells = cells;
        }
        
        /// <summary>
        /// Inserts a new item into the table element.
        /// </summary>
        /// <returns>The container for the newly inserted cell. Provides options to adjust the cell's position, size, and content.</returns>
        public ITableCellContainer Cell()
        {
            var cell = new TableCell();
            Cells.Add(cell);
            return cell;
        }
    }
    
    public sealed class TableDescriptor
    {
        private Table HeaderTable { get; } = new();
        private Table ContentTable { get; } = new();
        private Table FooterTable { get; } = new();

        internal TableDescriptor()
        {
            
        }
        
        /// <summary>
        /// Defines the table columns: how many there are, in which order, and how wide each one is. Every table needs this call.
        /// <a href="https://www.questpdf.com/api-reference/table/basics.html#columns-definition">Learn more</a>
        /// </summary>
        /// <remarks>
        /// This configuration affects both the main content as well as the header and footer sections.
        /// </remarks>
        /// <example>
        /// <c>table.Columns(columns => { columns.Fixed(50); columns.Flex(); });</c>
        /// </example>
        /// <param name="handler">Handler that adds the table columns, one call per column, from the first column to the last.</param>
        public void Columns(Action<TableColumnsDescriptor> handler)
        {
            ThrowIfColumnsAreAlreadyDefined();
            
            var descriptor = new TableColumnsDescriptor();
            handler(descriptor);
            
            SetColumns(descriptor.Columns);
        }
        
        /// <inheritdoc cref="Columns" />
        [Obsolete("This method has been renamed since version 2026.12. Please use the Columns method. Inside it, use the Fixed method in place of ConstantColumn, and the Flex method in place of RelativeColumn.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void ColumnsDefinition(Action<TableColumnsDefinitionDescriptor> handler)
        {
            ThrowIfColumnsAreAlreadyDefined();
            
            var descriptor = new TableColumnsDefinitionDescriptor();
            handler(descriptor);

            SetColumns(descriptor.Columns);
        }
        
        private void ThrowIfColumnsAreAlreadyDefined()
        {
            if (ContentTable.Columns.Any())
                throw new DocumentComposeException("Table columns have already been defined. Please call the 'Table.Columns' method only once.");
        }
        
        private void SetColumns(List<TableColumnDefinition> columns)
        {
            HeaderTable.Columns = columns;
            ContentTable.Columns = columns;
            FooterTable.Columns = columns;
        }
        
        /// <summary>
        /// Adjusts rendering algorithm to better handle complex table structures, especially those spanning multiple pages. 
        /// This applies a unique rule to the final cells in each column, ensuring they stretch to fill the table's bottom edge.
        /// Such an approach can enhance your table's visual appeal.
        /// </summary>
        public void ExtendLastCellsToTableBottom()
        {
            ContentTable.ExtendLastCellsToTableBottom = true;
        }
        
        /// <summary>
        /// Specifies a table header that appears on each page, positioned above the main content.
        /// The cell placement and dimensions in this header are distinct from those in the main content.
        /// <a href="https://www.questpdf.com/api-reference/table/header-and-footer.html">Learn more</a>
        /// </summary>
        /// <param name="handler">Handler for configuring the header cells.</param>
        public void Header(Action<TableCellDescriptor> handler)
        {
            if (HeaderTable.Cells.Any())
                throw new DocumentComposeException("The 'Table.Header' layer has already been defined. Please call this method only once.");
            
            var descriptor = new TableCellDescriptor(HeaderTable.Cells);
            handler(descriptor);
        }
        
        /// <summary>
        /// Specifies a table footer that appears on each page, positioned below the main content.
        /// The placement and dimensions of cells within this footer are distinct from the main content.
        /// <a href="https://www.questpdf.com/api-reference/table/header-and-footer.html">Learn more</a>
        /// </summary>
        public void Footer(Action<TableCellDescriptor> handler)
        {
            if (FooterTable.Cells.Any())
                throw new DocumentComposeException("The 'Table.Footer' layer has already been defined. Please call this method only once.");
            
            var descriptor = new TableCellDescriptor(FooterTable.Cells);
            handler(descriptor);
        }
        
        /// <summary>
        /// Inserts a new item into the table element.
        /// </summary>
        /// <returns>The container for the newly inserted cell, enabling customization of its position, size, and content.</returns>
        public ITableCellContainer Cell()
        {
            var cell = new TableCell();
            ContentTable.Cells.Add(cell);
            return cell;
        }

        internal IElement CreateElement()
        {
            var container = new Container();

            var hasHeader = HeaderTable.Cells.Any();
            var hasFooter = FooterTable.Cells.Any();
            
            ConfigureTable(HeaderTable, Table.TablePartType.Header);
            ConfigureTable(ContentTable, Table.TablePartType.Body);
            ConfigureTable(FooterTable, Table.TablePartType.Footer);
            
            var tableRequiresAdvancedHeaderTagging = Table.DoesTableBodyRequireExtendedHeaderTagging(HeaderTable.Cells, ContentTable.Cells);
            HeaderTable.TableRequiresAdvancedHeaderTagging = tableRequiresAdvancedHeaderTagging;
            ContentTable.TableRequiresAdvancedHeaderTagging = tableRequiresAdvancedHeaderTagging;
            ContentTable.HeaderCells = HeaderTable.Cells;
            
            container
                .RepeatingHeader(header => header.ShowIf(hasHeader).Element(HeaderTable))
                .RepeatingFooter(footer => footer.ShowIf(hasFooter).Element(FooterTable))
                .ShowIf(ContentTable.Cells.Any())
                .Element(ContentTable);

            return container;
            
            void ConfigureTable(Table table, Table.TablePartType tablePartType)
            {
                if (!table.Columns.Any())
                    throw new DocumentComposeException($"Table should have at least one column. Please call the '{nameof(Columns)}' method to define columns.");
            
                table.PlanCellPositions();
                table.ValidateCellPositions();
                
                table.PartType = tablePartType;
            }
        }
    }
    
    public static class TableExtensions
    {
        /// <summary>
        /// <para>Renders a set of items utilizing the table layout algorithm.</para>
        /// <para>
        /// Items may be auto-placed based on the order they're called or can have assigned specific column and row positions. Cells can also span multiple columns and/or rows.
        /// </para>
        /// </summary>
        /// <param name="handler">Handler to define the table content.</param>
        public static void Table(this IContainer element, Action<TableDescriptor> handler)
        {
            var descriptor = new TableDescriptor();
            handler(descriptor);
            element.Element(descriptor.CreateElement());
        }
    }

    public static class TableCellExtensions
    {
        /// <summary>
        /// Specifies the column position (horizontal axis) of the cell.
        /// <a href="https://www.questpdf.com/api-reference/table/basics.html">Learn more</a>
        /// </summary>
        /// <param name="value">Columns are numbered starting with 1. Values smaller than 1 are not allowed. To let the table choose the column, do not call this method.</param>
        public static ITableCellContainer Column(this ITableCellContainer tableCellContainer, int value)
        {
            if (value < 1)
                throw new ArgumentOutOfRangeException(nameof(value), "The cell column position must be 1 or greater. Columns are numbered starting with 1. To let the table choose the column, do not call the Column method.");
            
            if (tableCellContainer is TableCell tableCell)
                tableCell.Column = value;

            return tableCellContainer;
        }
        
        /// <summary>
        /// Defines the number of columns a cell spans in the horizontal axis.
        /// <a href="https://www.questpdf.com/api-reference/table/basics.html#manual-cell-placement">Learn more</a>
        /// </summary>
        /// <remarks>
        /// Useful when creating complex layouts.
        /// </remarks>
        /// <param name="value">The number of columns, at least 1. A cell spans one column when this method is not called.</param>
        public static ITableCellContainer ColumnSpan(this ITableCellContainer tableCellContainer, int value)
        {
            if (value < 1)
                throw new ArgumentOutOfRangeException(nameof(value), "The cell column span must be 1 or greater. A cell spans at least one column.");

            if (tableCellContainer is TableCell tableCell)
                tableCell.ColumnSpan = value;

            return tableCellContainer;
        }
        
        /// <summary>
        /// Specifies the row position (vertical axis) of the cell.
        /// <a href="https://www.questpdf.com/api-reference/table/basics.html">Learn more</a>
        /// </summary>
        /// <param name="value">Rows are numbered starting with 1. Values smaller than 1 are not allowed. To let the table choose the row, do not call this method.</param>
        public static ITableCellContainer Row(this ITableCellContainer tableCellContainer, int value)
        {
            if (value < 1)
                throw new ArgumentOutOfRangeException(nameof(value), "The cell row position must be 1 or greater. Rows are numbered starting with 1. To let the table choose the row, do not call the Row method.");
            
            if (tableCellContainer is TableCell tableCell)
                tableCell.Row = value;

            return tableCellContainer;
        }
        
        /// <summary>
        /// Defines the number of rows a cell spans in the vertical axis.
        /// <a href="https://www.questpdf.com/api-reference/table/basics.html#manual-cell-placement">Learn more</a>
        /// </summary>
        /// <remarks>
        /// Useful when creating complex layouts.
        /// </remarks>
        /// <param name="value">The number of rows, at least 1. A cell spans one row when this method is not called.</param>
        public static ITableCellContainer RowSpan(this ITableCellContainer tableCellContainer, int value)
        {
            if (value < 1)
                throw new ArgumentOutOfRangeException(nameof(value), "The cell row span must be 1 or greater. A cell spans at least one row.");

            if (tableCellContainer is TableCell tableCell)
                tableCell.RowSpan = value;

            return tableCellContainer;
        }

        #region Obsolete overloads that accept unsigned integers

        private const string UnsignedIntegerOverloadObsoleteMessage = "This overload has been deprecated since version 2026.12. Please pass the value as an int, for example Row(2). If the value is stored in a variable of the uint type, convert it first, for example Row((int)value).";

        // values that do not fit in the int type are far beyond any real table size, so they are limited to the largest supported value
        private static int ToSupportedTableIndex(uint value) => (int)Math.Min(value, int.MaxValue);

        [Obsolete(UnsignedIntegerOverloadObsoleteMessage)]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static ITableCellContainer Column(this ITableCellContainer tableCellContainer, uint value)
        {
            return tableCellContainer.Column(ToSupportedTableIndex(value));
        }

        [Obsolete(UnsignedIntegerOverloadObsoleteMessage)]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static ITableCellContainer ColumnSpan(this ITableCellContainer tableCellContainer, uint value)
        {
            return tableCellContainer.ColumnSpan(ToSupportedTableIndex(value));
        }

        [Obsolete(UnsignedIntegerOverloadObsoleteMessage)]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static ITableCellContainer Row(this ITableCellContainer tableCellContainer, uint value)
        {
            return tableCellContainer.Row(ToSupportedTableIndex(value));
        }

        [Obsolete(UnsignedIntegerOverloadObsoleteMessage)]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static ITableCellContainer RowSpan(this ITableCellContainer tableCellContainer, uint value)
        {
            return tableCellContainer.RowSpan(ToSupportedTableIndex(value));
        }

        #endregion

        [Obsolete("This method has been deprecated since version 2026.8. Please use the SemanticHorizontalHeader method instead.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static ITableCellContainer AsSemanticHorizontalHeader(this ITableCellContainer tableCellContainer)
        {
            if (tableCellContainer is TableCell tableCell)
                tableCell.IsSemanticHorizontalHeader = true;

            return tableCellContainer;
        }
        
        /// <summary>
        /// Marks the specified table cell as a semantic horizontal header.
        /// This allows assistive technologies to recognize the cell as a header, improving accessibility and semantic structure.
        /// </summary>
        public static ITableCellContainer SemanticHorizontalHeader(this ITableCellContainer tableCellContainer)
        {
            if (tableCellContainer is TableCell tableCell)
                tableCell.IsSemanticHorizontalHeader = true;

            return tableCellContainer;
        }
    }
}