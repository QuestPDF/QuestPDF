using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestPDF.Qpdf;

namespace QuestPDF.Fluent;

/// <summary>
/// Provides functionality for performing various operations on PDF documents, including loading, merging, overlaying, underlaying, selecting specific pages, adding attachments, and applying encryption settings.
/// </summary>
/// <remarks>
/// <para>The methods describe one output document, which is created when a Save method is called. They are not steps performed one after another, so the order of calls matters only in the cases listed below.</para>
/// <para>The output starts with the selected pages of the loaded file, followed by the pages of the merged files, in the order of the Merge calls.</para>
/// <para>
/// Overlays and underlays are applied to the pages of the output, including pages merged after the AddOverlay or AddUnderlay call, and their target pages are numbered in the output.
/// For example, <c>Load(a).AddOverlay(w).Merge(b)</c> gives the same result as <c>Load(a).Merge(b).AddOverlay(w)</c>: the overlay is drawn on the pages of both files.
/// To change the pages of one file only, select them with the <see cref="DocumentOverlay.TargetPages"/> property, or save that file in a separate operation first and load the result.
/// Several overlays, or several underlays, are drawn in the order of calls.
/// </para>
/// <para>For the Encrypt and Decrypt methods, the last call decides.</para>
/// </remarks>
public sealed class DocumentOperation
{
    internal JobConfiguration Configuration { get; private set; }
    private List<string> MetadataExtensions { get; } = new();

    private List<QpdfInputBuffer> InputBuffers { get; } = new();

    private DocumentOperation()
    {

    }

    /// <summary>
    /// Loads the specified PDF file for processing, enabling operations such as merging, overlaying or underlaying content, selecting pages, adding attachments, and encrypting.
    /// </summary>
    /// <param name="filePath">The path to the PDF file to be loaded.</param>
    /// <param name="pageSelector">An optional page selector to specify the range of pages to take from the file. If not provided or empty, all pages are used.</param>
    /// <param name="password">The password for the PDF file, if it is password-protected. Optional. The output keeps the encryption of this file, unless the Encrypt or Decrypt method is called.</param>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.pageSelector"]/*' />
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
    public static DocumentOperation Load(string filePath, string? pageSelector = null, string? password = null)
    {
        if (filePath == null)
            throw new ArgumentNullException(nameof(filePath));

        ValidatePageSelectorArgument(pageSelector);

        var operation = new DocumentOperation();
        operation.LoadInputFile(PathHelpers.ResolveResourceFilePath(filePath), pageSelector, password);
        return operation;
    }

    /// <summary>
    /// Loads a PDF file from memory for processing, enabling operations such as merging, overlaying or underlaying content, selecting pages, adding attachments, and encrypting.
    /// </summary>
    /// <param name="fileContent">The PDF file. The array is read only when the operation is saved, so don't change it before then.</param>
    /// <param name="pageSelector">An optional page selector to specify the range of pages to take from the file. If not provided or empty, all pages are used.</param>
    /// <param name="password">The password for the PDF file, if it is password-protected. Optional. The output keeps the encryption of this file, unless the Encrypt or Decrypt method is called.</param>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.pageSelector"]/*' />
    public static DocumentOperation Load(byte[] fileContent, string? pageSelector = null, string? password = null)
    {
        if (fileContent == null)
            throw new ArgumentNullException(nameof(fileContent));

        ValidatePdfFileContent(fileContent, nameof(fileContent));
        ValidatePageSelectorArgument(pageSelector);

        var operation = new DocumentOperation();
        operation.LoadInputFile(operation.RegisterInputBuffer(fileContent, nameof(Load)), pageSelector, password);
        return operation;
    }

    private void LoadInputFile(string inputFile, string? pageSelector, string? password)
    {
        Configuration = new JobConfiguration
        {
            InputFile = inputFile,
            Password = password
        };

        if (pageSelector != null)
            AddLoadedFilePages(pageSelector);
    }

    private void AddLoadedFilePages(string? pageSelector)
    {
        Configuration.Pages ??= new List<JobConfiguration.PageConfiguration>();

        // qpdf refers to the loaded file with a dot
        Configuration.Pages.Add(new JobConfiguration.PageConfiguration
        {
            File = ".",
            Range = pageSelector
        });
    }

    /// <summary>
    /// Stores the content for qpdf, and returns the reference to use in place of a file path.
    /// The same array passed again reuses its buffer, so qpdf reads it only once.
    /// </summary>
    private string RegisterInputBuffer(byte[] content, string methodName)
    {
        var inputBuffer = InputBuffers.Find(x => ReferenceEquals(x.Content, content));

        if (inputBuffer == null)
        {
            // the description is needed only when qpdf fails to read the content: it tells the user which input that was
            inputBuffer = new QpdfInputBuffer(content, $"in-memory file passed to {methodName} ({content.Length} bytes)");
            InputBuffers.Add(inputBuffer);
        }

        return inputBuffer.Reference;
    }

    // The Load and Merge methods take the page selector right after the file, and the password after it.
    // A password passed without its argument name is therefore read as a page selector,
    // which happens easily when moving from the obsolete LoadFile method. So this error also says how to pass a password.
    private static void ValidatePageSelectorArgument(string? pageSelector)
    {
        if (PageSelectorValidator.IsValid(pageSelector))
            return;

        throw new ArgumentException(
            PageSelectorValidator.InvalidSelectorMessage +
            " If this value is the password of the file, please pass it with the password argument, e.g. password: \"...\".",
            nameof(pageSelector));
    }

    private static void ValidatePdfFileContent(byte[] fileContent, string parameterName)
    {
        // unlike a damaged file, which qpdf may still repair, an empty one can never be read
        if (fileContent.Length == 0)
            throw new ArgumentException("The file content is empty. Please provide a PDF file.", parameterName);
    }

    private static void ValidateInputSource(string? filePath, byte[]? fileContent)
    {
        if (filePath != null && fileContent != null)
            throw new ArgumentException("Please specify either the FilePath or the FileContent property, not both.");

        if (filePath == null && fileContent == null)
            throw new ArgumentException("Please specify either the FilePath or the FileContent property.");
    }

    /// <summary>
    /// Expects exactly one source, as checked by <see cref="ValidateInputSource"/>.
    /// </summary>
    private string GetInputFile(string? filePath, byte[]? fileContent, string methodName)
    {
        return fileContent != null
            ? RegisterInputBuffer(fileContent, methodName)
            : PathHelpers.ResolveResourceFilePath(filePath!);
    }

