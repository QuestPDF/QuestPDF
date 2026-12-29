namespace QuestPDF.LayoutTests;

[TestFixture]
public class RowTests
{
    #region General Item Positioning
    
    [Test]
    public void SingleFixedItem()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FixedItem(40).Mock("a").Height(30);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(40, 30)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(40, 30);
                    });
            });
    }
    
    [Test]
    public void MultipleFixedItems()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FixedItem(20).Mock("a").Height(30);
                    row.FixedItem(30).Mock("b").Height(40);
                    row.FixedItem(40).Mock("c").Height(20);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(90, 40)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(20, 40);
                        page.Mock("b").Position(20, 0).Size(30, 40);
                        page.Mock("c").Position(50, 0).Size(40, 40);
                    });
            });
    }
    
    [Test]
    public void SingleFlexItem()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FlexItem().Mock("a").Height(30);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(100, 30)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(100, 30);
                    });
            });
    }
    
    [Test]
    public void TwoFlexItems()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FlexItem(2).Mock("a").Height(40);
                    row.FlexItem(3).Mock("b").Height(50);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(100, 50)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(40, 50);
                        page.Mock("b").Position(40, 0).Size(60, 50);
                    });
            });
    }
    
    [Test]
    public void SingleAutoItem()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.AutoItem().Mock("a").Size(60, 40);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(60, 40)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(60, 40);
                    });
            });
    }
    
    [Test]
    public void FlexItemFillsRemainingSpace()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FixedItem(20).Mock("a").Height(30);
                    row.FixedItem(30).Mock("b").Height(50);
                    row.FlexItem().Mock("c").Height(40);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(100, 50)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(20, 50);
                        page.Mock("b").Position(20, 0).Size(30, 50);
                        page.Mock("c").Position(50, 0).Size(50, 50);
                    });
            });
    }
    
    [Test]
    public void FlexItemsSplitRemainingSpaceAccordingToWeights()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FixedItem(30).Mock("a").Height(60);
                    row.FlexItem(4).Mock("b").Height(40);
                    row.FlexItem(3).Mock("c").Height(30);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(100, 60)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(30, 60);
                        page.Mock("b").Position(30, 0).Size(40, 60);
                        page.Mock("c").Position(70, 0).Size(30, 60);
                    });
            });
    }
    
    [Test]
    public void ComplexItems()
    {
        LayoutTest
            .HavingSpaceOfSize(200, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FixedItem(30).Mock("a").Height(60);
                    row.FlexItem(1).Mock("b").Height(40);
                    row.FlexItem(2).Mock("c").Height(30);
                    row.FixedItem(20).Mock("d").Height(30);
                    row.FlexItem(3).Mock("e").Height(20);
                    row.FlexItem(2).Mock("f").Height(70);
                    row.AutoItem().Mock("g").Size(40, 50);
                    row.AutoItem().Mock("h").Size(30, 40);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(200, 70)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(30, 70);
                        page.Mock("b").Position(30, 0).Size(10, 70);
                        page.Mock("c").Position(40, 0).Size(20, 70);
                        page.Mock("d").Position(60, 0).Size(20, 70);
                        page.Mock("e").Position(80, 0).Size(30, 70);
                        page.Mock("f").Position(110, 0).Size(20, 70);
                        page.Mock("g").Position(130, 0).Size(40, 70);
                        page.Mock("h").Position(170, 0).Size(30, 70);
                    });
            });
    }
    
    #endregion
    
    #region Drawing On Multiple Pages
    
    [Test]
    public void OneItemSpansTwoPages()
    {
        LayoutTest
            .HavingSpaceOfSize(80, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FlexItem().Mock("a").SolidBlock(height: 40);
                    row.FlexItem().Mock("b").SolidBlock(height: 80);
                    row.FlexItem(2).Mock("c").ContinuousBlock(20, 140);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(80, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(20, 100);
                        page.Mock("b").Position(20, 0).Size(20, 100);
                        page.Mock("c").Position(40, 0).Size(40, 100);
                    });
            
                document
                    .Page()
                    .RequiredAreaSize(80, 40)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(20, 40);
                        page.Mock("b").Position(20, 0).Size(20, 40);
                        page.Mock("c").Position(40, 0).Size(40, 40);
                    });
            });  
    }
    
    #endregion

    #region Flex Item Of Zero Weight
    
    // for example, a progress bar at 0% or 100%
    [TestCase(0, 100, 0, 100)]
    [TestCase(100, 0, 100, 0)]
    [TestCase(0, 0, 0, 0)]
    public void FlexItemOfZeroWeightHasNoWidth(float doneWeight, float remainingWeight, float expectedDoneWidth, float expectedRemainingWidth)
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FlexItem(doneWeight).Mock("done").Height(10);
                    row.FlexItem(remainingWeight).Mock("remaining").Height(10);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(expectedDoneWidth + expectedRemainingWidth, 10)
                    .Content(page =>
                    {
                        page.Mock("done").Position(0, 0).Size(expectedDoneWidth, 10);
                        page.Mock("remaining").Position(expectedDoneWidth, 0).Size(expectedRemainingWidth, 10);
                    });
            });
    }
    
    [Test]
    public void SpacingIsAppliedToFlexItemOfZeroWeight()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.Spacing(10);
                    
                    row.FlexItem(0).Mock("a").Height(20);
                    row.FlexItem(1).Mock("b").Height(20);
                    row.FlexItem(3).Mock("c").Height(20);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(100, 20)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(0, 20);
                        page.Mock("b").Position(10, 0).Size(20, 20);
                        page.Mock("c").Position(40, 0).Size(60, 20);
                    });
            });
    }
    
    [Test]
    public void FlexItemOfZeroWeightDoesNotFitContentThatNeedsWidth()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FlexItem(0).Width(10).Height(20); // <-
                    row.FlexItem(1);
                });
            })
            .ExpectLayoutException("The available horizontal space is less than the minimum width.");
    }
    
    #endregion
    
    #region Spacing

    [Test]
    public void NoSpacing()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FixedItem(10).Mock("a").SolidBlock(height: 40);
                    row.FixedItem(20).Mock("b").SolidBlock(height: 50);
                    row.FixedItem(30).Mock("c").SolidBlock(height: 30);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(60, 50)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(10, 50);
                        page.Mock("b").Position(10, 0).Size(20, 50);
                        page.Mock("c").Position(30, 0).Size(30, 50);
                    });
            });
    }
    
    [Test]
    public void NormalSpacing()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.Spacing(10);
                    
                    row.FixedItem(10).Mock("a").SolidBlock(height: 40);
                    row.FixedItem(20).Mock("b").SolidBlock(height: 50);
                    row.FixedItem(30).Mock("c").SolidBlock(height: 30);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(80, 50)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(10, 50);
                        page.Mock("b").Position(20, 0).Size(20, 50);
                        page.Mock("c").Position(50, 0).Size(30, 50);
                    });
            });
    }
    
    [Test]
    public void BiggerSpacing()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.Spacing(15);
                    
                    row.FixedItem(10).Mock("a").SolidBlock(height: 40);
                    row.FixedItem(20).Mock("b").SolidBlock(height: 50);
                    row.FixedItem(30).Mock("c").SolidBlock(height: 30);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(90, 50)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(10, 50);
                        page.Mock("b").Position(25, 0).Size(20, 50);
                        page.Mock("c").Position(60, 0).Size(30, 50);
                    });
            });
    }
    
    [Test]
    public void SpacingDoesNotFitInAvailableSpace()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.Spacing(20);

                    row.FixedItem(30).Height(50);
                    row.FixedItem(30).Height(50);
                    row.FixedItem(30).Height(50);
                });
            })
            .ExpectLayoutException("The content requires more horizontal space than available.");
    }
    
    [Test]
    public void SpacingIsLargerThanAvailableSpace()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.Spacing(200); // <-

                    // the spacing is placed between items, so at least two items are needed for it to take any space
                    row.FixedItem(10).SolidBlock(height: 40);
                    row.FixedItem(10).SolidBlock(height: 40);
                });
            })
            .ExpectLayoutException("The content requires more horizontal space than available.");
    }

    [Test]
    public void SpacingIsNotAppliedToSingleItem()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.Spacing(200); // larger than the available space, but there is no gap between items to fill

                    row.FixedItem(10).Mock("a").SolidBlock(height: 40);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(10, 40)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(10, 40);
                    });
            });
    }
    
    [Test]
    public void NotEnoughSpaceForFlexItemsAfterApplyingSpacing()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.Spacing(20);
                    
                    row.FixedItem(40);
                    row.FixedItem(40);
                    row.FlexItem();
                });
            })
            .ExpectLayoutException("One of the items has a negative size, indicating insufficient horizontal space. Usually, fixed items require more space than is available, potentially causing other content to overflow.");
    }

    #endregion
    
    #region Paging
    
    [Test]
    public void OneItemRequiresTwoPages()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FlexItem(2).Mock("a").Height(30);
                    row.FlexItem(3).Mock("b").ContinuousBlock(height: 140);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(100, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(40, 100);
                        page.Mock("b").Position(40, 0).Size(60, 100);
                    });
                
                document
                    .Page()
                    .RequiredAreaSize(100, 40)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(40, 40);
                        page.Mock("b").Position(40, 0).Size(60, 40);
                    });
            });
    } 
    
    [Test]
    public void ItemsRequireMultiplePages()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FlexItem(2).Mock("a").ContinuousBlock(height: 230);
                    row.FlexItem(3).Mock("b").ContinuousBlock(height: 140);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(100, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(40, 100);
                        page.Mock("b").Position(40, 0).Size(60, 100);
                    });
                
                document
                    .Page()
                    .RequiredAreaSize(100, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(40, 100);
                        page.Mock("b").Position(40, 0).Size(60, 100);
                    });
                
                document
                    .Page()
                    .RequiredAreaSize(100, 30)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(40, 30);
                        page.Mock("b").Position(40, 0).Size(60, 30);
                    });
            });
    }
    
    [Test]
    public void ItemHeightExceedsAvailableHeight()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FixedItem(40).Height(50);
                    row.FixedItem(40).Height(200); // <-
                });
            })
            .ExpectLayoutException("The available vertical space is less than the minimum height.");
    }
    
    #endregion
    
    #region Right-To-Left Direction
    
    [Test]
    public void RightToLeftDirection()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.ContentDirectionFromRightToLeft().Shrink().Row(row =>
                {
                    row.FixedItem(20).Mock("a").Height(30);
                    row.FixedItem(30).Mock("b").Height(40);
                    row.FixedItem(40).Mock("c").Height(20);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(90, 40)
                    .Content(page =>
                    {
                        page.Mock("a").Position(80, 0).Size(20, 40);
                        page.Mock("b").Position(50, 0).Size(30, 40);
                        page.Mock("c").Position(10, 0).Size(40, 40);
                    });
            });
    } 
    
    #endregion
    
    #region Layout Exceptions
    
    [Test]
    public void FixedItemOfTooLargeSize()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FixedItem(200);  // <-
                });
            })
            .ExpectLayoutException("The content requires more horizontal space than available.");
    }
    
    [Test]
    public void FixedItemHasChildOfTooLargeSize()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FixedItem(30).Width(20);
                    row.FixedItem(40).Width(200); // <-
                });
            })
            .ExpectLayoutException("The available horizontal space is less than the minimum width.");
    }
    
    [Test]
    public void SumOfFixedItemsExceedsAvailableWidth()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FixedItem(40);
                    row.FixedItem(40);
                    row.FixedItem(40);
                });
            })
            .ExpectLayoutException("The content requires more horizontal space than available.");
    }
    
    [Test]
    public void FlexItemHasChildOfTooLargeSize()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FlexItem(2).Width(30);
                    row.FlexItem(3).Width(200); // <-
                });
            })
            .ExpectLayoutException("The available horizontal space is less than the minimum width.");
    }
    
    [Test]
    public void AutoItemHasChildOfTooLargeSize()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FixedItem(30);
                    row.AutoItem().Width(80);
                });
            })
            .ExpectLayoutException("The content requires more horizontal space than available.");
    }
    
    [Test]
    public void SumOfAutoItemsExceedsAvailableWidth()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.AutoItem().Width(30);
                    row.AutoItem().Width(40);
                    row.AutoItem().Width(50);
                });
            })
            .ExpectLayoutException("The content requires more horizontal space than available.");
    }
    
    [Test]
    public void SumOfVariousItemsExceedsAvailableWidth()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FixedItem(60);
                    row.AutoItem().Width(50);
                });
            })
            .ExpectLayoutException("The content requires more horizontal space than available.");
    }
    
    #endregion
    
    #region Corner Cases
    
    [Test]
    public void NoItems()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    // <-
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(0, 0)
                    .Content(page => { });
            });
    }
    
    [Test]
    public void RerenderingOfFullyDrawnRow()
    {
        LayoutTest
            .HavingSpaceOfSize(100, 100)
            .ForContent(content =>
            {
                content.Shrink().Row(row =>
                {
                    row.FlexItem().Mock("a").Row(innerRow =>
                    {
                        innerRow.FlexItem().Mock("b").SolidBlock(20, 50);
                        innerRow.FlexItem().Mock("c").SolidBlock(15, 40);
                    });
                    
                    row.FlexItem().Mock("d").ContinuousBlock(40, 140);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(100, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(50, 100);
                        page.Mock("b").Position(0, 0).Size(25, 100);
                        page.Mock("c").Position(25, 0).Size(25, 100);
                        page.Mock("d").Position(50, 0).Size(50, 100);
                    });
                
                document
                    .Page()
                    .RequiredAreaSize(100, 40)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(50, 40);
                        page.Mock("d").Position(50, 0).Size(50, 40);
                    });
            });
    }
    
    #endregion
    
    #region Stateful
    
    [Test]
    public void CheckRenderingState()
    {
        LayoutTest
            .HavingSpaceOfSize(240, 100)
            .ForContent(content =>
            {
                content.Shrink().Mock("a").Row(innerRow =>
                {
                    innerRow.FlexItem().ContinuousBlock(50, 80);
                    innerRow.FlexItem().ContinuousBlock(50, 250);
                    innerRow.FlexItem().ContinuousBlock(50, 170);
                    innerRow.FlexItem().ContinuousBlock(50, 320);
                });
            })
            .ExpectDrawResult(document =>
            {
                document
                    .Page()
                    .RequiredAreaSize(240, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(240, 100).State(new[] { true, false, false, false });
                    });
                
                document
                    .Page()
                    .RequiredAreaSize(240, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(240, 100).State(new[] { true, false, true, false });
                    });
                
                document
                    .Page()
                    .RequiredAreaSize(240, 100)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(240, 100).State(new[] { true, true, true, false });
                    });
                
                document
                    .Page()
                    .RequiredAreaSize(240, 20)
                    .Content(page =>
                    {
                        page.Mock("a").Position(0, 0).Size(240, 20).State(new[] { true, true, true, true });
                    });
            });
    }
    
    #endregion
}