using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Helpers;
using QuestPDF.Qpdf;

namespace QuestPDF.Fluent;

/// <summary>
/// Provides functionality for performing various operations on PDF documents, including loading, merging, overlaying, underlaying, selecting specific pages, adding attachments, and applying encryption settings.
/// </summary>
public sealed class DocumentOperation
{
    /// <summary>
    /// Represents configuration options for applying an overlay or underlay to a PDF document using qpdf.
    /// </summary>
    public sealed class LayerConfiguration
    {
        /// <summary>
        /// The file path of the overlay or underlay PDF file to be used.
        /// To pass the file from memory, use <see cref="FileContent"/> instead.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
        public string? FilePath { get; set; }

        /// <summary>
        /// The overlay or underlay PDF file, passed from memory instead of <see cref="FilePath"/>.
        /// The array is read only when the operation is saved, so don't change it before then.
        /// </summary>
        public byte[]? FileContent { get; set; }

        /// <summary>
        /// Specifies the range of pages in the output document where the overlay or underlay will be applied.
        /// If not specified, the overlay or underlay is applied to all output pages.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.pageSelector"]/*' />
        public string? TargetPages { get; set; }

        /// <summary>
        /// Specifies the range of pages in the overlay or underlay file to be used initially, each page once.
        /// When neither this property nor <see cref="RepeatSourcePages"/> is set, all pages of the overlay or underlay file are used in sequence,
        /// and the last one repeats on the remaining target pages, so for example a one-page watermark covers every page.
        /// When only <see cref="RepeatSourcePages"/> is set, no pages are used initially.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.pageSelector"]/*' />
        public string? SourcePages { get; set; }

        /// <summary>
        /// Specifies an optional range of pages in the overlay or underlay file that will repeat after the initial source pages are exhausted.
        /// Useful for repeating certain pages of the overlay or underlay file across multiple pages of the output.
        /// When <see cref="SourcePages"/> is not set, only these pages are used, for example to draw a single page of the overlay or underlay file on every target page.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.pageSelector"]/*' />
        public string? RepeatSourcePages { get; set; }

        /// <summary>
        /// The password for the overlay or underlay PDF file, if it is password-protected. Optional.
        /// </summary>
        public string? Password { get; set; }
    }

    public enum DocumentAttachmentRelationship
    {
        /// <summary>
        /// Indicates data files relevant to the document (e.g., supporting datasets or data tables).
        /// </summary>
        Data,
        
        /// <summary>
        /// Represents a source file directly used to create the document.
        /// </summary>
        Source,
        
        /// <summary>
        /// An alternative representation of the document content (e.g., XML, HTML).
        /// </summary>
        Alternative,
        
        /// <summary>
        /// A file supplementing the content, like additional resources.
        /// </summary>
        Supplement,
        
        /// <summary>
        /// No specific relationship is defined.
        /// </summary>
        Unspecified
    }
    
    public sealed class DocumentAttachment
    {
        /// <summary>
        /// Sets the key for the attachment, specific to the PDF format.
        /// Defaults to the file name without its path, or to <see cref="AttachmentName"/> when <see cref="FileContent"/> is used.
        /// </summary>
        public string? Key { get; set; }
    
        /// <summary>
        /// The file path of the attachment. Ensure that the specified file exists.
        /// To pass the file from memory, use <see cref="FileContent"/> instead.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
        public string? FilePath { get; set; }

        /// <summary>
        /// The attachment, passed from memory instead of <see cref="FilePath"/>.
        /// Requires <see cref="AttachmentName"/>. The creation and modification dates default to the current time.
        /// The array is read only when the operation is saved, so don't change it before then.
        /// </summary>
        public byte[]? FileContent { get; set; }

        /// <summary>
        /// Specifies the display name for the attachment.
        /// This name is typically shown to the user and used by most graphical PDF viewers when saving the file.
        /// Defaults to the file name without its path. Required when <see cref="FileContent"/> is used.
        /// </summary>
        public string? AttachmentName { get; set; }
    
        /// <summary>
        /// Specifies the creation date of the attachment. 
        /// Defaults to the file's creation time.
        /// </summary>
        public DateTime? CreationDate { get; set; }
    
        /// <summary>
        /// Specifies the modification date of the attachment.
        /// Defaults to the file's last modified time.
        /// </summary>
        public DateTime? ModificationDate { get; set; }
    
        /// <summary>
        /// Specifies the MIME type of the attachment, such as "text/plain", "application/pdf", "image/png", etc.
        /// Defaults to the type matching the file extension, or to "application/octet-stream" when the extension is unknown.
        /// </summary>
        public string? MimeType { get; set; }
    
