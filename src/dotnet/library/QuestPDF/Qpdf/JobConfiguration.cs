using System.Collections.Generic;

namespace QuestPDF.Qpdf;

#if NET5_0_OR_GREATER
using Name = System.Text.Json.Serialization.JsonPropertyNameAttribute;
#else
using Name = SimpleJsonPropertyNameAttribute;
#endif

sealed class JobConfiguration
{
    [Name("inputFile")] public string InputFile { get; set; }
    [Name("password")] public string? Password { get; set; }
    
    [Name("outputFile")] public string OutputFile { get; set; }
    
    [Name("pages")] public ICollection<PageConfiguration>? Pages { get; set; }
    [Name("overlay")] public ICollection<LayerConfiguration>? Overlay { get; set; }
    [Name("underlay")] public ICollection<LayerConfiguration>? Underlay { get; set; }

    [Name("addAttachment")] public ICollection<AddDocumentAttachment>? AddAttachment { get; set; }
    
    [Name("encrypt")] public EncryptionSettings? Encrypt { get; set; }

    /// <summary>
    /// qpdf refuses to write a document encrypted with the insecure RC4 algorithm unless this flag is set.
    /// It is set only for 40-bit encryption, which always uses RC4. For any other encryption, qpdf then rejects a job that would use RC4,
    /// so 128-bit encryption can never fall back to it. Keeping the RC4 encryption of a loaded file doesn't need the flag.
    /// </summary>
    [Name("allowWeakCrypto")] public string? AllowWeakCrypto => Encrypt?.Options40Bit != null ? string.Empty : null;
    [Name("decrypt")] public string? Decrypt { get; set; } 
    [Name("removeRestrictions")] public string? RemoveRestrictions { get; set; } 
    [Name("linearize")] public string? Linearize { get; set; }
    [Name("newlineBeforeEndstream")] public string? NewlineBeforeEndstream { get; set; } = string.Empty;
    
    [Name("keepFilesOpen")] public string? KeepFilesOpen { get; set; } = "n";
    
    internal sealed class PageConfiguration
    {
        [Name("file")] public string File { get; set; }
        [Name("password")] public string? Password { get; set; }
        [Name("range")] public string? Range { get; set; }
    }
    
    internal sealed class LayerConfiguration
    {
        [Name("file")] public string File { get; set; }
        [Name("password")] public string? Password { get; set; }
        [Name("to")] public string? To { get; set; }
        [Name("from")] public string? From { get; set; }
        [Name("repeat")] public string? Repeat { get; set; }
    }
    
    public sealed class AddDocumentAttachment
    {
        [Name("key")] public string Key { get; set; }
        [Name("file")] public string File { get; set; }
        [Name("filename")] public string? FileName { get; set; }
        [Name("creationdate")] public string? CreationDate { get; set; }
        [Name("moddate")] public string? ModificationDate { get; set; }
        [Name("mimetype")] public string? MimeType { get; set; }
        [Name("description")] public string? Description { get; set; }
        [Name("replace")] public string? Replace { get; set; }
        [Name("relationship")] public string? Relationship { get; set; }
    }

    public sealed class EncryptionSettings
    {
        [Name("userPassword")] public string? UserPassword { get; set; }
        [Name("ownerPassword")] public string OwnerPassword { get; set; }
        
        [Name("40bit")] public Encryption40Bit? Options40Bit { get; set; }
        [Name("128bit")] public EncryptionOptions? Options128Bit { get; set; }
        [Name("256bit")] public EncryptionOptions? Options256Bit { get; set; }
    }
    
    public sealed class Encryption40Bit
    {
        [Name("annotate")] public string Annotate { get; set; }
        [Name("extract")] public string Extract { get; set; }
        [Name("modify")] public string? Modify { get; set; }
        [Name("print")] public string? Print { get; set; }
    }

    /// <summary>
    /// The options of 128-bit and 256-bit encryption, which qpdf takes in the same form.
    /// </summary>
    public sealed class EncryptionOptions
    {
        [Name("annotate")] public string Annotate { get; set; }
        [Name("assemble")] public string Assemble { get; set; }
        [Name("extract")] public string Extract { get; set; }
        [Name("form")] public string Form { get; set; }
        [Name("modifyOther")] public string ModifyOther { get; set; }
        [Name("print")] public string? Print { get; set; }
        [Name("cleartextMetadata")] public string? CleartextMetadata { get; set; }

        /// <summary>
        /// For 128-bit encryption only: it selects the AES algorithm. Without it, qpdf would use the insecure RC4 algorithm,
        /// and rejects the job because <see cref="JobConfiguration.AllowWeakCrypto"/> is not set.
        /// 256-bit encryption always uses AES and doesn't accept this option.
        /// </summary>
        [Name("useAes")] public string? UseAES { get; set; }
    }
}