    /// <summary>
    /// Merges pages from the specified PDF file into the current document, according to the provided page selection.
    /// The pages are added at the end of the document, in the order of the Merge calls.
    /// Overlays and underlays are drawn on these pages as well, also when they are added before this call.
    /// </summary>
    /// <param name="filePath">The path to the PDF file to be merged.</param>
    /// <param name="pageSelector">An optional page selector to specify the range of pages to merge. If not provided or empty, all pages will be merged.</param>
    /// <param name="password">The password for the PDF file, if it is password-protected. Optional. The encryption of a merged file is not carried over to the output.</param>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.pageSelector"]/*' />
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
    public DocumentOperation Merge(string filePath, string? pageSelector = null, string? password = null)
    {
        if (filePath == null)
            throw new ArgumentNullException(nameof(filePath));

        ValidatePageSelectorArgument(pageSelector);

        return MergeInputFile(PathHelpers.ResolveResourceFilePath(filePath), pageSelector, password);
    }

    /// <summary>
    /// Merges pages from a PDF file in memory into the current document, according to the provided page selection.
    /// The pages are added at the end of the document, in the order of the Merge calls.
    /// Overlays and underlays are drawn on these pages as well, also when they are added before this call.
    /// </summary>
    /// <param name="fileContent">The PDF file. The array is read only when the operation is saved, so don't change it before then.</param>
    /// <param name="pageSelector">An optional page selector to specify the range of pages to merge. If not provided or empty, all pages will be merged.</param>
    /// <param name="password">The password for the PDF file, if it is password-protected. Optional. The encryption of a merged file is not carried over to the output.</param>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.pageSelector"]/*' />
    public DocumentOperation Merge(byte[] fileContent, string? pageSelector = null, string? password = null)
    {
        if (fileContent == null)
            throw new ArgumentNullException(nameof(fileContent));

        ValidatePdfFileContent(fileContent, nameof(fileContent));
        ValidatePageSelectorArgument(pageSelector);

        return MergeInputFile(RegisterInputBuffer(fileContent, nameof(Merge)), pageSelector, password);
    }

    private DocumentOperation MergeInputFile(string inputFile, string? pageSelector, string? password)
    {
        if (Configuration.Pages == null)
            AddLoadedFilePages("1-z");

        Configuration.Pages.Add(new JobConfiguration.PageConfiguration
        {
            File = inputFile,
            Password = password,
            Range = pageSelector ?? "1-z"
        });

        return this;
    }

    /// <summary>
    /// Applies an underlay to the document using the specified configuration.
    /// The underlay pages are drawn beneath the target pages in the output file, potentially obscured by the original content.
    /// Unless the underlay pages are selected, a one-page underlay covers every target page, and a longer one is applied page by page, each page once.
    /// The method can be called several times. Each call adds one more underlay, drawn on top of the underlays added before it and still beneath the original content.
    /// The target pages are pages of the output file, so they include the pages of merged files, also when the Merge method is called after this one.
    /// </summary>
    /// <example>
    /// <para>operation.AddUnderlay(new DocumentOverlay { FilePath = "letterhead.pdf", TargetPages = "1" });</para>
    /// <para>Please write the type name. The short form, <c>new() { ... }</c>, compiles only with C# 13 or newer: older compilers cannot choose between the overloads of this method.</para>
    /// </example>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
    [OverloadResolutionPriority(1)]
    public DocumentOperation AddUnderlay(DocumentOverlay configuration)
    {
        if (configuration == null)
            throw new ArgumentNullException(nameof(configuration));

        Configuration.Underlay ??= new List<JobConfiguration.LayerConfiguration>();

        Configuration.Underlay.Add(CreateLayer(configuration, nameof(AddUnderlay)));

        return this;
    }

    /// <summary>
    /// Draws the pages of the specified PDF file beneath the pages of the document, where they may be obscured by the original content.
    /// A one-page underlay covers every page. A longer one is applied page by page, each page once: its first page beneath the first page of the document, and so on.
    /// The method can be called several times. Each call adds one more underlay, drawn on top of the underlays added before it and still beneath the original content.
    /// To select the underlay pages or the target pages, or to pass a password, use the overload that takes a <see cref="DocumentOverlay"/>.
    /// </summary>
    /// <param name="filePath">The path to the PDF file to draw beneath the pages.</param>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
    public DocumentOperation AddUnderlay(string filePath)
    {
        if (filePath == null)
            throw new ArgumentNullException(nameof(filePath));

        return AddUnderlay(new DocumentOverlay { FilePath = filePath });
    }

    /// <summary>
    /// Draws the pages of a PDF file in memory beneath the pages of the document, where they may be obscured by the original content.
    /// A one-page underlay covers every page. A longer one is applied page by page, each page once: its first page beneath the first page of the document, and so on.
    /// The method can be called several times. Each call adds one more underlay, drawn on top of the underlays added before it and still beneath the original content.
    /// To select the underlay pages or the target pages, or to pass a password, use the overload that takes a <see cref="DocumentOverlay"/>.
    /// </summary>
    /// <param name="fileContent">The PDF file to draw beneath the pages. Don't change the array before the operation is saved.</param>
    public DocumentOperation AddUnderlay(byte[] fileContent)
    {
        if (fileContent == null)
            throw new ArgumentNullException(nameof(fileContent));

        ValidatePdfFileContent(fileContent, nameof(fileContent));

        return AddUnderlay(new DocumentOverlay { FileContent = fileContent });
    }

    /// <summary>
    /// Applies an overlay to the document using the specified configuration.
    /// The overlay pages are drawn on top of the target pages in the output file, potentially obscuring the original content.
    /// Unless the overlay pages are selected, a one-page overlay, such as a watermark, covers every target page, and a longer one is applied page by page, each page once.
    /// The method can be called several times. Each call adds one more overlay, drawn on top of the overlays added before it.
    /// The target pages are pages of the output file, so they include the pages of merged files, also when the Merge method is called after this one.
    /// </summary>
    /// <example>
    /// <para>operation.AddOverlay(new DocumentOverlay { FilePath = "watermark.pdf", TargetPages = "2-z" });</para>
    /// <para>Please write the type name. The short form, <c>new() { ... }</c>, compiles only with C# 13 or newer: older compilers cannot choose between the overloads of this method.</para>
    /// </example>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
    [OverloadResolutionPriority(1)]
    public DocumentOperation AddOverlay(DocumentOverlay configuration)
    {
        if (configuration == null)
            throw new ArgumentNullException(nameof(configuration));

        Configuration.Overlay ??= new List<JobConfiguration.LayerConfiguration>();

        Configuration.Overlay.Add(CreateLayer(configuration, nameof(AddOverlay)));

        return this;
    }

    /// <summary>
    /// Draws the pages of the specified PDF file on top of the pages of the document, where they may obscure the original content.
    /// A one-page overlay, such as a watermark, covers every page. A longer one is applied page by page, each page once: its first page on top of the first page of the document, and so on.
    /// The method can be called several times. Each call adds one more overlay, drawn on top of the overlays added before it.
    /// To select the overlay pages or the target pages, or to pass a password, use the overload that takes a <see cref="DocumentOverlay"/>.
    /// </summary>
    /// <param name="filePath">The path to the PDF file to draw on top of the pages.</param>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
    public DocumentOperation AddOverlay(string filePath)
    {
        if (filePath == null)
            throw new ArgumentNullException(nameof(filePath));

        return AddOverlay(new DocumentOverlay { FilePath = filePath });
    }

