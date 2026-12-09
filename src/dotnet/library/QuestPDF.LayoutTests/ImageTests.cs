using QuestPDF.Helpers;

namespace QuestPDF.LayoutTests;

public class ImageTests
{
    // the placeholder keeps the proportions of the requested size
    private static readonly byte[] WideImage = Placeholders.Image(200, 100);
    private static readonly byte[] TallImage = Placeholders.Image(100, 200);
    private static readonly byte[] SquareImage = Placeholders.Image(100, 100);

    private const string WideSvg = "<svg xmlns='http://www.w3.org/2000/svg' width='200' height='100'></svg>";

    // without width and height attributes, the proportions come from the viewBox
    private const string SvgWithViewBoxOnly = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 200 100'></svg>";

    // percentage size without a viewBox: the proportions cannot be determined
    private const string SvgOfUnknownProportions = "<svg xmlns='http://www.w3.org/2000/svg' width='100%' height='100%'></svg>";

    #region Sizing

    [Test]
    public void FitWidthTakesTheEntireWidth()
    {
        LayoutTest
            .HavingSpaceOfSize(300, 300)
            .ForContent(content => content.Image(WideImage).FitWidth())
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(300, 150));
    }

    [Test]
    public void FitWidthReplacesTheDefaultOfHeightConstraint()
    {
        // with a height constraint, the image fits the height by default: 400x200 would not fit
        LayoutTest
            .HavingSpaceOfSize(300, 300)
            .ForContent(content => content.MaxHeight(200).Image(WideImage).FitWidth())
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(300, 150));
    }

    [Test]
    public void FitHeightTakesTheEntireHeight()
    {
        LayoutTest
            .HavingSpaceOfSize(300, 100)
            .ForContent(content => content.Image(WideImage).FitHeight())
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(200, 100));
    }

    [Test]
    public void ContainScalesTallImageToTheAreaHeight()
    {
        LayoutTest
            .HavingSpaceOfSize(200, 150)
            .ForContent(content => content.Image(TallImage).Contain())
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(75, 150));
    }

    [Test]
    public void ContainScalesWideImageToTheAreaWidth()
    {
        LayoutTest
            .HavingSpaceOfSize(200, 150)
            .ForContent(content => content.Image(WideImage).Contain())
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(200, 100));
    }

    [Test]
    public void SvgContainKeepsItsProportions()
    {
        LayoutTest
            .HavingSpaceOfSize(300, 100)
            .ForContent(content => content.Svg(WideSvg).Contain())
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(200, 100));
    }

    [Test]
    public void SvgFitWidthTakesTheEntireWidth()
    {
        // with a height constraint, the image fits the height by default: 400x200 would not fit
        LayoutTest
            .HavingSpaceOfSize(300, 300)
            .ForContent(content => content.MaxHeight(200).Svg(WideSvg).FitWidth())
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(300, 150));
    }

    [Test]
    public void SvgFitHeightTakesTheEntireHeight()
    {
        LayoutTest
            .HavingSpaceOfSize(300, 100)
            .ForContent(content => content.Svg(WideSvg).FitHeight())
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(200, 100));
    }

    #endregion

    #region Dynamic images

    [Test]
    public void DynamicImageTakesTheEntireAvailableSpace()
    {
        LayoutTest
            .HavingSpaceOfSize(300, 200)
            .ForContent(content => content.Image(payload => Placeholders.Image(payload.ImageSize)))
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(300, 200));
    }

    [Test]
    public void DynamicSvgTakesTheEntireAvailableSpace()
    {
        LayoutTest
            .HavingSpaceOfSize(300, 200)
            .ForContent(content => content.Svg(_ => WideSvg))
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(300, 200));
    }

    #endregion

    #region Default sizing

    [Test]
    public void ImageFitsWidthByDefault()
    {
        LayoutTest
            .HavingSpaceOfSize(300, 300)
            .ForContent(content => content.Image(WideImage))
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(300, 150));
    }

    [Test]
    public void ImageWithWidthConstraintFitsWidthByDefault()
    {
        LayoutTest
            .HavingSpaceOfSize(400, 400)
            .ForContent(content => content.Width(300).Image(WideImage))
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(300, 150));
    }

    [Test]
    public void ImageWithHeightConstraintFitsHeightByDefault()
    {
        // fitting the width would require 300x150 and would not fit within the 100 height
        LayoutTest
            .HavingSpaceOfSize(300, 300)
            .ForContent(content => content.Height(100).Image(WideImage))
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(200, 100));
    }

    [Test]
    public void TallImageWithWidthAndHeightConstraintsIsContainedByDefault()
    {
        // fitting the width would require 300x600
        LayoutTest
            .HavingSpaceOfSize(400, 400)
            .ForContent(content => content.Width(300).Height(200).Image(TallImage))
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(300, 200));
    }

    [Test]
    public void WideImageWithWidthAndHeightConstraintsIsContainedByDefault()
    {
        // fitting the height would require 400x200
        LayoutTest
            .HavingSpaceOfSize(400, 400)
            .ForContent(content => content.Width(300).Height(200).Image(WideImage))
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(300, 200));
    }

    [Test]
    public void TallImageInsideAspectRatioIsContainedByDefault()
    {
        // fitting the width would require 300x600
        LayoutTest
            .HavingSpaceOfSize(400, 400)
            .ForContent(content => content.Width(300).AspectRatio(1).Image(TallImage))
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(300, 300));
    }

    [Test]
    public void SvgInsideAspectRatioIsContainedByDefault()
    {
        // fitting the width would require 300x150
        LayoutTest
            .HavingSpaceOfSize(400, 400)
            .ForContent(content => content.Width(300).AspectRatio(3).Svg(WideSvg))
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(300, 100));
    }

    #endregion

    #region Paging

    [Test]
    public void ImageMovesToNextPageWhenRemainingSpaceIsTooSmall()
    {
        LayoutTest
            .HavingSpaceOfSize(200, 300)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().Mock("a").SolidBlock(200, 250);
                    column.Item().Image(WideImage);
                    column.Item().Mock("b").SolidBlock(200, 50);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(200, 250)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(200, 250);
                    });

                document
                    .Page()
                    .RequiredAreaSize(200, 150)
                    .Content(page =>
                    {
                        page.Mock("b").Position(0, 100).Size(200, 50);
                    });
            });
    }

    [Test]
    public void ImageWithFixedWidthMovesToNextPageInsteadOfShrinking()
    {
        // the 100-wide image is 200 tall, so it does not fit in the remaining 100
        // the mock stays above Width(100), so the image still detects its default fit from the width constraint
        LayoutTest
            .HavingSpaceOfSize(200, 300)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().Mock("a").SolidBlock(200, 200);
                    column.Item().Mock("photo").Width(100).Image(TallImage);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(200, 200)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(200, 200);
                    });

                document
                    .Page()
                    .RequiredAreaSize(100, 200)
                    .Content(page =>
                    {
                        page.Mock("photo").Position(0, 0).Size(200, 200);
                    });
            });
    }

    [Test]
    public void ContainedImageMovesToNextPageWhenNoHeightIsLeft()
    {
        LayoutTest
            .HavingSpaceOfSize(200, 300)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().Mock("a").SolidBlock(200, 300);
                    column.Item().Image(WideImage).Contain();
                    column.Item().Mock("b").SolidBlock(200, 50);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(200, 300)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(200, 300);
                    });

                document
                    .Page()
                    .RequiredAreaSize(200, 150)
                    .Content(page =>
                    {
                        page.Mock("b").Position(0, 100).Size(200, 50);
                    });
            });
    }

    [Test]
    public void ImageFittingHeightMovesToNextPageWhenNoHeightIsLeft()
    {
        LayoutTest
            .HavingSpaceOfSize(300, 100)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().Mock("a").SolidBlock(300, 100);
                    column.Item().Image(WideImage).FitHeight();
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(300, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(300, 100);
                    });

                document
                    .Page()
                    .RequiredAreaSize(200, 100);
            });
    }

    [Test]
    public void ContainedSvgMovesToNextPageWhenNoHeightIsLeft()
    {
        LayoutTest
            .HavingSpaceOfSize(200, 300)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().Mock("a").SolidBlock(200, 300);
                    column.Item().Svg(WideSvg).Contain();
                    column.Item().Mock("b").SolidBlock(200, 50);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(200, 300)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(200, 300);
                    });

                document
                    .Page()
                    .RequiredAreaSize(200, 150)
                    .Content(page =>
                    {
                        page.Mock("b").Position(0, 100).Size(200, 50);
                    });
            });
    }

    [Test]
    public void ImageInsideMultiColumnIsFollowedByFurtherContent()
    {
        LayoutTest
            .HavingSpaceOfSize(400, 200)
            .ForContent(content =>
            {
                content.MultiColumn(multiColumn =>
                {
                    multiColumn.Columns(2);
                    multiColumn.Spacing(0);

                    multiColumn.Content().Column(column =>
                    {
                        column.Item().Image(WideImage);
                        column.Item().Mock("a").SolidBlock(200, 50);
                    });
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(400, 150)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 100).Size(200, 50);
                    });
            });
    }

    [Test]
    public void SvgInsideMultiColumnIsFollowedByFurtherContent()
    {
        LayoutTest
            .HavingSpaceOfSize(400, 200)
            .ForContent(content =>
            {
                content.MultiColumn(multiColumn =>
                {
                    multiColumn.Columns(2);
                    multiColumn.Spacing(0);

                    multiColumn.Content().Column(column =>
                    {
                        column.Item().Svg(WideSvg);
                        column.Item().Mock("a").SolidBlock(200, 50);
                    });
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(400, 150)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 100).Size(200, 50);
                    });
            });
    }

    [Test]
    public void ImageTallerThanAvailableSpaceCausesLayoutException()
    {
        LayoutTest
            .HavingSpaceOfSize(200, 100)
            .ForContent(content => content.Image(TallImage).FitWidth())
            .ExpectLayoutException("To preserve the target aspect ratio, the content requires more vertical space than available.");
    }

    [Test]
    public void ImageWiderThanAvailableSpaceCausesLayoutException()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 200)
            .ForContent(content => content.Image(WideImage).FitHeight())
            .ExpectLayoutException("To preserve the target aspect ratio, the content requires more horizontal space than available.");
    }

    [Test]
    public void ImageInRowItemWithoutWidthThrowsLayoutException()
    {
        // the constant item takes the entire width, so the logo would be drawn invisibly
        LayoutTest
            .HavingSpaceOfSize(200, 300)
            .ForContent(content =>
            {
                content.Row(row =>
                {
                    row.ConstantItem(200).Mock("a").SolidBlock(200, 50);
                    row.RelativeItem().Image(WideImage);
                });
            })
            .ExpectLayoutException("The available space is zero.");
    }

    #endregion

    #region Right-to-left content

    [Test]
    public void ImageFromRightToLeftDoesNotShiftFollowingContent()
    {
        // the 200x100 image is placed on the right side of the 400-wide column
        LayoutTest
            .HavingSpaceOfSize(400, 300)
            .ForContent(content =>
            {
                content.ContentFromRightToLeft().Column(column =>
                {
                    column.Item().Height(100).Image(WideImage).FitHeight();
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
    public void SvgFromRightToLeftDoesNotShiftFollowingContent()
    {
        // the 200x100 image is placed on the right side of the 400-wide column
        LayoutTest
            .HavingSpaceOfSize(400, 300)
            .ForContent(content =>
            {
                content.ContentFromRightToLeft().Column(column =>
                {
                    column.Item().Height(100).Svg(WideSvg).FitHeight();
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

    #region Taking the space of the container

    [Test]
    public void CoverWithoutSizeTakesNoSpace()
    {
        LayoutTest
            .HavingSpaceOfSize(200, 300)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().Image(WideImage).Cover();
                    column.Item().Mock("a").SolidBlock(200, 50);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(200, 50)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(200, 50);
                    });
            });
    }

    [Test]
    public void StretchWithoutSizeTakesNoSpace()
    {
        LayoutTest
            .HavingSpaceOfSize(200, 300)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().Image(WideImage).Stretch();
                    column.Item().Mock("a").SolidBlock(200, 50);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(200, 50)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(200, 50);
                    });
            });
    }

    [Test]
    public void SvgOfUnknownProportionsTakesNoSpaceByItself()
    {
        LayoutTest
            .HavingSpaceOfSize(200, 300)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().Svg(SvgOfUnknownProportions);
                    column.Item().Mock("a").SolidBlock(200, 50);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(200, 50)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(200, 50);
                    });
            });
    }

    [Test]
    public void CoverInTableRowSpanningTwoPagesTakesNoSpaceOnSecondPage()
    {
        // the table measures finished cells again, so a drawn image must not keep its 150 height on the second page
        LayoutTest
            .HavingSpaceOfSize(400, 200)
            .ForContent(content =>
            {
                content.Table(table =>
                {
                    table.Columns(columns =>
                    {
                        columns.Fixed(200);
                        columns.Flex();
                    });

                    table.Cell().Height(150).Image(WideImage).Cover();
                    table.Cell().Mock("a").ContinuousBlock(200, 300);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(400, 200)
                    .Content(page =>
                    {
                        page.Mock("a").Position(200, 0).Size(200, 200);
                    });

                document
                    .Page()
                    .RequiredAreaSize(400, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(200, 0).Size(200, 100);
                    });
            });
    }

    [Test]
    public void CoverInsideAspectRatioInTableRowSpanningTwoPagesTakesNoSpaceOnSecondPage()
    {
        // the 200-wide cell with the 4:3 aspect ratio is 150 tall, which the drawn image must not keep on the second page
        LayoutTest
            .HavingSpaceOfSize(400, 200)
            .ForContent(content =>
            {
                content.Table(table =>
                {
                    table.Columns(columns =>
                    {
                        columns.Fixed(200);
                        columns.Flex();
                    });

                    table.Cell().AspectRatio(4f / 3f).Image(WideImage).Cover();
                    table.Cell().Mock("a").ContinuousBlock(200, 300);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(400, 200)
                    .Content(page =>
                    {
                        page.Mock("a").Position(200, 0).Size(200, 200);
                    });

                document
                    .Page()
                    .RequiredAreaSize(400, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(200, 0).Size(200, 100);
                    });
            });
    }

    [Test]
    public void StretchInTableRowSpanningTwoPagesTakesNoSpaceOnSecondPage()
    {
        // the table measures finished cells again, so a drawn image must not keep its 150 height on the second page
        LayoutTest
            .HavingSpaceOfSize(400, 200)
            .ForContent(content =>
            {
                content.Table(table =>
                {
                    table.Columns(columns =>
                    {
                        columns.Fixed(200);
                        columns.Flex();
                    });

                    table.Cell().Height(150).Image(WideImage).Stretch();
                    table.Cell().Mock("a").ContinuousBlock(200, 300);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(400, 200)
                    .Content(page =>
                    {
                        page.Mock("a").Position(200, 0).Size(200, 200);
                    });

                document
                    .Page()
                    .RequiredAreaSize(400, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(200, 0).Size(200, 100);
                    });
            });
    }

    [Test]
    public void SvgCoverInTableRowSpanningTwoPagesTakesNoSpaceOnSecondPage()
    {
        // the table measures finished cells again, so a drawn image must not keep its 150 height on the second page
        LayoutTest
            .HavingSpaceOfSize(400, 200)
            .ForContent(content =>
            {
                content.Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(200);
                        columns.RelativeColumn();
                    });

                    table.Cell().Height(150).Svg(WideSvg).Cover();
                    table.Cell().Mock("a").ContinuousBlock(200, 300);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(400, 200)
                    .Content(page =>
                    {
                        page.Mock("a").Position(200, 0).Size(200, 200);
                    });

                document
                    .Page()
                    .RequiredAreaSize(400, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(200, 0).Size(200, 100);
                    });
            });
    }

    #endregion

    #region Repeated content

    [Test]
    public void CoverInPageHeaderKeepsItsHeightOnEveryPage()
    {
        LayoutTest
            .ForPage(page =>
            {
                page.Size(300, 200);
                page.Header().Height(40).Image(WideImage).Cover();
                page.Content().Mock("content").ContinuousBlock(300, 300);
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(300, 200)
                    .Content(page =>
                    {
                        page.Mock("content").Position(0, 40).Size(300, 160);
                    });

                document
                    .Page()
                    .RequiredAreaSize(300, 200)
                    .Content(page =>
                    {
                        page.Mock("content").Position(0, 40).Size(300, 160);
                    });
            });
    }

    [Test]
    public void SvgLogoInPageHeaderIsDrawnOnEveryPage()
    {
        LayoutTest
            .ForPage(page =>
            {
                page.Size(300, 200);
                page.Header().Mock("logo").Height(40).Svg(WideSvg);
                page.Content().Mock("content").ContinuousBlock(300, 300);
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(300, 200)
                    .Content(page =>
                    {
                        page.Mock("logo").Position(0, 0).Size(300, 40);
                        page.Mock("content").Position(0, 40).Size(300, 160);
                    });

                document
                    .Page()
                    .RequiredAreaSize(300, 200)
                    .Content(page =>
                    {
                        page.Mock("logo").Position(0, 0).Size(300, 40);
                        page.Mock("content").Position(0, 40).Size(300, 160);
                    });
            });
    }

    [Test]
    public void CoverInRepeatingHeaderKeepsItsHeightOnEveryPage()
    {
        LayoutTest
            .HavingSpaceOfSize(300, 200)
            .ForContent(content =>
            {
                content
                    .RepeatingHeader(header => header.Height(40).Image(WideImage).Cover())
                    .Mock("content")
                    .ContinuousBlock(300, 300);
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(300, 200)
                    .Content(page =>
                    {
                        page.Mock("content").Position(0, 40).Size(300, 160);
                    });

                document
                    .Page()
                    .RequiredAreaSize(300, 180)
                    .Content(page =>
                    {
                        page.Mock("content").Position(0, 40).Size(300, 140);
                    });
            });
    }

    [Test]
    public void CoverInTableHeaderKeepsItsHeightOnEveryPage()
    {
        LayoutTest
            .HavingSpaceOfSize(300, 200)
            .ForContent(content =>
            {
                content.Table(table =>
                {
                    table.Columns(columns => columns.Flex());
                    table.Header(header => header.Cell().Height(40).Image(WideImage).Cover());

                    table.Cell().Mock("a").SolidBlock(300, 100);
                    table.Cell().Mock("b").SolidBlock(300, 100);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(300, 140)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 40).Size(300, 100);
                    });

                document
                    .Page()
                    .RequiredAreaSize(300, 140)
                    .Content(page =>
                    {
                        page.Mock("b").Position(0, 40).Size(300, 100);
                    });
            });
    }

    #endregion

    #region Common layouts

    [Test]
    public void ProductPhotoNextToShortDescriptionSetsTheRowHeight()
    {
        // the 100-wide photo fits the width and is 200 tall
        LayoutTest
            .HavingSpaceOfSize(300, 300)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().Row(row =>
                    {
                        row.FixedItem(100).Image(TallImage);
                        row.FlexItem().Mock("description").SolidBlock(200, 50);
                    });

                    column.Item().Mock("next").SolidBlock(300, 20);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(300, 220)
                    .Content(page =>
                    {
                        page.Mock("description").Position(100, 0).Size(200, 200);
                        page.Mock("next").Position(0, 200).Size(300, 20);
                    });
            });
    }

    [Test]
    public void ProductPhotoNextToLongDescriptionTakesNoSpaceOnNextPage()
    {
        LayoutTest
            .HavingSpaceOfSize(300, 200)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().Row(row =>
                    {
                        row.ConstantItem(100).Height(100).Image(WideImage).Cover();
                        row.RelativeItem().Mock("description").ContinuousBlock(200, 300);
                    });

                    column.Item().Mock("next").SolidBlock(300, 20);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(300, 200)
                    .Content(page =>
                    {
                        page.Mock("description").Position(100, 0).Size(200, 200);
                    });

                document
                    .Page()
                    .RequiredAreaSize(300, 120)
                    .Content(page =>
                    {
                        page.Mock("description").Position(100, 0).Size(200, 100);
                        page.Mock("next").Position(0, 100).Size(300, 20);
                    });
            });
    }

    [Test]
    public void PhotoGridMovesWholeRowsToNextPage()
    {
        // each square cell is 150x150, so the third row does not fit in the remaining 100
        LayoutTest
            .HavingSpaceOfSize(300, 400)
            .ForContent(content =>
            {
                content.Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    foreach (var name in new[] { "a", "b", "c", "d", "e", "f" })
                        table.Cell().Mock(name).AspectRatio(1).Image(WideImage).Cover();
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(300, 300)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(150, 150);
                        page.Mock("b").Position(150, 0).Size(150, 150);
                        page.Mock("c").Position(0, 150).Size(150, 150);
                        page.Mock("d").Position(150, 150).Size(150, 150);
                    });

                document
                    .Page()
                    .RequiredAreaSize(300, 150)
                    .Content(page =>
                    {
                        page.Mock("e").Position(0, 0).Size(150, 150);
                        page.Mock("f").Position(150, 0).Size(150, 150);
                    });
            });
    }

    [Test]
    public void IconsInAutoItemsTakeTheWidthOfTheirHeight()
    {
        // with a height constraint, the icons fit the height by default
        LayoutTest
            .HavingSpaceOfSize(300, 100)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().Row(row =>
                    {
                        row.AutoItem().Mock("square").Height(20).Image(SquareImage);
                        row.AutoItem().Mock("wide").Height(20).Image(WideImage);
                        row.RelativeItem().Mock("label").SolidBlock(10, 20);
                    });
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(300, 20)
                    .Content(page =>
                    {
                        page.Mock("square").Position(0, 0).Size(20, 20);
                        page.Mock("wide").Position(20, 0).Size(40, 20);
                        page.Mock("label").Position(60, 0).Size(240, 20);
                    });
            });
    }

    [Test]
    public void BadgesInInlinedTakeTheWidthOfTheirHeight()
    {
        LayoutTest
            .HavingSpaceOfSize(300, 100)
            .ForContent(content =>
            {
                content.Inlined(inlined =>
                {
                    inlined.Spacing(5);

                    inlined.Item().Mock("a").Height(20).Image(WideImage);
                    inlined.Item().Mock("b").Height(20).Image(SquareImage);
                    inlined.Item().Mock("c").Height(20).Image(WideImage);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(110, 20)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(40, 20);
                        page.Mock("b").Position(45, 0).Size(20, 20);
                        page.Mock("c").Position(70, 0).Size(40, 20);
                    });
            });
    }

    [Test]
    public void FramedPhotoIsContainedWithinThePadding()
    {
        // the area inside the padding is 190x140
        LayoutTest
            .HavingSpaceOfSize(300, 300)
            .ForContent(content =>
            {
                content
                    .Width(200)
                    .Height(150)
                    .Border(1)
                    .Padding(5)
                    .AlignLeft()
                    .AlignTop()
                    .Mock("photo")
                    .Image(TallImage)
                    .Contain();
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(200, 150)
                    .Content(page =>
                    {
                        page.Mock("photo").Position(5, 5).Size(70, 140);
                    });
            });
    }

    [Test]
    public void ContainedPhotoIsCentredWithAlignment()
    {
        LayoutTest
            .HavingSpaceOfSize(300, 300)
            .ForContent(content =>
            {
                content
                    .Width(200)
                    .Height(150)
                    .AlignCenter()
                    .AlignMiddle()
                    .Mock("photo")
                    .Image(TallImage)
                    .Contain();
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(200, 150)
                    .Content(page =>
                    {
                        page.Mock("photo").Position(62.5f, 0).Size(75, 150);
                    });
            });
    }

    [Test]
    public void CoverInBackgroundLayerTakesTheSizeOfTheContent()
    {
        // the wide photo would be 150 tall at full width, but the card is only as tall as its text
        LayoutTest
            .HavingSpaceOfSize(300, 300)
            .ForContent(content =>
            {
                content.Column(column =>
                {
                    column.Item().Layers(layers =>
                    {
                        layers.Layer().Mock("photo").Image(WideImage).Cover();
                        layers.PrimaryLayer().Padding(10).Mock("text").SolidBlock(280, 30);
                    });

                    column.Item().Mock("next").SolidBlock(300, 20);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(300, 70)
                    .Content(page =>
                    {
                        page.Mock("photo").Position(0, 0).Size(300, 50);
                        page.Mock("text").Position(10, 10).Size(280, 30);
                        page.Mock("next").Position(0, 50).Size(300, 20);
                    });
            });
    }

    [Test]
    public void SvgWithViewBoxOnlyKeepsItsProportions()
    {
        LayoutTest
            .HavingSpaceOfSize(300, 300)
            .ForContent(content => content.Svg(SvgWithViewBoxOnly))
            .ExpectDrawResult(document => document.Page().RequiredAreaSize(300, 150));
    }

    #endregion
}
