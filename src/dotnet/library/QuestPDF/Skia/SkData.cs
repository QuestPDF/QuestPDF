using System;
using System.IO;
using System.Runtime.InteropServices;

namespace QuestPDF.Skia;

internal sealed class SkData : IDisposable
{
    public IntPtr Instance { get; private set; }

    public SkData(IntPtr instance)
    {
        Instance = instance;
        SkiaAPI.EnsureNotNull(Instance);
    }
    
    public static SkData FromFile(string filePath)
    {
        // Skia's native file loader memory-maps the file and keeps the mapping alive
        // for as long as any object created from the data (e.g. SkImage) exists.
        // It may result in a file lock and potential problems during application deployment.
        var content = File.ReadAllBytes(filePath);
        return FromBinary(content);
    }
    
    public static SkData FromStream(Stream stream)
    {
        using var memoryStream = new MemoryStream();
        stream.CopyTo(memoryStream);
        
        var binaryData = memoryStream.ToArray();
        return SkData.FromBinary(binaryData);
    }
    
    public static unsafe SkData FromBinary(byte[] data)
    {
        fixed (byte* dataPtr = data)
        {
            var instance = API.questpdf_skia_data_create_from_binary(dataPtr, data.Length);
            GC.KeepAlive(data);
            return new SkData(instance);
        }
    }
    
    public byte[] ToBytes()
    {
        API.questpdf_skia_data_get_bytes(Instance, out var content);
        
        var result = new byte[content.length];
        Marshal.Copy(content.bytes, result, 0, content.length);
        
        // do not Marshal.FreeHGlobal(content.bytes)
        // this array is managed by SkData
        
        return result;
    }
    
    /// <summary>
    /// Provides access to the content without copying it. The result is valid only until this object is disposed.
    /// </summary>
    public unsafe ReadOnlySpan<byte> AsSpan()
    {
        API.questpdf_skia_data_get_bytes(Instance, out var content);
        return new ReadOnlySpan<byte>(content.bytes.ToPointer(), content.length);
    }
    
    ~SkData()
    {
        this.WarnThatFinalizerIsReached();
        Dispose();
    }
    
    public void Dispose()
    {
        if (Instance == IntPtr.Zero)
            return;
        
        API.questpdf_skia_data_unref(Instance);
        Instance = IntPtr.Zero;
        GC.SuppressFinalize(this);
    }
    
    private static class API
    {
        [DllImport(SkiaAPI.LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern unsafe IntPtr questpdf_skia_data_create_from_binary(byte* arrayPointer, int arrayLength);
    
        [StructLayout(LayoutKind.Sequential)]
        public struct GetBytesFromDataResult
        {
            public int length;
            public IntPtr bytes;
        }
    
        [DllImport(SkiaAPI.LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void questpdf_skia_data_get_bytes(IntPtr data, out GetBytesFromDataResult result);
    
        [DllImport(SkiaAPI.LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void questpdf_skia_data_unref(IntPtr data);
    }
}