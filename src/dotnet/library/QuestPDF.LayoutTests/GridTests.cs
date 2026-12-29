namespace QuestPDF.LayoutTests;

public class GridTests
{
    [TestCase(12, 0, 120)]
    [TestCase(11, 5, 110)]
    [TestCase(10, 10, 100)]
    [TestCase(9, 15, 90)]
    [TestCase(1, 55, 10)]
    public void CenteredItemHasTheWidthOfItsColumns(int columns, float expectedOffset, float expectedWidth)
    {
        LayoutTest
            .HavingSpaceOfSize(120, 100)
            .ForContent(content =>
            {
#pragma warning disable CS0618
                content.Shrink().Grid(grid =>
                {
                    grid.Columns(12);
                    grid.AlignCenter();
                    
                    grid.Item(columns).Mock("a").Height(30);
                });
#pragma warning restore CS0618
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(120, 30)
                    .Content(page =>
                    {
                        page.Mock("a").Position(expectedOffset, 0).Size(expectedWidth, 30);
                    });
            });
    }
}
