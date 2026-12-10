using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Skia;

namespace QuestPDF.Qpdf;

static class QpdfAPI
{
    /// <summary>
    /// In the job configuration, this prefix followed by a buffer name replaces a file path.
    /// </summary>
    public const string BufferReferencePrefix = "qpdf-buffer://";

    private const string OutputBufferName = "output";
    public const string OutputBufferReference = BufferReferencePrefix + OutputBufferName;

    public static int GetCompatibilityVersion()
    {
        return API.questpdf_get_compatibility_version();
    }

    // inputBuffers: input files that the job refers to by QpdfInputBuffer.Reference
    // outputStream: receives the output when the job's output file is OutputBufferReference
    public static void ExecuteJob(
        string jobJson,
        Func<byte[], byte[]>? transformMetadata = null,
        IReadOnlyList<QpdfInputBuffer>? inputBuffers = null,
        Stream? outputStream = null)
    {
        QpdfNativeDependencyCompatibilityChecker.Test();

        inputBuffers ??= [];

        // create StringBuilder that will store the error message
        var error = new StringBuilder();
        var errorHandle = GCHandle.Alloc(error);
        var errorPtr = GCHandle.ToIntPtr(errorHandle);

        var logger = IntPtr.Zero;
        var jobHandle = IntPtr.Zero;
        var documentHandle = IntPtr.Zero;

        var inputHandles = new List<GCHandle>();
        var output = outputStream != null ? new OutputStreamWriter(outputStream) : null;
        var outputHandle = default(GCHandle);

        try
        {
            // create logger
            logger = API.qpdflogger_create();
            API.qpdflogger_set_error(logger, 4, LoggingCallbackPointer, errorPtr); // 4 = custom logger

            // prepare the job
            jobHandle = API.qpdfjob_init();
            API.qpdfjob_set_logger(jobHandle, logger);
            RegisterBuffers();
            ThrowOnJobError(API.qpdfjob_initialize_from_json(jobHandle, jobJson));

            // load the document and apply all operations
            documentHandle = API.qpdfjob_create_qpdf(jobHandle);

            if (documentHandle == IntPtr.Zero)
                ThrowOnJobError(JobResultError);

            if (transformMetadata != null)
                TransformMetadata(transformMetadata);

            // write the output file
            ThrowOnJobError(API.qpdfjob_write_qpdf(jobHandle, documentHandle));
        }
        finally
        {
            if (documentHandle != IntPtr.Zero)
                API.qpdf_cleanup(ref documentHandle);

            if (jobHandle != IntPtr.Zero)
                API.qpdfjob_cleanup(ref jobHandle);

            if (logger != IntPtr.Zero)
                API.qpdflogger_cleanup(ref logger);

            // qpdf may read the input buffers until the clean-up above, so unpin them only now
            foreach (var inputHandle in inputHandles)
                inputHandle.Free();

            if (outputHandle.IsAllocated)
                outputHandle.Free();

            errorHandle.Free();
        }

        void RegisterBuffers()
        {
            foreach (var inputBuffer in inputBuffers)
            {
                var inputHandle = GCHandle.Alloc(inputBuffer.Content, GCHandleType.Pinned);
                inputHandles.Add(inputHandle);

                ThrowOnJobError(API.qpdfjob_register_buffer_input(jobHandle, inputBuffer.Name, inputHandle.AddrOfPinnedObject(), (UIntPtr)inputBuffer.Content.Length));
            }

            if (output == null)
                return;

            outputHandle = GCHandle.Alloc(output);
            ThrowOnJobError(API.qpdfjob_register_buffer_output(jobHandle, OutputBufferName, OutputCallbackPointer, GCHandle.ToIntPtr(outputHandle)));
        }

        void TransformMetadata(Func<byte[], byte[]> transform)
        {
            ThrowOnJobError(API.questpdf_job_get_xmp_metadata(jobHandle, documentHandle, out var buffer, out var length));

            if (buffer == IntPtr.Zero)
            {
                throw new DocumentOperationException(
                    "QuestPDF could not extend the document metadata because the document does not contain any XMP metadata. " +
                    "If the document is generated with QuestPDF, please enable the PDF/A or PDF/UA conformance in the DocumentSettings.");
            }

            byte[] content;

            try
            {
                content = new byte[(int)length];
                Marshal.Copy(buffer, content, 0, content.Length);
            }
            finally
            {
                API.qpdf_oh_free_buffer(ref buffer);
            }

            content = transform(content);

            // qpdf copies the content, so the managed array is needed only for the duration of the call
            ThrowOnJobError(API.questpdf_job_set_xmp_metadata(jobHandle, documentHandle, content, (UIntPtr)content.Length));
        }

        void ThrowOnJobError(int jobResultId)
        {
            // if writing to the output stream failed, that exception is the real cause
            output?.WriteException?.Throw();
            
            // 0 = success, 1 = undefined, 2 = error, 3 = warning
            if (jobResultId != JobResultError)
                return;

            // the qpdf prefix and the buffer references of in-memory inputs mean nothing to the user
            var message = error.Replace(JobMessagePrefix, string.Empty).ToString();

            foreach (var inputBuffer in inputBuffers)
                message = message.Replace(inputBuffer.Reference, inputBuffer.Description);

            throw new DocumentOperationException($"QuestPDF could not perform document operation:\n\n{message}");
        }
    }