        /// <summary>
        /// Sets a description for the attachment, which may be displayed by some PDF viewers.
        /// </summary>
        public string? Description { get; set; }
    
        /// <summary>
        /// Indicates whether to replace an existing attachment with the same key.
        /// If false, an exception is thrown if an attachment with the same key already exists.
        /// </summary>
        public bool Replace { get; set; } = true;
        
        /// <summary>
        /// Specifies the relationship of the embedded file to the document for PDF/A-3b compliance.
        /// </summary>
        public DocumentAttachmentRelationship? Relationship { get; set; } = null;
    }

    public class EncryptionBase
    {
        /// <summary>
        /// The user password for the PDF, allowing restricted access based on encryption settings. 
        /// May be left null to enable opening the PDF without a password, though this may restrict certain operations.
        /// </summary>
        public string? UserPassword { get; set; }
        
        /// <summary>
        /// The owner password for the PDF, granting full access to all document features. This property is required.
        /// An empty owner password is considered insecure, as is using the same value for both user and owner passwords.
        /// </summary>
        public string OwnerPassword { get; set; }
    }
    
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
    /// <param name="pageSelector">An optional page selector to specify the range of pages to take from the file. If not provided, all pages are used.</param>
    /// <param name="password">The password for the PDF file, if it is password-protected. Optional.</param>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.pageSelector"]/*' />
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
    public static DocumentOperation Load(string filePath, string? pageSelector = null, string? password = null)
    {
        if (filePath == null)
            throw new ArgumentNullException(nameof(filePath));

        PageSelectorValidator.Validate(pageSelector, nameof(pageSelector));

        var operation = new DocumentOperation();
        operation.LoadInputFile(PathHelpers.ResolveResourceFilePath(filePath), pageSelector, password);
        return operation;
    }

