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
        using var job = new Job(inputBuffers ?? [], outputStream);

        // load the document and apply all operations
        job.CreateDocument(jobJson);

        if (transformMetadata != null)
            job.TransformMetadata(transformMetadata);

        job.WriteOutput();
    }

    /// <summary>
    /// Counts the pages of an input file without changing it.
    /// Returns null when the file cannot be read, for example because the password is incorrect.
    /// </summary>
    /// <param name="inputFile">The path of the file, or the <see cref="QpdfInputBuffer.Reference"/> of one of the input buffers.</param>
    /// <remarks>
    /// The file is opened by a job, exactly as when a document is saved. When the password does not open the file,
    /// a job tries it again in the other text encodings used by PDF files, for example for a password with accented letters
    /// on a file with 128-bit encryption. Reading the file directly does not do that, and would count such a file as unreadable.
    /// </remarks>
    public static int? TryGetPageCount(string inputFile, string? password, IReadOnlyList<QpdfInputBuffer> inputBuffers)
    {
        var jobJson = QpdfJobSerializer.Serialize(new JobConfiguration
        {
            InputFile = inputFile,
            Password = password,

            // qpdf requires an output file, but nothing is written: this job only opens the input
            OutputFile = OutputBufferReference
        });

        using var job = new Job(inputBuffers);

        try
        {
            job.CreateDocument(jobJson);
        }
        catch (DocumentOperationException)
        {
            return null;
        }

        return job.TryGetPageCount();
    }

    #region Job

    /// <summary>
    /// Owns the native objects of a single qpdf job, and the buffers that the job reads and writes.
    /// </summary>
    private sealed class Job : IDisposable
    {
        private IReadOnlyList<QpdfInputBuffer> InputBuffers { get; }
        private OutputStreamWriter? Output { get; }

        // collects the error messages reported by qpdf
        private StringBuilder Error { get; } = new();

        // native code uses these objects until the clean-up
        private List<GCHandle> ManagedHandles { get; } = new();

        private IntPtr LoggerHandle = IntPtr.Zero;
        private IntPtr JobHandle = IntPtr.Zero;
        private IntPtr DocumentHandle = IntPtr.Zero;

        public Job(IReadOnlyList<QpdfInputBuffer> inputBuffers, Stream? outputStream = null)
        {
            QpdfNativeDependencyCompatibilityChecker.Test();

            InputBuffers = inputBuffers;
            Output = outputStream != null ? new OutputStreamWriter(outputStream) : null;
        }

        public void CreateDocument(string jobJson)
        {
            LoggerHandle = API.qpdflogger_create();
            API.qpdflogger_set_error(LoggerHandle, 4, LoggingCallbackPointer, GCHandle.ToIntPtr(Allocate(Error))); // 4 = custom logger

            JobHandle = API.qpdfjob_init();
            API.qpdfjob_set_logger(JobHandle, LoggerHandle);

            RegisterBuffers();
            ThrowOnError(API.qpdfjob_initialize_from_json(JobHandle, jobJson));

            DocumentHandle = API.qpdfjob_create_qpdf(JobHandle);

            if (DocumentHandle == IntPtr.Zero)
                ThrowOnError(JobResultError);
        }

        private void RegisterBuffers()
        {
            foreach (var inputBuffer in InputBuffers)
            {
                var inputHandle = Allocate(inputBuffer.Content, GCHandleType.Pinned);
                ThrowOnError(API.qpdfjob_register_buffer_input(JobHandle, inputBuffer.Name, inputHandle.AddrOfPinnedObject(), (UIntPtr)inputBuffer.Content.Length));
            }

            if (Output != null)
                ThrowOnError(API.qpdfjob_register_buffer_output(JobHandle, OutputBufferName, OutputCallbackPointer, GCHandle.ToIntPtr(Allocate(Output))));
        }

        public int? TryGetPageCount()
        {
            var pageCount = API.qpdf_get_num_pages(DocumentHandle);

            if (pageCount >= 0)
                return pageCount;

            // qpdf prints an error that was not retrieved when cleaning up, and retrieving it clears it
            API.qpdf_get_error(DocumentHandle);
            return null;
        }

        public void TransformMetadata(Func<byte[], byte[]> transform)
        {
            ThrowOnError(API.questpdf_job_get_xmp_metadata(JobHandle, DocumentHandle, out var buffer, out var length));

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
            ThrowOnError(API.questpdf_job_set_xmp_metadata(JobHandle, DocumentHandle, content, (UIntPtr)content.Length));
        }

        public void WriteOutput()
        {
            ThrowOnError(API.qpdfjob_write_qpdf(JobHandle, DocumentHandle));
        }

        private void ThrowOnError(int jobResultId)
        {
            // if writing to the output stream failed, that exception is the real cause
            Output?.WriteException?.Throw();

            // 0 = success, 1 = undefined, 2 = error, 3 = warning
            if (jobResultId != JobResultError)
                return;

            // the qpdf prefix and the buffer references of in-memory inputs mean nothing to the user
            var message = Error.Replace(JobMessagePrefix, string.Empty).ToString();

            foreach (var inputBuffer in InputBuffers)
                message = message.Replace(inputBuffer.Reference, inputBuffer.Description);

            throw new DocumentOperationException($"QuestPDF could not perform document operation:\n\n{message}");
        }

        private GCHandle Allocate(object value, GCHandleType type = GCHandleType.Normal)
        {
            var handle = GCHandle.Alloc(value, type);
            ManagedHandles.Add(handle);
            return handle;
        }

        public void Dispose()
        {
            if (DocumentHandle != IntPtr.Zero)
                API.qpdf_cleanup(ref DocumentHandle);

            if (JobHandle != IntPtr.Zero)
                API.qpdfjob_cleanup(ref JobHandle);

            if (LoggerHandle != IntPtr.Zero)
                API.qpdflogger_cleanup(ref LoggerHandle);

            // qpdf may read the input buffers until the clean-up above, so release them only now
            foreach (var handle in ManagedHandles)
                handle.Free();

            ManagedHandles.Clear();
        }
    }

    private const int JobResultError = 2;

    // qpdf starts its messages with this prefix when the job is configured from JSON
    private const string JobMessagePrefix = "qpdfjob json: ";

    #endregion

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
        public static extern IntPtr qpdf_get_error(IntPtr documentHandle);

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