    /// <summary>
    /// Draws the pages of a PDF file in memory on top of the pages of the document, where they may obscure the original content.
    /// A one-page overlay, such as a watermark, covers every page. A longer one is applied page by page, each page once: its first page on top of the first page of the document, and so on.
    /// The method can be called several times. Each call adds one more overlay, drawn on top of the overlays added before it.
    /// To select the overlay pages or the target pages, or to pass a password, use the overload that takes a <see cref="DocumentOverlay"/>.
    /// </summary>
    /// <param name="fileContent">The PDF file to draw on top of the pages. Don't change the array before the operation is saved.</param>
    public DocumentOperation AddOverlay(byte[] fileContent)
    {
        if (fileContent == null)
            throw new ArgumentNullException(nameof(fileContent));

        ValidatePdfFileContent(fileContent, nameof(fileContent));

        return AddOverlay(new DocumentOverlay { FileContent = fileContent });
    }

    // qpdf picks the layer pages with three settings: "to" (TargetPages, the document pages that get the layer),
    // "from" (SourcePages, layer pages used once each, in order) and "repeat" (RepeatingSourcePages, layer pages cycled
    // after the "from" pages run out). Its defaults use every layer page once and then stop. That suits page-for-page
    // layers, such as a filled form laid over the matching pages, but not the most common case: a one-page stamp or
    // background that should cover the whole document. So when SourcePages is not set, the two rules below change
    // "from" and "repeat". When SourcePages is set, all three settings go to qpdf unchanged.
    private JobConfiguration.LayerConfiguration CreateLayer(DocumentOverlay configuration, string methodName)
    {
        ValidateLayer(configuration);

        // An empty selector means the same as one that is not set, as in the Load and Merge methods.
        // qpdf alone reads an empty "to" or "from" as no pages, so the layer would silently not be drawn.
        var targetPages = GetSelectorOrNull(configuration.TargetPages);
        var sourcePages = GetSelectorOrNull(configuration.SourcePages);
        var repeatingSourcePages = GetSelectorOrNull(configuration.RepeatingSourcePages);

        // the rules apply only when the layer pages are not selected
        var choosesSourcePages = sourcePages == null;

        // Rule 1, no layer pages selected: a one-page layer file repeats on every target page.
        // qpdf alone would draw it on the first target page only. Helps with:
        // - a one-page watermark, "DRAFT" stamp or page background: it covers every page, not only the first one.
        // A longer layer file keeps qpdf's rule, each page once, so a page-for-page layer, such as a filled form
        // followed by more pages, never puts its last page on pages it was not made for.
        var repeatsSinglePage = choosesSourcePages && repeatingSourcePages == null;

        // Rule 2, only RepeatingSourcePages selected: only the repeated pages are used (an empty "from" means no initial pages).
        // qpdf alone would first use every layer page once and only then start repeating. Helps with:
        // - a file holding several page designs: RepeatingSourcePages = "3" draws its third page on every target page,
        //   instead of pages 1, 2 and 3 followed by page 3 on the rest.
        var repeatedPagesOnly = choosesSourcePages && repeatingSourcePages != null;

        var file = GetInputFile(configuration.FilePath, configuration.FileContent, methodName);

        return new JobConfiguration.LayerConfiguration
        {
            File = file,
            Password = configuration.Password,
            To = targetPages,
            From = repeatedPagesOnly ? string.Empty : sourcePages,
            Repeat = repeatsSinglePage && IsSinglePageFile(file, configuration.Password) ? "1" : repeatingSourcePages
        };

        static string? GetSelectorOrNull(string? pageSelector)
        {
            return string.IsNullOrEmpty(pageSelector) ? null : pageSelector;
        }
    }

    private static void ValidateLayer(DocumentOverlay configuration)
    {
        ValidateInputSource(configuration.FilePath, configuration.FileContent);

        if (configuration.FileContent != null)
            ValidatePdfFileContent(configuration.FileContent, nameof(DocumentOverlay.FileContent));

        PageSelectorValidator.Validate(configuration.TargetPages, nameof(DocumentOverlay.TargetPages));
        PageSelectorValidator.Validate(configuration.SourcePages, nameof(DocumentOverlay.SourcePages));
        PageSelectorValidator.Validate(configuration.RepeatingSourcePages, nameof(DocumentOverlay.RepeatingSourcePages));
    }

    // An unreadable file, for example one with a wrong password, counts as not a one-page file here:
    // the job then reports it with its usual error message when saving.
    private bool IsSinglePageFile(string inputFile, string? password)
    {
        return QpdfAPI.TryGetPageCount(inputFile, password, InputBuffers) == 1;
    }

    /// <summary>
    /// Extends the current document's XMP metadata by adding content within the <c>rdf:Description</c> tag.
    /// This allows for adding additional descriptive metadata to the PDF, which is useful for compliance standards
    /// like PDF/A or for industry-specific metadata (e.g., ZUGFeRD).
    /// </summary>
    /// <param name="metadata">
    /// A string containing the metadata to add. This metadata must be valid XML content and conform to the
    /// RDF structure required by the PDF XMP metadata specification.
    /// </param>
    public DocumentOperation ExtendMetadata(string metadata)
    {
        if (metadata == null)
            throw new ArgumentNullException(nameof(metadata));

        XmpMetadataExtension.ValidateContent(metadata, nameof(metadata));
        MetadataExtensions.Add(metadata);
        return this;
    }
    