    /// <summary>
    /// Counts the pages of an input file, given as a path or as its content, without changing it.
    /// Returns null when the file cannot be read, so the job that follows reports the problem with its usual error message.
    /// </summary>
    public static int? TryGetPageCount(string? filePath, byte[]? fileContent, string? password)
    {
        QpdfNativeDependencyCompatibilityChecker.Test();

        var documentHandle = API.qpdf_init();
        var contentHandle = default(GCHandle);

        try
        {
            // the job reports the problems, so this read must not print them on its own
            API.qpdf_set_suppress_warnings(documentHandle, 1);

            int readResult;

            if (fileContent != null)
            {
                contentHandle = GCHandle.Alloc(fileContent, GCHandleType.Pinned);
                readResult = API.qpdf_read_memory(documentHandle, "page count", contentHandle.AddrOfPinnedObject(), (ulong)fileContent.Length, password);
            }
            else
            {
                readResult = API.qpdf_read(documentHandle, filePath, password);
            }

            // warnings alone mean that qpdf has recovered from a damaged file
            if ((readResult & ReadResultErrors) != 0)
                return null;

            var pageCount = API.qpdf_get_num_pages(documentHandle);
            return pageCount >= 0 ? pageCount : null;
        }
        finally
        {
            // qpdf prints an error that was not retrieved when cleaning up, and retrieving it clears it
            if (API.qpdf_has_error(documentHandle) != 0)
                API.qpdf_get_error(documentHandle);

            API.qpdf_cleanup(ref documentHandle);

            // qpdf may read the content until the clean-up above, so unpin it only now
            if (contentHandle.IsAllocated)
                contentHandle.Free();
        }
    }

    // a bit flag of the QPDF_ERROR_CODE result, which can be combined with the warnings flag
    private const int ReadResultErrors = 2;

    private const int JobResultError = 2;

    // qpdf starts its messages with this prefix when the job is configured from JSON
    private const string JobMessagePrefix = "qpdfjob json: ";

    #region Output Stream

    /// <summary>
    /// Writes the output that qpdf passes in chunks to the target stream.
    /// Exceptions can't pass through native code, so they are stored and rethrown once qpdf has written the output.
    /// </summary>
    private sealed class OutputStreamWriter(Stream targetStream)
    {
        public ExceptionDispatchInfo? WriteException { get; private set; }

#if !(NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER)
        private byte[] Buffer { get; set; } = [];
#endif

        public int Write(IntPtr data, UIntPtr length)
        {
            try
            {
                var size = checked((int)length.ToUInt64());

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
                unsafe
                {
                    targetStream.Write(new ReadOnlySpan<byte>((void*)data, size));
                }
#else
                if (Buffer.Length < size)
                    Buffer = new byte[size];

                Marshal.Copy(data, Buffer, 0, size);
                targetStream.Write(Buffer, 0, size);
#endif

                return 0;
            }
            catch (Exception exception)
            {
                WriteException = ExceptionDispatchInfo.Capture(exception);
                return 1; // any non-zero value stops the job
            }
        }
    }