    /// <summary>
    /// Loads a PDF file from memory for processing, enabling operations such as merging, overlaying or underlaying content, selecting pages, adding attachments, and encrypting.
    /// </summary>
    /// <param name="fileContent">The PDF file. The array is read only when the operation is saved, so don't change it before then.</param>
    /// <param name="pageSelector">An optional page selector to specify the range of pages to take from the file. If not provided, all pages are used.</param>
    /// <param name="password">The password for the PDF file, if it is password-protected. Optional.</param>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.pageSelector"]/*' />
    public static DocumentOperation Load(byte[] fileContent, string? pageSelector = null, string? password = null)
    {
        if (fileContent == null)
            throw new ArgumentNullException(nameof(fileContent));

        ValidatePdfFileContent(fileContent, nameof(fileContent));
        PageSelectorValidator.Validate(pageSelector, nameof(pageSelector));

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

    private void AddLoadedFilePages(string pageSelector)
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
    /// </summary>
    /// <param name="filePath">The path to the PDF file to be merged.</param>
    /// <param name="pageSelector">An optional page selector to specify the range of pages to merge. If not provided, all pages will be merged.</param>
    /// <param name="password">The password for the PDF file, if it is password-protected. Optional.</param>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.pageSelector"]/*' />
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
    public DocumentOperation Merge(string filePath, string? pageSelector = null, string? password = null)
    {
        if (filePath == null)
            throw new ArgumentNullException(nameof(filePath));

        PageSelectorValidator.Validate(pageSelector, nameof(pageSelector));

        return MergeInputFile(PathHelpers.ResolveResourceFilePath(filePath), pageSelector, password);
    }

    /// <summary>
    /// Merges pages from a PDF file in memory into the current document, according to the provided page selection.
    /// </summary>
    /// <param name="fileContent">The PDF file. The array is read only when the operation is saved, so don't change it before then.</param>
    /// <param name="pageSelector">An optional page selector to specify the range of pages to merge. If not provided, all pages will be merged.</param>
    /// <param name="password">The password for the PDF file, if it is password-protected. Optional.</param>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.pageSelector"]/*' />
    public DocumentOperation Merge(byte[] fileContent, string? pageSelector = null, string? password = null)
    {
        if (fileContent == null)
            throw new ArgumentNullException(nameof(fileContent));

        ValidatePdfFileContent(fileContent, nameof(fileContent));
        PageSelectorValidator.Validate(pageSelector, nameof(pageSelector));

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
    /// Unless the underlay pages are selected, they are applied in order and the last one repeats, so for example a one-page underlay covers every page.
    /// </summary>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
    public DocumentOperation Underlay(LayerConfiguration configuration)
    {
        if (configuration == null)
            throw new ArgumentNullException(nameof(configuration));

        Configuration.Underlay ??= new List<JobConfiguration.LayerConfiguration>();

        Configuration.Underlay.Add(CreateLayer(configuration, nameof(Underlay)));

        return this;
    }

    /// <summary>
    /// Draws the pages of the specified PDF file beneath the pages of the document, where they may be obscured by the original content.
    /// The underlay pages are applied in order and the last one repeats, so for example a one-page underlay covers every page.
    /// To select the underlay pages or the target pages, or to pass a password, use the overload that takes a <see cref="LayerConfiguration"/>.
    /// </summary>
    /// <param name="filePath">The path to the PDF file to draw beneath the pages.</param>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
    public DocumentOperation Underlay(string filePath)
    {
        if (filePath == null)
            throw new ArgumentNullException(nameof(filePath));

        return Underlay(new LayerConfiguration { FilePath = filePath });
    }

    /// <summary>
    /// Draws the pages of a PDF file in memory beneath the pages of the document, where they may be obscured by the original content.
    /// The underlay pages are applied in order and the last one repeats, so for example a one-page underlay covers every page.
    /// To select the underlay pages or the target pages, or to pass a password, use the overload that takes a <see cref="LayerConfiguration"/>.
    /// </summary>
    /// <param name="fileContent">The PDF file to draw beneath the pages. The array is read only when the operation is saved, so don't change it before then.</param>
    public DocumentOperation Underlay(byte[] fileContent)
    {
        if (fileContent == null)
            throw new ArgumentNullException(nameof(fileContent));

        ValidatePdfFileContent(fileContent, nameof(fileContent));

        return Underlay(new LayerConfiguration { FileContent = fileContent });
    }

    /// <summary>
    /// Applies an overlay to the document using the specified configuration.
    /// The overlay pages are drawn on top of the target pages in the output file, potentially obscuring the original content.
    /// Unless the overlay pages are selected, they are applied in order and the last one repeats, so for example a one-page watermark covers every page.
    /// </summary>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
    public DocumentOperation Overlay(LayerConfiguration configuration)
    {
        if (configuration == null)
            throw new ArgumentNullException(nameof(configuration));

        Configuration.Overlay ??= new List<JobConfiguration.LayerConfiguration>();

        Configuration.Overlay.Add(CreateLayer(configuration, nameof(Overlay)));

        return this;
    }

    /// <summary>
    /// Draws the pages of the specified PDF file on top of the pages of the document, where they may obscure the original content.
    /// The overlay pages are applied in order and the last one repeats, so for example a one-page watermark covers every page.
    /// To select the overlay pages or the target pages, or to pass a password, use the overload that takes a <see cref="LayerConfiguration"/>.
    /// </summary>
    /// <param name="filePath">The path to the PDF file to draw on top of the pages.</param>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
    public DocumentOperation Overlay(string filePath)
    {
        if (filePath == null)
            throw new ArgumentNullException(nameof(filePath));

        return Overlay(new LayerConfiguration { FilePath = filePath });
    }

    /// <summary>
    /// Draws the pages of a PDF file in memory on top of the pages of the document, where they may obscure the original content.
    /// The overlay pages are applied in order and the last one repeats, so for example a one-page watermark covers every page.
    /// To select the overlay pages or the target pages, or to pass a password, use the overload that takes a <see cref="LayerConfiguration"/>.
    /// </summary>
    /// <param name="fileContent">The PDF file to draw on top of the pages. The array is read only when the operation is saved, so don't change it before then.</param>
    public DocumentOperation Overlay(byte[] fileContent)
    {
        if (fileContent == null)
            throw new ArgumentNullException(nameof(fileContent));

        ValidatePdfFileContent(fileContent, nameof(fileContent));

        return Overlay(new LayerConfiguration { FileContent = fileContent });
    }

    private JobConfiguration.LayerConfiguration CreateLayer(LayerConfiguration configuration, string methodName)
    {
        ValidateInputSource(configuration.FilePath, configuration.FileContent);

        if (configuration.FileContent != null)
            ValidatePdfFileContent(configuration.FileContent, nameof(LayerConfiguration.FileContent));

        PageSelectorValidator.Validate(configuration.TargetPages, nameof(LayerConfiguration.TargetPages));
        PageSelectorValidator.Validate(configuration.SourcePages, nameof(LayerConfiguration.SourcePages));
        PageSelectorValidator.Validate(configuration.RepeatSourcePages, nameof(LayerConfiguration.RepeatSourcePages));

        // qpdf applies each layer page once and then stops,
        // so without selected layer pages, the last one repeats on the remaining target pages
        var repeatLastPage = configuration.SourcePages == null && configuration.RepeatSourcePages == null;

        // qpdf uses all layer pages once before the repeated ones, unless the initial pages are explicitly empty
        var repeatedPagesOnly = configuration.SourcePages == null && configuration.RepeatSourcePages != null;

        return new JobConfiguration.LayerConfiguration
        {
            File = GetInputFile(configuration.FilePath, configuration.FileContent, methodName),
            Password = configuration.Password,
            To = configuration.TargetPages,
            From = repeatedPagesOnly ? string.Empty : configuration.SourcePages,
            Repeat = repeatLastPage ? "z" : configuration.RepeatSourcePages
        };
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
    public DocumentOperation AddAttachment(DocumentAttachment attachment)
    {
        if (attachment == null)
            throw new ArgumentNullException(nameof(attachment));

        ValidateInputSource(attachment.FilePath, attachment.FileContent);

        if (attachment.FileContent != null && attachment.AttachmentName == null)
            throw new ArgumentException("The AttachmentName property is required when the attachment is provided with the FileContent property.");

        var inputFile = GetInputFile(attachment.FilePath, attachment.FileContent, nameof(AddAttachment));

        // an in-memory attachment has no file to take the name, dates and MIME type from
        var fileInfo = attachment.FileContent == null ? new FileInfo(inputFile) : null;
        var fileName = fileInfo?.Name ?? attachment.AttachmentName!;
        var currentTime = DateTime.UtcNow;

        Configuration.AddAttachment ??= new List<JobConfiguration.AddDocumentAttachment>();
        Configuration.AddAttachment.Add(new JobConfiguration.AddDocumentAttachment
        {
            Key = attachment.Key ?? fileName,
            File = inputFile,
            FileName = attachment.AttachmentName ?? fileName,
            CreationDate = GetFormattedDate(attachment.CreationDate, fileInfo?.CreationTimeUtc ?? currentTime),
            ModificationDate = GetFormattedDate(attachment.ModificationDate, fileInfo?.LastWriteTime ?? currentTime),
            MimeType = attachment.MimeType ?? GetDefaultMimeType(attachment.FilePath ?? attachment.AttachmentName!),
            Description = attachment.Description,
            Replace = attachment.Replace ? string.Empty : null,
            Relationship = GetRelationship(attachment.Relationship)
        });

        return this;

        string GetDefaultMimeType(string fileName)
        {
            var fileExtension = Path.GetExtension(fileName);
            fileExtension = fileExtension.TrimStart('.').ToLowerInvariant();
            return MimeHelper.FileExtensionToMimeConversionTable.TryGetValue(fileExtension, out var value) ? value : "application/octet-stream";
        }
        
        string GetFormattedDate(DateTime? value, DateTime defaultValue)
        {
            return $"D:{(value ?? defaultValue).ToUniversalTime():yyyyMMddHHmmss}Z";
        }
        
        string? GetRelationship(DocumentAttachmentRelationship? relationship)
        {
            return relationship switch
            {
                DocumentAttachmentRelationship.Data => "/Data",
                DocumentAttachmentRelationship.Source => "/Source",
                DocumentAttachmentRelationship.Alternative => "/Alternative",
                DocumentAttachmentRelationship.Supplement => "/Supplement",
                DocumentAttachmentRelationship.Unspecified => "/Unspecified",
                null => null,
                _ => throw new ArgumentOutOfRangeException(nameof(relationship), relationship, null)
            };
        }
    }

    /// <summary>
    /// Removes any existing encryption from the current PDF document, effectively making it accessible without a password or encryption restrictions.
    /// When both this method and the Encrypt method are called, the one called last decides whether the output is encrypted.
    /// </summary>
    public DocumentOperation Decrypt()
    {
        // qpdf applies a configured encryption even when asked to decrypt, so it is dropped here
        Configuration.Encrypt = null;
        Configuration.Decrypt = string.Empty;
        return this;
    }
    
    /// <summary>
    /// Removes security restrictions associated with digitally signed PDF files, to allow free editing of previously signed or encrypted files.
    /// It also removes the encryption of the loaded file, so calling <see cref="Decrypt"/> as well is not needed.
    /// The output can still be encrypted with the Encrypt method.
    /// This option invalidates and disables any digital signatures but leaves their visual appearances intact.
    /// </summary>
    public DocumentOperation RemoveRestrictions()
    {
        Configuration.Decrypt = string.Empty;
        Configuration.RemoveRestrictions = string.Empty;
        return this;
    }
    
    /// <summary>
    /// Encrypts the document using 40-bit encryption, applying specified owner and user passwords along with defined permissions.
    /// When encryption is set more than once, the last call decides how the output is encrypted.
    /// </summary>
    public DocumentOperation Encrypt(Encryption40Bit encryption)
    {
        ValidateEncryption(encryption);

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
    /// Encrypts the document using 128-bit encryption, applying specified owner and user passwords along with defined permissions.
    /// When encryption is set more than once, the last call decides how the output is encrypted.
    /// </summary>
    public DocumentOperation Encrypt(Encryption128Bit encryption)
    {
        ValidateEncryption(encryption);

        Configuration.Encrypt = new JobConfiguration.EncryptionSettings
        {
            UserPassword = encryption.UserPassword ?? string.Empty,
            OwnerPassword = encryption.OwnerPassword,
            Options128Bit = new JobConfiguration.Encryption128Bit
            {
                Annotate = FormatBooleanFlag(encryption.AllowAnnotation),
                Assemble = FormatBooleanFlag(encryption.AllowAssembly),
                Extract = FormatBooleanFlag(encryption.AllowContentExtraction),
                Form = FormatBooleanFlag(encryption.AllowFillingForms),
                ModifyOther = FormatBooleanFlag(encryption.AllowModification),
                Print = encryption.AllowPrinting ? "full" : "none",
                CleartextMetadata = encryption.EncryptMetadata ? null : string.Empty
            }
        };
        
        return this;
    }
    
    /// <summary>
    /// Encrypts the document using 256-bit encryption, applying specified owner and user passwords along with defined permissions.
    /// When encryption is set more than once, the last call decides how the output is encrypted.
    /// </summary>
    public DocumentOperation Encrypt(Encryption256Bit encryption)
    {
        ValidateEncryption(encryption);

        // unlike the older methods, 256-bit encryption doesn't use the user password in place of an empty owner password,
        // so the document would open with full rights without any password (qpdf rejects it only when the document is saved)
        if (encryption.OwnerPassword.Length == 0 && !string.IsNullOrEmpty(encryption.UserPassword))
        {
            throw new ArgumentException(
                "The OwnerPassword property must not be empty when the UserPassword property is set. " +
                "With 256-bit encryption, an empty owner password would let anyone open the document with full rights, without any password.",
                nameof(encryption));
        }

        Configuration.Encrypt = new JobConfiguration.EncryptionSettings
        {
            UserPassword = encryption.UserPassword ?? string.Empty,
            OwnerPassword = encryption.OwnerPassword,
            Options256Bit = new JobConfiguration.Encryption256Bit
            {
                Annotate = FormatBooleanFlag(encryption.AllowAnnotation),
                Assemble = FormatBooleanFlag(encryption.AllowAssembly),
                Extract = FormatBooleanFlag(encryption.AllowContentExtraction),
                Form = FormatBooleanFlag(encryption.AllowFillingForms),
                ModifyOther = FormatBooleanFlag(encryption.AllowModification),
                Print = encryption.AllowPrinting ? "full" : "none",
                CleartextMetadata = encryption.EncryptMetadata ? null : string.Empty
            }
        };
        
        return this;
    }

    private static void ValidateEncryption(EncryptionBase encryption)
    {
        if (encryption == null)
            throw new ArgumentNullException(nameof(encryption));

        if (encryption.OwnerPassword == null)
            throw new ArgumentException("The OwnerPassword property is required to encrypt the document.", nameof(encryption));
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
        // the target may be one of the inputs, and a failed operation must not remove an existing file
        var temporaryFilePath = $"{fullPath}.{Guid.NewGuid():N}.tmp";

        try
        {
            Execute(temporaryFilePath, outputStream: null);
            ReplaceFile(temporaryFilePath, fullPath);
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

        QpdfAPI.ExecuteJob(json, transformMetadata, InputBuffers, outputStream);
    }

    #region Obsolete

    [Obsolete("This method has been deprecated since version 2026.12. Please use the pageSelector argument of the Load method instead, e.g. Load(filePath, \"1-10\").")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [ExcludeFromCodeCoverage]
    public DocumentOperation TakePages(string pageSelector)
    {
        if (pageSelector == null)
            throw new ArgumentNullException(nameof(pageSelector));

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

    [Obsolete("This method has been renamed since version 2026.12. Please use the Underlay method.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [ExcludeFromCodeCoverage]
    public DocumentOperation UnderlayFile(LayerConfiguration configuration)
    {
        return Underlay(configuration);
    }

    [Obsolete("This method has been renamed since version 2026.12. Please use the Overlay method.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [ExcludeFromCodeCoverage]
    public DocumentOperation OverlayFile(LayerConfiguration configuration)
    {
        return Overlay(configuration);
    }

    #endregion
}