    /// <summary>
    /// Adds an attachment to the document, with specified metadata and configuration options.
    /// </summary>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
    public DocumentOperation AddAttachment(QuestPDF.Infrastructure.DocumentAttachment attachment)
    {
        if (attachment == null)
            throw new ArgumentNullException(nameof(attachment));

        ValidateInputSource(attachment.FilePath, attachment.FileContent);

        // an in-memory attachment has no file name to fall back on: with an empty name, qpdf would name it after the internal input buffer
        if (attachment.FileContent != null && string.IsNullOrEmpty(attachment.AttachmentName))
            throw new ArgumentException("The AttachmentName property is required, and must not be empty, when the attachment is provided with the FileContent property.");

        var inputFile = GetInputFile(attachment.FilePath, attachment.FileContent, nameof(AddAttachment));

        // an in-memory attachment has no file to take the name, dates and MIME type from
        var fileInfo = attachment.FileContent == null ? new FileInfo(inputFile) : null;
        var fileName = fileInfo?.Name ?? attachment.AttachmentName!;
        var currentTime = DateTime.UtcNow;

        Configuration.AddAttachment ??= new List<JobConfiguration.AddDocumentAttachment>();
        Configuration.AddAttachment.Add(new JobConfiguration.AddDocumentAttachment
        {
            // an empty key means the default one: qpdf would take it from the input path, which for an in-memory attachment is the internal input buffer
            Key = string.IsNullOrEmpty(attachment.Key) ? fileName : attachment.Key,
            File = inputFile,
            FileName = attachment.AttachmentName ?? fileName,
            CreationDate = GetFormattedDate(attachment.CreationDate, fileInfo?.CreationTimeUtc ?? currentTime),
            ModificationDate = GetFormattedDate(attachment.ModificationDate, fileInfo?.LastWriteTime ?? currentTime),
            MimeType = attachment.MimeType ?? GetDefaultMimeType(),
            Description = attachment.Description,
            Replace = attachment.Replace ? string.Empty : null,
            Relationship = GetRelationship(attachment.Relationship)
        });

        return this;

        // The attachment name is what the reader of the document sees and saves the file as, so its extension is checked first.
        // The file path is checked next: the name may be a title without an extension, and the file may be stored under another name, such as a temporary one.
        string GetDefaultMimeType()
        {
            return FindMimeType(attachment.AttachmentName)
                ?? FindMimeType(attachment.FilePath)
                ?? "application/octet-stream";
        }

        string? FindMimeType(string? fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return null;

            // an attachment name is a display name, so it may contain characters that are not allowed in a path
            var fileExtension = PathHelpers.GetFileExtension(fileName!);
            fileExtension = fileExtension.TrimStart('.').ToLowerInvariant();
            return MimeHelper.FileExtensionToMimeConversionTable.TryGetValue(fileExtension, out var value) ? value : null;
        }
        
        // A PDF date is written in the Gregorian calendar (ISO 32000, section 7.9.4), also when the current culture uses another one.
        string GetFormattedDate(DateTime? value, DateTime defaultValue)
        {
            var date = (value ?? defaultValue).ToUniversalTime();
            return "D:" + date.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + "Z";
        }
        
        string? GetRelationship(QuestPDF.Infrastructure.DocumentAttachmentRelationship? relationship)
        {
            return relationship switch
            {
                QuestPDF.Infrastructure.DocumentAttachmentRelationship.Data => "/Data",
                QuestPDF.Infrastructure.DocumentAttachmentRelationship.Source => "/Source",
                QuestPDF.Infrastructure.DocumentAttachmentRelationship.Alternative => "/Alternative",
                QuestPDF.Infrastructure.DocumentAttachmentRelationship.Supplement => "/Supplement",
                QuestPDF.Infrastructure.DocumentAttachmentRelationship.Unspecified => "/Unspecified",
                null => null,
                _ => throw new ArgumentOutOfRangeException(nameof(relationship), relationship, null)
            };
        }
    }

    /// <summary>
    /// Saves the document without encryption, so that it opens without a password and without the limits that the encryption placed on printing, copying and editing.
    /// When neither this method nor the Encrypt method is called, the output keeps the encryption of the loaded file.
    /// Both methods set the same thing, the protection of the output, so when both are called, the one called last decides.
    /// </summary>
    /// <remarks>
    /// Digital signatures are not removed, but they do not stay valid: saving a document with this API rewrites the file, which makes its existing signatures invalid.
    /// To remove them, call <see cref="RemoveSignatures"/>.
    /// </remarks>
    public DocumentOperation Decrypt()
    {
        // qpdf applies a configured encryption even when asked to decrypt, so it is dropped here
        Configuration.Encrypt = null;
        Configuration.Decrypt = string.Empty;
        return this;
    }

    /// <summary>
    /// Removes all digital signatures from the document, including signature fields that have not been signed yet.
    /// PDF editors refuse to change a signed or certified document, and this method lifts that lock.
    /// The visual appearance of each signature stays on the page, but it is no longer a signature.
    /// </summary>
    /// <remarks>
    /// <para>Saving a document with this API rewrites the file, which makes its existing signatures invalid. Call this method when the output should not carry them any longer.</para>
    /// <para>The encryption is not affected. To remove the password and the limits on printing, copying and editing, call <see cref="Decrypt"/>.</para>
    /// </remarks>
    public DocumentOperation RemoveSignatures()
    {
        // qpdf names this option after the editing lock of signed files: it removes the signature fields and the certification entries, and leaves the encryption as it is
        Configuration.RemoveRestrictions = string.Empty;
        return this;
    }

