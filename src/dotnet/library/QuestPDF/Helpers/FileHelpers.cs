using System;
using System.IO;

namespace QuestPDF.Helpers;

internal static class FileHelpers
{
    /// <summary>
    /// Creates a file, or replaces an existing one, only once its entire content is written.
    /// When writing fails, an existing file stays unchanged and no new file is left behind.
    /// </summary>
    /// <param name="filePath">Path provided by the user.</param>
    /// <param name="writeContent">Writes the content of the file to the provided stream.</param>
    internal static void WriteFile(string filePath, Action<Stream> writeContent)
    {
        var fullPath = Path.GetFullPath(filePath);
        var directoryPath = Path.GetDirectoryName(fullPath) ?? fullPath;

        // checked here, because otherwise the exception would refer to the temporary file
        if (!Directory.Exists(directoryPath))
            throw new DirectoryNotFoundException($"Could not find the directory of the output file: {fullPath}");

        // The temporary file is placed in the same directory, so replacing the target file does not require copying the content between disks.
        // Its name is short and does not come from the target name, so a long target name stays within the file name length limit.
        var temporaryFileName = Path.ChangeExtension(Path.GetRandomFileName(), ".tmp");
        var temporaryFilePath = Path.Combine(directoryPath, temporaryFileName);

        try
        {
            using (var fileStream = File.Create(temporaryFilePath))
                writeContent(fileStream);

            ReplaceFile(temporaryFilePath, fullPath);
        }
        catch (UnauthorizedAccessException exception) when (exception.Message.Contains(temporaryFilePath))
        {
            // the user should see the path passed to this method, and not the path of the temporary file
            throw new UnauthorizedAccessException(exception.Message.Replace(temporaryFilePath, fullPath), exception);
        }
        finally
        {
            TryDeleteFile(temporaryFilePath);
        }
    }

    private static void ReplaceFile(string sourcePath, string targetPath)
    {
#if NETCOREAPP3_0_OR_GREATER
        File.Move(sourcePath, targetPath, overwrite: true);
#else
        // older frameworks cannot move a file over an existing one,
        // and deleting the target first would lose it if the move then failed
        if (File.Exists(targetPath))
            File.Replace(sourcePath, targetPath, destinationBackupFileName: null, ignoreMetadataErrors: true);
        else
            File.Move(sourcePath, targetPath);
#endif
    }

    private static void TryDeleteFile(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
                File.Delete(filePath);
        }
        catch
        {
            // ignored, so it does not hide the exception that explains why the file could not be written
        }
    }
}
