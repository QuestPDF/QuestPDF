namespace QuestPDF.Infrastructure
{
    [System.Obsolete("This enum has been deprecated since version 2026.12. It is only used by obsolete Image method overloads. Please use the Image method overload that returns the ImageDescriptor object, and call its FitWidth, FitHeight, Contain or Stretch method.")]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public enum ImageScaling
    {
        FitWidth,
        FitHeight,
        FitArea,
        Resize
    }
}
