namespace QuestPDF.LayoutTests;

public class AspectRatioTests
{
    #region Sizing

    [Test]
    public void TakesTheEntireWidthByDefault()
    {
        LayoutTest
            .HavingSpaceOfSize(400, 300)
            .ForContent(content =>
            {
                content
                    .AspectRatio(2)
                    .Mock("a")
                    .SolidBlock();
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(400, 200)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(400, 200);
                    });
            });
    }

    [Test]
    public void FitHeightTakesTheEntireHeight()
    {
        LayoutTest
            .HavingSpaceOfSize(400, 300)
            .ForContent(content =>
            {
                content
                    .Height(100)
                    .AspectRatio(2, AspectRatioOption.FitHeight)
                    .Mock("a")
                    .SolidBlock();
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(200, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(200, 100);
                    });
            });
    }

    [Test]
    public void ContainFitsTheHeightOfWideArea()
    {
        LayoutTest
            .HavingSpaceOfSize(400, 100)
            .ForContent(content =>
            {
                content
                    .AspectRatio(2, AspectRatioOption.Contain)
                    .Mock("a")
                    .SolidBlock();
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(200, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(200, 100);
                    });
            });
    }

    [Test]
    public void ContainFitsTheWidthOfTallArea()
    {
        LayoutTest
            .HavingSpaceOfSize(200, 300)
            .ForContent(content =>
            {
                content
                    .AspectRatio(2, AspectRatioOption.Contain)
                    .Mock("a")
                    .SolidBlock();
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(200, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(200, 100);
                    });
            });
    }

    [Test]
    public void BoxWithoutContentTakesItsSize()
    {
        // for example, a box that only has a background
        LayoutTest
            .HavingSpaceOfSize(400, 300)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().AspectRatio(4);
                    column.Item().Mock("a").SolidBlock(400, 50);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(400, 150)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 100).Size(400, 50);
                    });
            });
    }

    [Test]
    public void BoxWithHiddenContentTakesNoSpace()
    {
        // the 400x400 box would not fit on the page
        LayoutTest
            .HavingSpaceOfSize(400, 300)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().AspectRatio(1).ShowIf(_ => false).Mock("hidden").SolidBlock();
                    column.Item().Mock("a").SolidBlock(400, 50);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(400, 50)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(400, 50);
                    });
            });
    }

    #endregion

    #region Placement

    [Test]
    public void AlignCenterAndAlignMiddleCenterTheBox()
    {
        LayoutTest
            .HavingSpaceOfSize(400, 400)
            .ForContent(content =>
            {
                content
                    .AlignCenter()
                    .AlignMiddle()
                    .AspectRatio(2)
                    .Mock("a")
                    .SolidBlock();
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(400, 200)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 100).Size(400, 200);
                    });
            });
    }

    [Test]
    public void ContentDirectionFromRightToLeftPlacesTheBoxOnTheRight()
    {
        LayoutTest
            .HavingSpaceOfSize(400, 100)
            .ForContent(content =>
            {
                content
                    .ContentDirectionFromRightToLeft()
                    .AspectRatio(2, AspectRatioOption.FitHeight)
                    .Mock("a")
                    .SolidBlock();
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(200, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(200, 0).Size(200, 100);
                    });
            });
    }

    [Test]
    public void ContentDirectionFromRightToLeftDoesNotShiftFollowingContent()
    {
        LayoutTest
            .HavingSpaceOfSize(400, 300)
            .ForContent(content =>
            {
                content.ContentDirectionFromRightToLeft().Column(column =>
                {
                    column.Item().Height(100).AspectRatio(2, AspectRatioOption.FitHeight);
                    column.Item().Mock("a").SolidBlock(400, 50);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(400, 150)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 100).Size(400, 50);
                    });
            });
    }

    #endregion

    #region Not enough space

    [Test]
    public void MovesToNextPageWhenRemainingSpaceIsTooShort()
    {
        LayoutTest
            .HavingSpaceOfSize(400, 300)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().Mock("a").SolidBlock(400, 250);
                    column.Item().AspectRatio(4).Mock("b").SolidBlock();
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(400, 250)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(400, 250);
                    });

                document
                    .Page()
                    .RequiredAreaSize(400, 100)
                    .Content(page =>
                    {
                        page.Mock("b").Position(0, 0).Size(400, 100);
                    });
            });
    }

    [Test]
    public void ContainedBoxMovesToNextPageWhenNoHeightIsLeft()
    {
        // for example, a box that only has a background
        LayoutTest
            .HavingSpaceOfSize(400, 300)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().Mock("a").SolidBlock(400, 300);
                    column.Item().AspectRatio(4, AspectRatioOption.Contain);
                    column.Item().Mock("b").SolidBlock(400, 50);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(400, 300)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(400, 300);
                    });

                document
                    .Page()
                    .RequiredAreaSize(400, 150)
                    .Content(page =>
                    {
                        page.Mock("b").Position(0, 100).Size(400, 50);
                    });
            });
    }

    [Test]
    public void BoxInRowItemWithoutWidthThrowsLayoutException()
    {
        // the constant item takes the entire width, so the box would be drawn invisibly
        LayoutTest
            .HavingSpaceOfSize(200, 300)
            .ForContent(content =>
            {
                content.Row(row =>
                {
                    row.FixedItem(200).Mock("a").SolidBlock(200, 50);
                    row.FlexItem().AspectRatio(4);
                });
            })
            .ExpectLayoutException("The available space is zero.");
    }

    [Test]
    public void FixedHeightTooShortForEntireWidthThrowsLayoutException()
    {
        // the box needs 400x200
        LayoutTest
            .HavingSpaceOfSize(400, 300)
            .ForContent(content => content.Height(100).AspectRatio(2).SolidBlock())
            .ExpectLayoutException("To preserve the target aspect ratio, the content requires more vertical space than available.");
    }

    [Test]
    public void FitHeightTooWideForAvailableSpaceThrowsLayoutException()
    {
        // the box needs 400x200
        LayoutTest
            .HavingSpaceOfSize(300, 200)
            .ForContent(content => content.AspectRatio(2, AspectRatioOption.FitHeight).SolidBlock())
            .ExpectLayoutException("To preserve the target aspect ratio, the content requires more horizontal space than available.");
    }

    #endregion

    #region Content

    [Test]
    public void ContentSpanningMultiplePagesKeepsTheBoxSizeOnEachPage()
    {
        LayoutTest
            .HavingSpaceOfSize(200, 300)
            .ForContent(content =>
            {
                content
                    .AspectRatio(2)
                    .Mock("a")
                    .ContinuousBlock(200, 250);
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(200, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(200, 100);
                    });

                document
                    .Page()
                    .RequiredAreaSize(200, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(200, 100);
                    });

                document
                    .Page()
                    .RequiredAreaSize(200, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(200, 100);
                    });
            });
    }

    [Test]
    public void ContentTallerThanTheBoxThrowsLayoutException()
    {
        // the box is 400x100
        LayoutTest
            .HavingSpaceOfSize(400, 300)
            .ForContent(content => content.AspectRatio(4).SolidBlock(400, 150))
            .ExpectLayoutException("The content requires more vertical space than available.");
    }

    #endregion
}