    private static int OutputCallback(IntPtr data, UIntPtr length, IntPtr udata)
    {
        var handle = GCHandle.FromIntPtr(udata);
        var writer = (OutputStreamWriter)handle.Target!;
        return writer.Write(data, length);
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int OutputCallbackDelegate(IntPtr data, UIntPtr length, IntPtr udata);

    private static readonly OutputCallbackDelegate OutputCallbackDelegateInstance = OutputCallback;

    private static readonly IntPtr OutputCallbackPointer = Marshal.GetFunctionPointerForDelegate(OutputCallbackDelegateInstance);

    #endregion

    #region Logging
    
    private static int LoggingCallback(IntPtr data, int length, IntPtr udata)
    {
        var bytes = new byte[length];
        Marshal.Copy(data, bytes, 0, length);

        var handle = GCHandle.FromIntPtr(udata);
        var stringBuilder = (StringBuilder)handle.Target;
        stringBuilder?.Append(Encoding.UTF8.GetString(bytes));

        return 0;
    }
    
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int CallbackDelegate(IntPtr data, int length, IntPtr udata);
    
    private static readonly CallbackDelegate LoggingCallbackDelegate = LoggingCallback;
    
    private static readonly IntPtr LoggingCallbackPointer = Marshal.GetFunctionPointerForDelegate(LoggingCallbackDelegate);
    
    #endregion
    
    private static class API
    {
        const string LibraryName = "questpdf_qpdf";
        
        /* GENERAL */
        
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int questpdf_get_compatibility_version();
    
        /* JOBS */
        
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr qpdfjob_init();
    
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void qpdfjob_cleanup(ref IntPtr jobHandle);
    
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int qpdfjob_initialize_from_json(IntPtr jobHandle, [MarshalAs(UnmanagedType.CustomMarshaler, MarshalTypeRef = typeof(Utf8StringMarshaller))] string json);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr qpdfjob_create_qpdf(IntPtr jobHandle);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int qpdfjob_write_qpdf(IntPtr jobHandle, IntPtr documentHandle);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void qpdf_cleanup(ref IntPtr documentHandle);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr qpdf_init();

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int qpdf_has_error(IntPtr documentHandle);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr qpdf_get_error(IntPtr documentHandle);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void qpdf_set_suppress_warnings(IntPtr documentHandle, int value);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int qpdf_read(IntPtr documentHandle, [MarshalAs(UnmanagedType.CustomMarshaler, MarshalTypeRef = typeof(Utf8StringMarshaller))] string? fileName, [MarshalAs(UnmanagedType.CustomMarshaler, MarshalTypeRef = typeof(Utf8StringMarshaller))] string? password);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int qpdf_read_memory(IntPtr documentHandle, [MarshalAs(UnmanagedType.CustomMarshaler, MarshalTypeRef = typeof(Utf8StringMarshaller))] string description, IntPtr buffer, ulong size, [MarshalAs(UnmanagedType.CustomMarshaler, MarshalTypeRef = typeof(Utf8StringMarshaller))] string? password);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int qpdf_get_num_pages(IntPtr documentHandle);

        /* IN-MEMORY BUFFERS */

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int qpdfjob_register_buffer_input(IntPtr jobHandle, [MarshalAs(UnmanagedType.CustomMarshaler, MarshalTypeRef = typeof(Utf8StringMarshaller))] string name, IntPtr data, UIntPtr length);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int qpdfjob_register_buffer_output(IntPtr jobHandle, [MarshalAs(UnmanagedType.CustomMarshaler, MarshalTypeRef = typeof(Utf8StringMarshaller))] string name, IntPtr callback, IntPtr udata);

        /* METADATA */

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int questpdf_job_get_xmp_metadata(IntPtr jobHandle, IntPtr documentHandle, out IntPtr buffer, out UIntPtr length);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int questpdf_job_set_xmp_metadata(IntPtr jobHandle, IntPtr documentHandle, byte[] content, UIntPtr length);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void qpdf_oh_free_buffer(ref IntPtr buffer);
        
        /* LOGGING */
        
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = nameof(qpdflogger_create))]
        public static extern IntPtr qpdflogger_create();

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = nameof(qpdflogger_cleanup))]
        public static extern void qpdflogger_cleanup(ref IntPtr loggerHandle);
        
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = nameof(qpdflogger_set_error))]
        public static extern void qpdflogger_set_error(IntPtr loggerHandle, int destination, IntPtr callBackHandler, IntPtr udata);
        
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = nameof(qpdfjob_set_logger))]
        public static extern void qpdfjob_set_logger(IntPtr jobHandle, IntPtr loggerHandle);
    }
}