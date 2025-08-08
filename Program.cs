using System;
using System.IO;
using System.Collections.Generic;
using System.CommandLine;
using System.Globalization;
using System.Linq;

// <copyright file="Program.cs" company="Acatera">
// Copyright (c) Acatera. All rights reserved.
// FindBin - Binary Pattern Search Tool
// Version 1.0.0
// Author: Acatera
// </copyright>

var pathOption = new Option<string>(
    name: "--path",
    description: "The directory path to search in")
{
    IsRequired = true
};
pathOption.AddAlias("-p");

var hexOption = new Option<string>(
    name: "--hex",
    description: "The hex string to search for (without 0x prefix)")
{
    IsRequired = true
};
hexOption.AddAlias("-x");

var extensionOption = new Option<string[]>(
    name: "--extensions",
    description: "File extensions to filter (e.g., .exe .dll .bin)")
{
    AllowMultipleArgumentsPerToken = true
};
extensionOption.AddAlias("-e");

var endiannessOption = new Option<bool>(
    name: "--big-endian",
    description: "Search for big-endian byte order (default is little-endian)")
{
    IsRequired = false
};
endiannessOption.AddAlias("-b");

var recursiveOption = new Option<bool>(
    name: "--recursive",
    description: "Search recursively in subdirectories")
{
    IsRequired = false
};
recursiveOption.AddAlias("-r");

var contextOption = new Option<int>(
    name: "--context",
    description: "Number of bytes to show before and after each match for context (default: 16)")
{
    IsRequired = false
};
contextOption.AddAlias("-c");
contextOption.SetDefaultValue(16);

var rootCommand = new RootCommand("FindBin v1.0.0 - Binary Pattern Search Tool by Acatera\nSearches for hex patterns in files with fancy progress display and context highlighting.")
{
    pathOption,
    hexOption,
    extensionOption,
    endiannessOption,
    recursiveOption,
    contextOption
};

rootCommand.SetHandler(async (path, hex, extensions, bigEndian, recursive, context) =>
{
    await SearchFiles(path, hex, extensions, bigEndian, recursive, context).ConfigureAwait(false);
}, pathOption, hexOption, extensionOption, endiannessOption, recursiveOption, contextOption);

return await rootCommand.InvokeAsync(args).ConfigureAwait(false);

