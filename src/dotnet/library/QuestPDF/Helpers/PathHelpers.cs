using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;

namespace QuestPDF.Helpers;

internal static class PathHelpers
{
    internal static readonly string ApplicationFilesPath = FindApplicationFilesPath();

    internal static string DefaultFontsArchiveFileName => "questpdf_fonts_lato" + ResourceArchive.RuntimeFileExtension;
    
    /// <summary>
    /// This method tries to find a path where application resource files (e.g. fonts, images) are stored.
    /// </summary>
    private static string FindApplicationFilesPath()
    {
        var candidates = new[]
        {
            AppContext.BaseDirectory, 
            GetAssemblyDirectoryOrNull(), 
            GetProcessDirectoryOrNull(),
            Directory.GetCurrentDirectory(),
        };

        var defaultPath = AppContext.BaseDirectory;

        return candidates
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!)
            .OrderByDescending(ContainsDefaultFontsArchive)
            .ThenBy(IsRoot)
            .FirstOrDefault()
            ?? defaultPath;
        
        static bool ContainsDefaultFontsArchive(string path)
        {
            try
            {
                var filePath = Path.Combine(path, DefaultFontsArchiveFileName);
                return File.Exists(filePath);
            }
            catch
            {
                return false;
            }
        }

        static bool IsRoot(string path)
        {
            try
            {
                return new DirectoryInfo(path).Parent == null;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>
    /// Finds a resource file (e.g. an image or an SVG file) provided by the user.
    /// Absolute paths are used as-is. Relative paths are resolved first against the current working directory,
    /// and then against the application directory.
    /// </summary>
    /// <param name="filePath">Path provided by the user.</param>
    internal static string ResolveResourceFilePath(string filePath)
    {
        const string newLine = "\n";
        const string newParagraph = newLine + newLine;

        const string copyToOutputDirectoryHint =
            "Hint: this error often occurs when the file is part of the project but is not copied to the build output directory. " +
            "To fix it, set the file's 'Copy to Output Directory' property to 'Copy if newer' (CopyToOutputDirectory=\"PreserveNewest\" in the csproj project file).";

        // relative paths are resolved against the current working directory
        if (File.Exists(filePath))
            return filePath;

        if (Path.IsPathRooted(filePath))
        {
            var message = $"File not found under the provided absolute path: {filePath}{newParagraph}{copyToOutputDirectoryHint}";
            throw new FileNotFoundException(message, filePath);
        }

        var workingDirectoryPath = Path.Combine(Directory.GetCurrentDirectory(), filePath);
        var applicationDirectoryPath = Path.Combine(ApplicationFilesPath, filePath);

        if (File.Exists(applicationDirectoryPath))
            return applicationDirectoryPath;

        var relativePathMessage =
            $"File not found under the provided relative path: {filePath}{newLine}" +
            $"The following locations were checked:{newLine}" +
            $"- current working directory: {workingDirectoryPath}{newLine}" +
            $"- application directory: {applicationDirectoryPath}{newParagraph}" +
            copyToOutputDirectoryHint;

        throw new FileNotFoundException(relativePathMessage, filePath);
    }

#if NET5_0_OR_GREATER
    [UnconditionalSuppressMessage("SingleFile", "IL3000", Justification = "Code correctly handles the null value when compiled as single file, yet the non-null value on other environments may be useful.")]
#endif
    internal static string? GetAssemblyDirectoryOrNull()
    {
        try
        {
            var location = typeof(PathHelpers).Assembly.Location;
        
            if (string.IsNullOrWhiteSpace(location))
                return null;
            
            return new FileInfo(location).Directory?.FullName;
        }
        catch
        {
            return null;
        }
    }
    
    internal static string? GetProcessDirectoryOrNull()
    {
        try
        {
#if NET6_0_OR_GREATER
            var processPath = Environment.ProcessPath;
#else
            using var currentProcess = System.Diagnostics.Process.GetCurrentProcess();
            var processPath = currentProcess.MainModule?.FileName;
#endif
            return string.IsNullOrWhiteSpace(processPath) ? null : Path.GetDirectoryName(processPath);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Returns the extension of a file name, including the leading period, or an empty string when there is none.
    /// Unlike <see cref="Path.GetExtension(string)"/> on .NET Framework, it accepts a name that is not a valid path,
    /// such as the display name of an attachment.
    /// </summary>
    internal static string GetFileExtension(string fileName)
    {
#if NETSTANDARD2_0
        // On .NET Framework, Path.GetExtension throws an exception for characters that are not allowed in a path: < > | " and control characters.
        // This loop gives the same result as Path.GetExtension on newer .NET versions, which do not check the characters.
        for (var index = fileName.Length - 1; index >= 0; index--)
        {
            var character = fileName[index];

            if (character == '.')
                return index == fileName.Length - 1 ? string.Empty : fileName.Substring(index);

            if (character == Path.DirectorySeparatorChar || character == Path.AltDirectorySeparatorChar)
                break;
        }

        return string.Empty;
#else
        return Path.GetExtension(fileName);
#endif
    }

    internal static IEnumerable<string> EnumerateFilesRecursively(string path)
    {
#if NETSTANDARD2_0
        return Directory.EnumerateFiles(path, "*.*", SearchOption.AllDirectories);
#else
        var enumerationOptions = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            ReturnSpecialDirectories = false,
            AttributesToSkip = FileAttributes.System | FileAttributes.Hidden | FileAttributes.Offline
        };

        return Directory.EnumerateFiles(path, "*.*", enumerationOptions);
#endif
    }
}