    /// <summary>
    /// Encrypts the output, applying specified owner and user passwords along with defined permissions.
    /// It uses 256-bit AES encryption, unless another algorithm is selected with the <see cref="DocumentEncryption.Algorithm"/> property.
    /// When the owner password is not specified, a random one is generated, so the permissions apply to everyone who opens the document.
    /// It replaces the encryption of the loaded file, if any, so calling <see cref="Decrypt"/> first is not needed.
    /// The Encrypt and Decrypt methods set the same thing, the protection of the output, so when more than one of them is called, the last call decides.
    /// With 256-bit encryption, each password may take at most 127 bytes in the UTF-8 encoding, which is 127 characters of plain English text.
    /// </summary>
    /// <example>
    /// <para>operation.Encrypt(new DocumentEncryption { UserPassword = "open-password", AllowPrinting = false });</para>
    /// <para>Please write the type name. The short form, <c>new() { ... }</c>, compiles only with C# 13 or newer: older compilers cannot choose between the overloads of this method.</para>
    /// </example>
    [OverloadResolutionPriority(1)]
    public DocumentOperation Encrypt(DocumentEncryption encryption)
    {
        if (encryption == null)
            throw new ArgumentNullException(nameof(encryption));

        var useAes256 = encryption.Algorithm == DocumentEncryptionAlgorithm.Aes256;
        var useAes128 = encryption.Algorithm == DocumentEncryptionAlgorithm.Aes128;

        if (!useAes256 && !useAes128)
            throw new ArgumentOutOfRangeException(nameof(encryption), encryption.Algorithm, "The Algorithm property has an unsupported value.");

        var hasUserPassword = !string.IsNullOrEmpty(encryption.UserPassword);
        var hasOwnerPassword = !string.IsNullOrEmpty(encryption.OwnerPassword);

        var deniesPermission = !encryption.AllowAnnotation
            || !encryption.AllowAssembly
            || !encryption.AllowContentExtraction
            || !encryption.AllowFillingForms
            || !encryption.AllowModification
            || !encryption.AllowPrinting;

        if (!hasUserPassword && !hasOwnerPassword && !deniesPermission)
        {
            throw new ArgumentException(
                "The encryption configuration does not protect the document: it sets no password and denies no permission. " +
                "Please set the UserPassword property to require a password to open the document, or deny at least one permission.",
                nameof(encryption));
        }

        // PDF readers cannot tell two equal passwords apart: some treat the typed password as the owner password and give full access to the document
        if (deniesPermission && hasOwnerPassword && encryption.OwnerPassword == encryption.UserPassword)
        {
            throw new ArgumentException(
                "The OwnerPassword property must differ from the UserPassword property when any permission is denied. " +
                "With equal passwords, PDF readers may give full access to everyone who opens the document, ignoring the denied permissions. " +
                "To apply the permissions to everyone, leave the OwnerPassword property empty: a random owner password is then generated.",
                nameof(encryption));
        }

        // the same problem, hidden: two longer passwords that start with the same 32 bytes are one password to 128-bit encryption
        if (useAes128 && deniesPermission && hasOwnerPassword && StartWithSameBytes(encryption.OwnerPassword!, encryption.UserPassword ?? string.Empty))
        {
            throw new ArgumentException(
                "The OwnerPassword and UserPassword properties must differ within their first 32 bytes when any permission is denied. " +
                "128-bit encryption uses only the first 32 bytes of each password, so these two passwords work as one password, " +
                "and PDF readers may give full access to everyone who opens the document, ignoring the denied permissions. " +
                "Please change the beginning of one of the passwords, or leave the OwnerPassword property empty: a random owner password is then generated.",
                nameof(encryption));
        }

        if (useAes256)
        {
            ValidatePasswordLength(encryption.UserPassword, nameof(DocumentEncryption.UserPassword));
            ValidatePasswordLength(encryption.OwnerPassword, nameof(DocumentEncryption.OwnerPassword));
        }

        // Either password opens the document, and the permissions bind only those who use the user password.
        // Without an owner password given, a random one is used, so that nobody has it. The alternatives are not safe:
        // with the user password in its place, PDF readers may give full access to everyone who opens the document,
        // and with 256-bit encryption, an empty owner password gives full access without any password.
        var ownerPassword = hasOwnerPassword ? encryption.OwnerPassword! : GenerateRandomPassword();

        var options = new JobConfiguration.EncryptionOptions
        {
            Annotate = FormatBooleanFlag(encryption.AllowAnnotation),
            Assemble = FormatBooleanFlag(encryption.AllowAssembly),
            Extract = FormatBooleanFlag(encryption.AllowContentExtraction),
            Form = FormatBooleanFlag(encryption.AllowFillingForms),
            ModifyOther = FormatBooleanFlag(encryption.AllowModification),
            Print = encryption.AllowPrinting ? "full" : "none",
            CleartextMetadata = encryption.EncryptMetadata ? null : string.Empty,
            UseAES = useAes128 ? "y" : null
        };

        // qpdf selects the key length by the name of the entry that holds the options
        Configuration.Encrypt = new JobConfiguration.EncryptionSettings
        {
            UserPassword = encryption.UserPassword ?? string.Empty,
            OwnerPassword = ownerPassword,
            Options256Bit = useAes256 ? options : null,
            Options128Bit = useAes128 ? options : null
        };

        return this;

        // 24 random bytes give 32 characters of the Base64 alphabet. They are plain ASCII, so every PDF password encoding reads them the same way,
        // and 32 bytes is all that 128-bit encryption uses of a password.
        static string GenerateRandomPassword()
        {
            var bytes = new byte[24];

            using (var generator = RandomNumberGenerator.Create())
                generator.GetBytes(bytes);

            return Convert.ToBase64String(bytes);
        }

        // Tells whether 128-bit encryption may see two passwords as one: it pads or cuts each password to 32 bytes.
        // qpdf cuts after 32 characters when the older PDF text encoding can express the password (one byte per character),
        // and after 32 bytes of UTF-8 otherwise. In both cases, two passwords that become one share their first 32 bytes of UTF-8,
        // so this comparison finds them all. It may also reject a pair that qpdf keeps apart: accented passwords
        // that differ only in the last few of their first 32 characters.
        static bool StartWithSameBytes(string first, string second)
        {
            const int usedLengthInBytes = 32;

            var firstBytes = Encoding.UTF8.GetBytes(first);
            var secondBytes = Encoding.UTF8.GetBytes(second);

            var firstLength = Math.Min(firstBytes.Length, usedLengthInBytes);
            var secondLength = Math.Min(secondBytes.Length, usedLengthInBytes);

            if (firstLength != secondLength)
                return false;

            for (var i = 0; i < firstLength; i++)
            {
                if (firstBytes[i] != secondBytes[i])
                    return false;
            }

            return true;
        }

        // With 256-bit encryption, PDF readers (qpdf included) use only the first 127 bytes of the typed password,
        // as the PDF 2.0 standard requires, while qpdf encrypts the document with the whole password.
        // A longer password would therefore produce a document that cannot be opened with it.
        // 128-bit encryption is not affected: there, both sides use the first 32 bytes.
        static void ValidatePasswordLength(string? password, string propertyName)
        {
            const int maxLengthInBytes = 127;

            if (password == null || Encoding.UTF8.GetByteCount(password) <= maxLengthInBytes)
                return;

            // the message doesn't show the password or its length
            throw new ArgumentException(
                $"The {propertyName} property is too long. With 256-bit encryption, a password may take at most {maxLengthInBytes} bytes in the UTF-8 encoding, " +
                $"which is {maxLengthInBytes} characters of plain English text. PDF readers ignore the rest of a longer password, so the document could not be opened with it.",
                nameof(encryption));
        }
    }

    private static string FormatBooleanFlag(bool value)
    {
        return value ? "y" : "n";
    }
    
    /// <summary>
    /// Creates linearized (web-optimized) output files.
    /// Linearized files are structured to allow compliant PDF readers to begin displaying content before the entire file is downloaded.
    /// Normally, a PDF reader requires the entire file to be present to render content, as essential cross-reference data typically appears at the file’s end.
    /// </summary>
    public DocumentOperation Linearize()
    {
        Configuration.Linearize = string.Empty;
        return this;
    }
    
    /// <summary>
    /// Executes the configured operations on the document and saves the resulting file to the specified path.
    /// </summary>
    /// <remarks>
    /// The output file may be one of the input files, e.g. to modify a document in place.
    /// An existing file is replaced only once the operation succeeds.
    /// </remarks>
    /// <param name="filePath">The path where the output file will be saved.</param>
    /// <exception cref="DocumentOperationException">Thrown when the operation cannot be performed, e.g. when an input file is not a valid PDF document or its password is incorrect.</exception>
    /// <exception cref="DirectoryNotFoundException">Thrown when the directory of the output file does not exist.</exception>
    public void Save(string filePath)
    {
        if (filePath == null)
            throw new ArgumentNullException(nameof(filePath));

        var fullPath = Path.GetFullPath(filePath);
        var directoryPath = Path.GetDirectoryName(fullPath);

        // checked here, because qpdf would report the path of the temporary file
        if (directoryPath != null && !Directory.Exists(directoryPath))
            throw new DirectoryNotFoundException($"Could not find the directory of the output file: {fullPath}");

        // the output is written next to the target first:
        // the target may be one of the inputs, and a failed operation must not remove an existing file.
        // The temporary name is short and doesn't come from the target name, so a long target name stays within the file name length limit.
        var temporaryFileName = Path.ChangeExtension(Path.GetRandomFileName(), ".tmp");
        var temporaryFilePath = Path.Combine(directoryPath ?? fullPath, temporaryFileName);

        try
        {
            Execute(temporaryFilePath, outputStream: null);
            ReplaceFile(temporaryFilePath, fullPath);
        }
        catch (DocumentOperationException exception) when (exception.Message.Contains(temporaryFilePath))
        {
            // qpdf reports the file it could not write, which is the temporary one: the error should name the path passed to this method.
            // The original exception is not attached, so that the temporary path doesn't show up in logs next to the real one.
            throw new DocumentOperationException(exception.Message.Replace(temporaryFilePath, fullPath));
        }
        finally
        {
            if (File.Exists(temporaryFilePath))
                File.Delete(temporaryFilePath);
        }

        static void ReplaceFile(string sourcePath, string targetPath)
        {
            #if NETCOREAPP3_0_OR_GREATER
            File.Move(sourcePath, targetPath, overwrite: true);
            #else
            // older frameworks cannot move a file over an existing one;
            // deleting the target first would lose it when the move then fails
            if (File.Exists(targetPath))
                File.Replace(sourcePath, targetPath, destinationBackupFileName: null, ignoreMetadataErrors: true);
            else
                File.Move(sourcePath, targetPath);
            #endif
        }
    }