/// <summary>
/// Searches for hex patterns in files within the specified directory.
/// </summary>
/// <param name="directoryPath">The directory path to search in.</param>
/// <param name="hexString">The hex string to search for.</param>
/// <param name="extensions">File extensions to filter by.</param>
/// <param name="bigEndian">Whether to use big-endian byte order.</param>
/// <param name="recursive">Whether to search recursively in subdirectories.</param>
/// <param name="contextBytes">Number of bytes to show before and after each match.</param>
/// <returns>A task representing the asynchronous operation.</returns>
static async Task SearchFiles(string directoryPath, string hexString, string[] extensions, bool bigEndian, bool recursive, int contextBytes)
{
    try
    {
        // Validate directory
        if (!Directory.Exists(directoryPath))
        {
            Console.WriteLine($"Error: Directory '{directoryPath}' does not exist.");
            return;
        }

        // Parse hex string
        byte[] searchBytes = ParseHexString(hexString, bigEndian);
        if (searchBytes.Length == 0)
        {
            Console.WriteLine("Error: Invalid hex string.");
            return;
        }

        Console.WriteLine($"\x1b[95m🔍 Searching for hex pattern:\x1b[0m \x1b[96m{BitConverter.ToString(searchBytes).Replace("-", " ")}\x1b[0m");
        Console.WriteLine($"\x1b[95m📁 Directory:\x1b[0m {directoryPath}");
        Console.WriteLine($"\x1b[95m🔄 Endianness:\x1b[0m {(bigEndian ? "Big-endian" : "Little-endian")}");
        Console.WriteLine($"\x1b[95m📂 Recursive:\x1b[0m {recursive}");
        if (extensions?.Length > 0)
        {
            Console.WriteLine($"\x1b[95m🗂️  Extensions filter:\x1b[0m \x1b[93m{string.Join(", ", extensions)}\x1b[0m");
        }
        Console.WriteLine($"\x1b[90m🏷️  FindBin v1.0.0 by Acatera\x1b[0m");

        Console.WriteLine();

        // Get files to search
        SearchOption searchOption = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        string[] files = Directory.GetFiles(directoryPath, "*", searchOption);

        // Apply extension filter if specified
        if (extensions?.Length > 0)
        {
            HashSet<string> extensionSet = [.. extensions.Select(e => e.ToLowerInvariant())];
            files = files.Where(f => extensionSet.Contains(Path.GetExtension(f).ToLowerInvariant())).ToArray();
        }

        Console.WriteLine($"Searching {files.Length} files...\n");

        int filesFound = 0;
        int totalMatches = 0;
        int filesProcessed = 0;
        string[] spinnerChars = ["⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏"];
        int spinnerIndex = 0;

        foreach (string file in files)
        {
            filesProcessed++;
            string currentFileName = Path.GetFileName(file);
            
            try
            {
                List<long> matches = await SearchInFile(file, searchBytes, (progress, totalBytes) =>
                {
                    // Fancy progress with spinner and colors
                    spinnerIndex = (spinnerIndex + 1) % spinnerChars.Length;
                    var spinner = spinnerChars[spinnerIndex];
                    var filePercent = filesProcessed * 100 / files.Length;
                    var fileProgressBar = CreateProgressBar(filesProcessed, files.Length, 20);
                    var inFilePercent = totalBytes > 0 ? progress * 100.0 / totalBytes : 0;
                    var inFileProgressBar = CreateProgressBar(progress, totalBytes, 15);
                    var fileName = TruncateFileName(currentFileName, 25);
                    
                    Console.Write($"\r{spinner} \x1b[36m[{fileProgressBar}]\x1b[0m \x1b[32m{filePercent}%\x1b[0m \x1b[33m{fileName}\x1b[0m \x1b[90m[{inFileProgressBar}] {inFilePercent:F1}%\x1b[0m".PadRight(120));
                }).ConfigureAwait(false);
                
                if (matches.Count > 0)
                {
                    filesFound++;
                    totalMatches += matches.Count;

                    // Clear progress line and show match with colors
                    Console.Write("\r".PadRight(120) + "\r");
                    Console.WriteLine($"\x1b[92m✓ Found in:\x1b[0m {file}");
                    
                    // Show each match with context
                    foreach (long match in matches)
                    {
                        Console.WriteLine($"  \x1b[94m→ Offset:\x1b[0m 0x{match:X8} ({match:N0} bytes)");
                        
                        if (contextBytes > 0)
                        {
                            string context = await GetMatchContext(file, match, searchBytes.Length, contextBytes).ConfigureAwait(false);
                            Console.WriteLine($"    \x1b[90m{context}\x1b[0m");
                        }
                    }

                    Console.WriteLine();
                }
            }
            catch (Exception ex)
            {
                // Clear progress line and show error with colors
                Console.Write("\r".PadRight(120) + "\r");
                Console.WriteLine($"\x1b[91m✗ Error reading file '{file}':\x1b[0m {ex.Message}");
            }
        }
        
        // Clear the final progress line with celebration
        Console.Write("\r".PadRight(120) + "\r");
        Console.WriteLine($"\x1b[96m🎉 Search complete!\x1b[0m Found \x1b[93m{totalMatches:N0}\x1b[0m matches in \x1b[93m{filesFound:N0}\x1b[0m files.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }
}

/// <summary>
/// Parses a hex string into a byte array.
/// </summary>
/// <param name="hex">The hex string to parse.</param>
/// <param name="bigEndian">Whether to use big-endian byte order.</param>
/// <returns>The parsed byte array.</returns>
static byte[] ParseHexString(string hex, bool bigEndian)
{
    try
    {
        // Remove common prefixes and whitespace
        hex = hex.Replace("0x", string.Empty, StringComparison.OrdinalIgnoreCase)
                 .Replace("0X", string.Empty, StringComparison.OrdinalIgnoreCase)
                 .Replace(" ", string.Empty, StringComparison.Ordinal)
                 .Replace("-", string.Empty, StringComparison.Ordinal);

        // Ensure even number of characters
        if (hex.Length % 2 != 0)
        {
            hex = "0" + hex;
        }

        byte[] bytes = new byte[hex.Length / 2];
        for (int i = 0; i < bytes.Length; i++)
        {
            bytes[i] = byte.Parse(hex.AsSpan(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }

        // Reverse for big-endian if the input represents a multi-byte value
        if (bigEndian && bytes.Length > 1)
        {
            Array.Reverse(bytes);
        }

        return bytes;
    }
    catch
    {
        return [];
    }
}

/// <summary>
/// Searches for a byte pattern in the specified file.
/// </summary>
/// <param name="filePath">The path to the file to search.</param>
/// <param name="searchBytes">The byte pattern to search for.</param>
/// <param name="progressCallback">Optional callback for reporting progress within the file.</param>
/// <returns>A list of file offsets where the pattern was found.</returns>
static async Task<List<long>> SearchInFile(string filePath, byte[] searchBytes, Action<long, long>? progressCallback = null)
{
    List<long> matches = [];

    using var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
    const int bufferSize = 1024 * 1024; // 1MB buffer
    byte[] buffer = new byte[bufferSize];
    byte[] overlapBuffer = new byte[searchBytes.Length - 1];

    long filePosition = 0;
    long totalFileSize = fileStream.Length;
    int bytesRead;
    bool hasOverlap = false;

    while ((bytesRead = await fileStream.ReadAsync(buffer.AsMemory(0, bufferSize)).ConfigureAwait(false)) > 0)
    {
        // Report progress if callback provided
        progressCallback?.Invoke(filePosition, totalFileSize);

        byte[] searchBuffer;
        int searchStart = 0;

        if (hasOverlap)
        {
            // Combine overlap with new data
            searchBuffer = new byte[overlapBuffer.Length + bytesRead];
            Array.Copy(overlapBuffer, 0, searchBuffer, 0, overlapBuffer.Length);
            Array.Copy(buffer, 0, searchBuffer, overlapBuffer.Length, bytesRead);
            searchStart = 0;
        }
        else
        {
            searchBuffer = buffer;
        }

        // Search for pattern in current buffer
        for (int i = searchStart; i <= searchBuffer.Length - searchBytes.Length; i++)
        {
            bool found = true;
            for (int j = 0; j < searchBytes.Length; j++)
            {
                if (searchBuffer[i + j] != searchBytes[j])
                {
                    found = false;
                    break;
                }
            }

            if (found)
            {
                long absolutePosition = filePosition + i - (hasOverlap ? overlapBuffer.Length : 0);
                matches.Add(absolutePosition);
            }
        }

        // Prepare overlap buffer for next iteration
        if (bytesRead == bufferSize && searchBytes.Length > 1)
        {
            Array.Copy(
                searchBuffer,
                searchBuffer.Length - (searchBytes.Length - 1),
                overlapBuffer,
                0,
                searchBytes.Length - 1);
            hasOverlap = true;
        }
        else
        {
            hasOverlap = false;
        }

        filePosition += bytesRead;
    }

    return matches;
}

/// <summary>
/// Creates a visual progress bar string.
/// </summary>
/// <param name="current">Current progress value.</param>
/// <param name="total">Total value.</param>
/// <param name="width">Width of the progress bar.</param>
/// <returns>A string representing the progress bar.</returns>
static string CreateProgressBar(long current, long total, int width)
{
    if (total == 0) return new string('░', width);
    
    int filled = (int)(current * width / total);
    filled = Math.Min(filled, width);
    
    return new string('█', filled) + new string('░', width - filled);
}

/// <summary>
/// Truncates a filename to fit within the specified width.
/// </summary>
/// <param name="fileName">The filename to truncate.</param>
/// <param name="maxWidth">Maximum width allowed.</param>
/// <returns>Truncated filename.</returns>
static string TruncateFileName(string fileName, int maxWidth)
{
    if (fileName.Length <= maxWidth) return fileName.PadRight(maxWidth);
    
    if (maxWidth < 4) return fileName[..maxWidth];
    
    return fileName[..(maxWidth - 3)] + "...";
}

/// <summary>
/// Gets the context bytes around a match for display.
/// </summary>
/// <param name="filePath">The file path.</param>
/// <param name="matchOffset">The offset of the match.</param>
/// <param name="matchLength">The length of the matched pattern.</param>
/// <param name="contextBytes">Number of context bytes before and after.</param>
/// <returns>Formatted context string.</returns>
static async Task<string> GetMatchContext(string filePath, long matchOffset, int matchLength, int contextBytes)
{
    try
    {
        using var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        
        long startOffset = Math.Max(0, matchOffset - contextBytes);
        long endOffset = Math.Min(fileStream.Length, matchOffset + matchLength + contextBytes);
        int totalBytes = (int)(endOffset - startOffset);
        
        if (totalBytes <= 0) return "";
        
        byte[] contextData = new byte[totalBytes];
        fileStream.Seek(startOffset, SeekOrigin.Begin);
        int bytesRead = await fileStream.ReadAsync(contextData.AsMemory()).ConfigureAwait(false);
        
        if (bytesRead == 0) return "";
        
        return FormatContextHex(contextData, bytesRead, (int)(matchOffset - startOffset), matchLength, contextBytes);
    }
    catch
    {
        return "[Context unavailable]";
    }
}

/// <summary>
/// Formats context bytes with highlighting for the matched pattern.
/// </summary>
/// <param name="data">The context data.</param>
/// <param name="length">Actual length of data read.</param>
/// <param name="matchStart">Start index of match within context data.</param>
/// <param name="matchLength">Length of the matched pattern.</param>
/// <param name="contextBytes">Number of context bytes requested.</param>
/// <returns>Formatted hex string with match highlighting.</returns>
static string FormatContextHex(byte[] data, int length, int matchStart, int matchLength, int contextBytes)
{
    const int maxWidth = 100; // Terminal width consideration
    const int bytesPerGroup = 8; // Group bytes for readability
    
    var result = new System.Text.StringBuilder();
    
    // Calculate if we need to truncate for width
    int totalHexChars = length * 3; // Each byte = "XX "
    bool needsTruncation = totalHexChars > maxWidth;
    
    if (needsTruncation)
    {
        // Show context around the match only
        int showBefore = Math.Min(contextBytes / 2, matchStart);
        int showAfter = Math.Min(contextBytes / 2, length - matchStart - matchLength);
        int displayStart = matchStart - showBefore;
        int displayLength = showBefore + matchLength + showAfter;
        
        if (displayStart > 0)
        {
            result.Append("... ");
        }
        
        for (int i = 0; i < displayLength && displayStart + i < length; i++)
        {
            int currentIndex = displayStart + i;
            byte currentByte = data[currentIndex];
            
            // Highlight the matched bytes
            if (currentIndex >= matchStart && currentIndex < matchStart + matchLength)
            {
                result.Append($"\x1b[43m\x1b[30m{currentByte:X2}\x1b[0m ");
            }
            else
            {
                result.Append($"{currentByte:X2} ");
            }
            
            // Add spacing for readability
            if ((i + 1) % bytesPerGroup == 0 && i + 1 < displayLength)
            {
                result.Append(" ");
            }
        }
        
        if (displayStart + displayLength < length)
        {
            result.Append("...");
        }
    }
    else
    {
        // Show full context
        for (int i = 0; i < length; i++)
        {
            byte currentByte = data[i];
            
            // Highlight the matched bytes
            if (i >= matchStart && i < matchStart + matchLength)
            {
                result.Append($"\x1b[43m\x1b[30m{currentByte:X2}\x1b[0m ");
            }
            else
            {
                result.Append($"{currentByte:X2} ");
            }
            
            // Add spacing for readability
            if ((i + 1) % bytesPerGroup == 0 && i + 1 < length)
            {
                result.Append(" ");
            }
        }
    }
    
    return result.ToString().TrimEnd();
}