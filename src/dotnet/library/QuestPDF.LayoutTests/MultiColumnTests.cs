using QuestPDF.Elements;
using QuestPDF.Helpers;

namespace QuestPDF.LayoutTests;

public class MultiColumnTests
{
    [Test]
    public void DynamicComponent()
    {
        LayoutTest
            .HavingSpaceOfSize(400, 200)
            .ForContent(content =>
            {
                content
                    .Shrink()
                    .MultiColumn(column =>
                    {
                        column.Content()
                            .Mock("dynamic")
                            .Dynamic(new CounterComponent());
                    });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(400, 50)
                    .Content(page =>
                    {
                        page.Mock("dynamic")
                            .Position(0, 0)
                            .Size(200, 50)
                            .State(new DynamicHost.DynamicState()
                            {
                                IsRendered = false,
                                RenderCount = 1,
                                ChildState = 2
                            });
                        
                        page.Mock("dynamic")
                            .Position(200, 0)
                            .Size(200, 50)
                            .State(new DynamicHost.DynamicState()
                            {
                                IsRendered = false,
                                RenderCount = 2,
                                ChildState = 3
                            });
                    });
                
                document
                    .Page()
                    .RequiredAreaSize(400, 50)
                    .Content(page =>
                    {
                        page.Mock("dynamic")
                            .Position(0, 0)
                            .Size(200, 50)
                            .State(new DynamicHost.DynamicState()
                            {
                                IsRendered = false,
                                RenderCount = 3,
                                ChildState = 4
                            });
                        
                        page.Mock("dynamic")
                            .Position(200, 0)
                            .Size(200, 50)
                            .State(new DynamicHost.DynamicState()
                            {
                                IsRendered = false,
                                RenderCount = 4,
                                ChildState = 5
                            });
                    });
                
                document
                    .Page()
                    .RequiredAreaSize(400, 50)
                    .Content(page =>
                    {
                        page.Mock("dynamic")
                            .Position(0, 0)
                            .Size(200, 50)
                            .State(new DynamicHost.DynamicState()
                            {
                                IsRendered = true,
                                RenderCount = 5,
                                ChildState = 6
                            });
                    });
            });
    }
    
    [Test]
    public void ContentThatDoesNotFitIsNotDrawn([Values] bool balanceHeight)
    {
        // the text is never measured, because its parent does not fit
        LayoutTest
            .HavingSpaceOfSize(400, 200)
            .ForContent(content =>
            {
                content.MultiColumn(column =>
                {
                    column.BalanceHeight(balanceHeight);
                    column.Content().Width(300).Text("Too wide");
                });
            })
            .ExpectLayoutException("The available horizontal space is less than the minimum width.");
    }
    
    [Test]
    public void ContentThatDoesNotFitInFurtherColumnIsNotDrawn([Values] bool balanceHeight)
    {
        LayoutTest
            .HavingSpaceOfSize(400, 200)
            .ForContent(content =>
            {
                content.MultiColumn(column =>
                {
                    column.BalanceHeight(balanceHeight);
                    
                    column.Content().Column(items =>
                    {
                        items.Item().Height(150);
                        items.Item().Width(300).Text("Too wide");
                    });
                });
            })
            .ExpectLayoutException("The available horizontal space is less than the minimum width.");
    }
    
    [Test]
    public void ContentThatCannotBeSplitIsDrawnWhenHeightIsBalanced([Values] bool showEntire)
    {
        // when looking for the smallest height, the content is also measured in areas that are too small for it
        LayoutTest
            .HavingSpaceOfSize(400, 200)
            .ForContent(content =>
            {
                content
                    .Shrink()
                    .MultiColumn(column =>
                    {
                        column.BalanceHeight();

                        var item = column.Content().Mock("a");

                        if (showEntire)
                            item.ShowEntire().Text("Text").FontSize(20).LineHeight(2.5f);
                        else
                            item.Height(50).Text("Text");
                    });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(400, 50)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(200, 50);
                    });
            });
    }
    
    public class CounterComponent : IDynamicComponent<int>
    {
        public int State { get; set; } = 1;
        
        public DynamicComponentComposeResult Compose(DynamicContext context)
        {
            var content = context.CreateElement(element =>
            {
                element
                    .Width(100)
                    .Height(50)
                    .Background(Colors.Grey.Lighten2)
                    .AlignCenter()
                    .AlignMiddle()
                    .Text($"Item {State}")
                    .SemiBold();
            });

            State++;

            return new DynamicComponentComposeResult
            {
                Content = content,
                HasMoreContent = State <= 5
            };
        }
    }
}