    /// <summary>
    /// Executes the configured operations on the document and writes the resulting file to the stream.
    /// The stream is not rewound or closed. If the operation fails, the stream may already contain part of the output.
    /// </summary>
    /// <remarks>
    /// The output is written synchronously. ASP.NET Core doesn't allow synchronous writes to the response body by default,
    /// so to return the document from a web endpoint, call <see cref="Save()"/> and write the resulting byte array asynchronously, or return it as a file result.
    /// </remarks>
    /// <param name="stream">The stream to write the output file to.</param>
    /// <exception cref="DocumentOperationException">Thrown when the operation cannot be performed, e.g. when an input file is not a valid PDF document or its password is incorrect.</exception>
    public void Save(Stream stream)
    {
        if (stream == null)
            throw new ArgumentNullException(nameof(stream));

        if (!stream.CanWrite)
            throw new ArgumentException("The stream must be writable.", nameof(stream));

        Execute(QpdfAPI.OutputBufferReference, stream);
    }

    /// <summary>
    /// Executes the configured operations on the document and returns the resulting file as a byte array.
    /// </summary>
    /// <exception cref="DocumentOperationException">Thrown when the operation cannot be performed, e.g. when an input file is not a valid PDF document or its password is incorrect.</exception>
    public byte[] Save()
    {
        using var memoryStream = new MemoryStream();
        Save(memoryStream);
        return memoryStream.ToArray();
    }

    private void Execute(string outputFile, Stream? outputStream)
    {
        Configuration.OutputFile = outputFile;
        var json = QpdfJobSerializer.Serialize(Configuration);

        Func<byte[], byte[]>? transformMetadata = MetadataExtensions.Count > 0
            ? xmp => XmpMetadataExtension.Extend(xmp, MetadataExtensions)
            : null;

        try
        {
            QpdfAPI.ExecuteJob(json, transformMetadata, InputBuffers, outputStream);
        }
        catch (DocumentOperationException exception) when (exception.Message.Contains(QpdfDuplicateAttachmentHint))
        {
            // qpdf explains how to solve this error with the options of its command line tool: the message should name the matching properties
            throw new DocumentOperationException(exception.Message.Replace(QpdfDuplicateAttachmentHint, DuplicateAttachmentHint));
        }
    }

    private const string QpdfDuplicateAttachmentHint =
        "; use --replace to replace or --key to specify a different key";

    private const string DuplicateAttachmentHint =
        ". To replace an existing attachment, set the Replace property of the new attachment to true. To keep both, give the new attachment a different Key.";

    #region Obsolete

