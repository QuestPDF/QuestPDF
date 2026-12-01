namespace QuestPDF.LayoutTests;

public class ShowIfTests
{
    [Test]
    public void Scenario()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                // the footer is nested inside the header's content: the content shares its width with the footer,
                // and the header is as wide as the widest of all three parts
                content
                    .RepeatingHeader(header => header.ShowIf(c => c.PageNumber % 2 == 0).Mock("header").Size(80, 20))
                    .RepeatingFooter(footer => footer.ShowIf(c => c.PageNumber % 3 == 0).Mock("footer").Size(90, 30))
                    .Mock("content")
                    .ContinuousBlock(70, 460);
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(70, 100)
                    .Content(page =>
                    {
                        page.Mock("content").Position(0, 0).Size(70, 100);
                    });
                
                document
                    .Page()
                    .RequiredAreaSize(80, 100)
                    .Content(page =>
                    {
                        page.Mock("header").Position(0, 0).Size(80, 20);
                        page.Mock("content").Position(0, 20).Size(70, 80);
                    });
                
                document
                    .Page()
                    .RequiredAreaSize(90, 100)
                    .Content(page =>
                    {
                        page.Mock("content").Position(0, 0).Size(90, 70);
                        page.Mock("footer").Position(0, 70).Size(90, 30);
                    });
                
                document
                    .Page()
                    .RequiredAreaSize(80, 100)
                    .Content(page =>
                    {
                        page.Mock("header").Position(0, 0).Size(80, 20);
                        page.Mock("content").Position(0, 20).Size(70, 80);
                    });
                
                document
                    .Page()
                    .RequiredAreaSize(70, 100)
                    .Content(page =>
                    {
                        page.Mock("content").Position(0, 0).Size(70, 100);
                    });
                
                document
                    .Page()
                    .RequiredAreaSize(90, 80)
                    .Content(page =>
                    {
                        page.Mock("header").Position(0, 0).Size(90, 20);
                        page.Mock("content").Position(0, 20).Size(90, 30);
                        page.Mock("footer").Position(0, 50).Size(90, 30);
                    });
            });
    }
}