    [Obsolete("This method has been deprecated since version 2026.12. Please use the pageSelector argument of the Load method instead, e.g. Load(filePath, \"1-10\").")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [ExcludeFromCodeCoverage]
    public DocumentOperation TakePages(string pageSelector)
    {
        // a null selector is accepted, as this method was released: it selects all pages of the loaded file
        PageSelectorValidator.Validate(pageSelector, nameof(pageSelector));

        AddLoadedFilePages(pageSelector);
        return this;
    }

    [Obsolete("This method has been renamed since version 2026.12. Please use the Load method. Its second argument is the page selector, so pass the password by name: Load(filePath, password: \"...\").")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [ExcludeFromCodeCoverage]
    public static DocumentOperation LoadFile(string filePath, string? password = null)
    {
        return Load(filePath, password: password);
    }

    [Obsolete("This method has been renamed since version 2026.12. Please use the Merge method.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [ExcludeFromCodeCoverage]
    public DocumentOperation MergeFile(string filePath, string? pageSelector = null)
    {
        return Merge(filePath, pageSelector);
    }

    /// <summary>
    /// Applies an underlay to the document using the specified configuration.
    /// Unlike the <see cref="AddUnderlay(DocumentOverlay)"/> method, when <see cref="LayerConfiguration.SourcePages"/> is not set,
    /// it applies a one-page underlay file to the first page only, and it uses every page of the underlay file once before the <see cref="LayerConfiguration.RepeatSourcePages"/>, if set.
    /// </summary>
    [Obsolete("This method has been deprecated since version 2026.12. Please use the AddUnderlay method. It selects the underlay pages differently when SourcePages is not set, so to keep the current result, set SourcePages = \"1-z\" in that case.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [ExcludeFromCodeCoverage]
    public DocumentOperation UnderlayFile(LayerConfiguration configuration)
    {
        if (configuration == null)
            throw new ArgumentNullException(nameof(configuration));

        Configuration.Underlay ??= new List<JobConfiguration.LayerConfiguration>();
        Configuration.Underlay.Add(configuration.ToJobLayer());
        return this;
    }

    /// <summary>
    /// Applies an overlay to the document using the specified configuration.
    /// Unlike the <see cref="AddOverlay(DocumentOverlay)"/> method, when <see cref="LayerConfiguration.SourcePages"/> is not set,
    /// it applies a one-page overlay file to the first page only, and it uses every page of the overlay file once before the <see cref="LayerConfiguration.RepeatSourcePages"/>, if set.
    /// </summary>
    [Obsolete("This method has been deprecated since version 2026.12. Please use the AddOverlay method. It selects the overlay pages differently when SourcePages is not set, so to keep the current result, set SourcePages = \"1-z\" in that case.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [ExcludeFromCodeCoverage]
    public DocumentOperation OverlayFile(LayerConfiguration configuration)
    {
        if (configuration == null)
            throw new ArgumentNullException(nameof(configuration));

        Configuration.Overlay ??= new List<JobConfiguration.LayerConfiguration>();
        Configuration.Overlay.Add(configuration.ToJobLayer());
        return this;
    }

    /// <summary>
    /// Removes the encryption of the loaded file and all digital signatures, including signature fields that have not been signed yet.
    /// Unlike the <see cref="Decrypt"/> method, it leaves an encryption set with the Encrypt method in place, whichever is called first.
    /// </summary>
    [Obsolete("This method has been deprecated since version 2026.12. It removes both the encryption and the digital signatures. Please use the Decrypt method to remove the encryption and the RemoveSignatures method to remove the signatures. To keep the current result, call Decrypt().RemoveSignatures(), or only RemoveSignatures() when the Encrypt method is also called.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [ExcludeFromCodeCoverage]
    public DocumentOperation RemoveRestrictions()
    {
        Configuration.Decrypt = string.Empty;
        Configuration.RemoveRestrictions = string.Empty;
        return this;
    }

    private const string LayerConfigurationObsoleteMessage =
        "This class has been deprecated since version 2026.12. Please use the DocumentOverlay class from the QuestPDF.Infrastructure namespace, together with the AddOverlay and AddUnderlay methods. The RepeatSourcePages property is named RepeatingSourcePages there.";

    /// <summary>
    /// Represents configuration options for the obsolete OverlayFile and UnderlayFile methods.
    /// </summary>
    [Obsolete(LayerConfigurationObsoleteMessage)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class LayerConfiguration
    {
        /// <inheritdoc cref="DocumentOverlay.FilePath"/>
        public string? FilePath { get; set; }

        /// <inheritdoc cref="DocumentOverlay.TargetPages"/>
        public string? TargetPages { get; set; }

        /// <inheritdoc cref="DocumentOverlay.SourcePages"/>
        public string? SourcePages { get; set; }

        /// <inheritdoc cref="DocumentOverlay.RepeatingSourcePages"/>
        public string? RepeatSourcePages { get; set; }

        // The page selectors go to qpdf as they are, the way the OverlayFile and UnderlayFile methods were released:
        // without source pages, every page of the layer file is used once, in order, followed by the repeated pages, if set.
        // An empty selector selects no pages. The rules that the AddOverlay and AddUnderlay methods apply to the DocumentOverlay class are not used here.
        internal JobConfiguration.LayerConfiguration ToJobLayer()
        {
            // The current class names this property RepeatingSourcePages.
            // It is checked here, so that an error names the property that was set.
            PageSelectorValidator.Validate(RepeatSourcePages, nameof(RepeatSourcePages));

            // unlike the current class, this one takes the file only as a path
            if (FilePath == null)
                throw new ArgumentException("Please specify the FilePath property.");

            // the other settings have the same names in both classes, so they are checked the same way
            ValidateLayer(new DocumentOverlay
            {
                FilePath = FilePath,
                TargetPages = TargetPages,
                SourcePages = SourcePages,
                RepeatingSourcePages = RepeatSourcePages
            });

            return new JobConfiguration.LayerConfiguration
            {
                File = PathHelpers.ResolveResourceFilePath(FilePath!),
                To = TargetPages,
                From = SourcePages,
                Repeat = RepeatSourcePages
            };
        }
    }

    private const string DocumentAttachmentRelationshipObsoleteMessage =
        "This enum has been moved since version 2026.12. Please use the DocumentAttachmentRelationship enum from the QuestPDF.Infrastructure namespace, by removing the 'DocumentOperation.' prefix.";

    private const string DocumentAttachmentObsoleteMessage =
        "This class has been moved since version 2026.12. Please use the DocumentAttachment class from the QuestPDF.Infrastructure namespace, by removing the 'DocumentOperation.' prefix.";

    /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachmentRelationship"/>
    [Obsolete(DocumentAttachmentRelationshipObsoleteMessage)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public enum DocumentAttachmentRelationship
    {
        /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachmentRelationship.Data"/>
        Data,

        /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachmentRelationship.Source"/>
        Source,

        /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachmentRelationship.Alternative"/>
        Alternative,

        /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachmentRelationship.Supplement"/>
        Supplement,

        /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachmentRelationship.Unspecified"/>
        Unspecified
    }

    /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachment"/>
    [Obsolete(DocumentAttachmentObsoleteMessage)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class DocumentAttachment
    {
        /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachment.Key"/>
        public string? Key { get; set; }

        /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachment.FilePath"/>
        public string? FilePath { get; set; }

        /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachment.AttachmentName"/>
        public string? AttachmentName { get; set; }

        /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachment.CreationDate"/>
        public DateTime? CreationDate { get; set; }

        /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachment.ModificationDate"/>
        public DateTime? ModificationDate { get; set; }

        /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachment.MimeType"/>
        public string? MimeType { get; set; }

        /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachment.Description"/>
        public string? Description { get; set; }

        /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachment.Replace"/>
        public bool Replace { get; set; } = true;

        /// <inheritdoc cref="QuestPDF.Infrastructure.DocumentAttachment.Relationship"/>
        public DocumentAttachmentRelationship? Relationship { get; set; } = null;

        // keeps the in-memory content of an attachment converted from the current class; the released class has no such property
        internal byte[]? FileContent { get; set; }

        internal QuestPDF.Infrastructure.DocumentAttachment ToDocumentAttachment()
        {
            return new QuestPDF.Infrastructure.DocumentAttachment
            {
                Key = Key,
                FilePath = FilePath,
                FileContent = FileContent,
                AttachmentName = AttachmentName,
                CreationDate = CreationDate,
                ModificationDate = ModificationDate,
                MimeType = MimeType,
                Description = Description,
                Replace = Replace,
                Relationship = (QuestPDF.Infrastructure.DocumentAttachmentRelationship?)Relationship
            };
        }

        /// <summary>
        /// Converts an attachment of the current <see cref="QuestPDF.Infrastructure.DocumentAttachment"/> class to this obsolete class.
        /// </summary>
        /// <remarks>
        /// This conversion makes the compiler choose the current AddAttachment overload for an argument written as <c>new() { ... }</c>.
        /// Without it, such a call would be ambiguous between the current and the obsolete overload, and existing code would stop compiling.
        /// </remarks>
        public static implicit operator DocumentAttachment(QuestPDF.Infrastructure.DocumentAttachment attachment)
        {
            if (attachment == null)
                return null!;

            return new DocumentAttachment
            {
                Key = attachment.Key,
                FilePath = attachment.FilePath,
                FileContent = attachment.FileContent,
                AttachmentName = attachment.AttachmentName,
                CreationDate = attachment.CreationDate,
                ModificationDate = attachment.ModificationDate,
                MimeType = attachment.MimeType,
                Description = attachment.Description,
                Replace = attachment.Replace,
                Relationship = (DocumentAttachmentRelationship?)attachment.Relationship
            };
        }
    }

    /// <summary>
    /// Adds an attachment to the document, with specified metadata and configuration options.
    /// </summary>
    [Obsolete(DocumentAttachmentObsoleteMessage)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [ExcludeFromCodeCoverage]
    public DocumentOperation AddAttachment(DocumentAttachment attachment)
    {
        if (attachment == null)
            throw new ArgumentNullException(nameof(attachment));

        return AddAttachment(attachment.ToDocumentAttachment());
    }

    private const string EncryptionBaseObsoleteMessage =
        "This class has been deprecated since version 2026.12. Please use the DocumentEncryption class.";

    private const string Encryption40BitObsoleteMessage =
        "40-bit encryption has been deprecated since version 2026.12, because it does not protect the document: it can be decrypted within minutes, regardless of the password. " +
        "Please use the DocumentEncryption class, which uses 256-bit AES encryption by default.";

    private const string Encryption128BitObsoleteMessage =
        "This class has been deprecated since version 2026.12. Please use the DocumentEncryption class. " +
        "It uses 256-bit AES encryption by default, so to keep the current result, set Algorithm = DocumentEncryptionAlgorithm.Aes128.";

    private const string Encryption256BitObsoleteMessage =
        "This class has been deprecated since version 2026.12. Please use the DocumentEncryption class, which uses the same 256-bit AES encryption by default.";

    [Obsolete(EncryptionBaseObsoleteMessage)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class EncryptionBase
    {
        /// <summary>
        /// The user password for the PDF, allowing restricted access based on encryption settings. 
        /// May be left null to enable opening the PDF without a password, though this may restrict certain operations.
        /// With 256-bit encryption, it may take at most 127 bytes in the UTF-8 encoding, which is 127 characters of plain English text.
        /// </summary>
        public string? UserPassword { get; set; }

        /// <summary>
        /// The owner password for the PDF, granting full access to all document features. This property is required.
        /// An empty owner password is considered insecure, as is using the same value for both user and owner passwords.
        /// With 256-bit encryption, it may take at most 127 bytes in the UTF-8 encoding, which is 127 characters of plain English text.
        /// </summary>
        public string OwnerPassword { get; set; }
    }

    [Obsolete(Encryption40BitObsoleteMessage)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class Encryption40Bit : EncryptionBase
    {
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.annotation"]/*' />
        public bool AllowAnnotation { get; set; } = true;

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.contentExtraction"]/*' />
        public bool AllowContentExtraction { get; set; } = true;

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.modification"]/*' />
        public bool AllowModification { get; set; } = true;

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.printing"]/*' />
        public bool AllowPrinting { get; set; } = true;
    }

    [Obsolete(Encryption128BitObsoleteMessage)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class Encryption128Bit : EncryptionBase
    {
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.annotation"]/*' />
        public bool AllowAnnotation { get; set; } = true;

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.assembly"]/*' />
        public bool AllowAssembly { get; set; } = true;

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.contentExtraction"]/*' />
        public bool AllowContentExtraction { get; set; } = true;

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.fillingForms"]/*' />
        public bool AllowFillingForms { get; set; } = true;

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.modification"]/*' />
        public bool AllowModification { get; set; } = true;

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.printing"]/*' />
        public bool AllowPrinting { get; set; } = true;

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.encryptMetadata"]/*' />
        public bool EncryptMetadata { get; set; } = true;
    }

    [Obsolete(Encryption256BitObsoleteMessage)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class Encryption256Bit : EncryptionBase
    {
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.annotation"]/*' />
        public bool AllowAnnotation { get; set; } = true;

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.assembly"]/*' />
        public bool AllowAssembly { get; set; } = true;

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.contentExtraction"]/*' />
        public bool AllowContentExtraction { get; set; } = true;

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.fillingForms"]/*' />
        public bool AllowFillingForms { get; set; } = true;

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.modification"]/*' />
        public bool AllowModification { get; set; } = true;

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.printing"]/*' />
        public bool AllowPrinting { get; set; } = true;

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.encryptMetadata"]/*' />
        public bool EncryptMetadata { get; set; } = true;
    }

    /// <summary>
    /// Encrypts the output using 40-bit encryption, applying specified owner and user passwords along with defined permissions.
    /// This encryption does not protect the document: it can be decrypted within minutes, regardless of the password.
    /// </summary>
    [Obsolete(Encryption40BitObsoleteMessage)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [ExcludeFromCodeCoverage]
    public DocumentOperation Encrypt(Encryption40Bit encryption)
    {
        if (encryption == null)
            throw new ArgumentNullException(nameof(encryption));

        if (encryption.OwnerPassword == null)
            throw new ArgumentException("The OwnerPassword property is required to encrypt the document.", nameof(encryption));

        Configuration.Encrypt = new JobConfiguration.EncryptionSettings
        {
            UserPassword = encryption.UserPassword ?? string.Empty,
            OwnerPassword = encryption.OwnerPassword,
            Options40Bit = new JobConfiguration.Encryption40Bit
            {
                Annotate = FormatBooleanFlag(encryption.AllowAnnotation),
                Extract = FormatBooleanFlag(encryption.AllowContentExtraction),
                Modify = encryption.AllowModification ? null : "none",
                Print = encryption.AllowPrinting ? null : "none",
            }
        };

        return this;
    }

    /// <summary>
    /// Encrypts the output using 128-bit AES encryption, applying specified owner and user passwords along with defined permissions.
    /// </summary>
    [Obsolete(Encryption128BitObsoleteMessage)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [ExcludeFromCodeCoverage]
    public DocumentOperation Encrypt(Encryption128Bit encryption)
    {
        if (encryption == null)
            throw new ArgumentNullException(nameof(encryption));

        return Encrypt(new DocumentEncryption
        {
            Algorithm = DocumentEncryptionAlgorithm.Aes128,
            UserPassword = encryption.UserPassword,
            OwnerPassword = encryption.OwnerPassword,
            AllowAnnotation = encryption.AllowAnnotation,
            AllowAssembly = encryption.AllowAssembly,
            AllowContentExtraction = encryption.AllowContentExtraction,
            AllowFillingForms = encryption.AllowFillingForms,
            AllowModification = encryption.AllowModification,
            AllowPrinting = encryption.AllowPrinting,
            EncryptMetadata = encryption.EncryptMetadata
        });
    }

    /// <summary>
    /// Encrypts the output using 256-bit AES encryption, applying specified owner and user passwords along with defined permissions.
    /// </summary>
    [Obsolete(Encryption256BitObsoleteMessage)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [ExcludeFromCodeCoverage]
    public DocumentOperation Encrypt(Encryption256Bit encryption)
    {
        if (encryption == null)
            throw new ArgumentNullException(nameof(encryption));

        return Encrypt(new DocumentEncryption
        {
            Algorithm = DocumentEncryptionAlgorithm.Aes256,
            UserPassword = encryption.UserPassword,
            OwnerPassword = encryption.OwnerPassword,
            AllowAnnotation = encryption.AllowAnnotation,
            AllowAssembly = encryption.AllowAssembly,
            AllowContentExtraction = encryption.AllowContentExtraction,
            AllowFillingForms = encryption.AllowFillingForms,
            AllowModification = encryption.AllowModification,
            AllowPrinting = encryption.AllowPrinting,
            EncryptMetadata = encryption.EncryptMetadata
        });
    }

    #endregion
}
