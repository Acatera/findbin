# FindBin v1.0.0

**Advanced Binary Pattern Search Tool** by Acatera

FindBin is a high-performance command-line tool for searching hex patterns in files with fancy animated progress displays, context highlighting, and advanced features.

## Features

🔍 **Binary Pattern Search**: Fast hex pattern matching with 1MB buffered reading  
🎨 **Fancy Progress Display**: Animated Unicode spinners, dual progress bars, and ANSI colors  
📝 **Context Display**: Shows bytes before and after matches with highlighting  
🔄 **Cross-Boundary Matching**: Finds patterns that span across buffer boundaries  
🗂️ **Extension Filtering**: Search only specific file types  
📂 **Recursive Search**: Search entire directory trees  
🔀 **Endianness Support**: Little-endian and big-endian pattern matching  
⚡ **High Performance**: Efficient async file I/O with configurable buffer sizes  

## Installation

### From D:\Tools (Deployed)
The tool has been deployed to `D:\Tools\FindBin\findbin.exe` as a self-contained executable.

### From Source
```bash
git clone <repository-url>
cd findbin
dotnet build
```

## Usage

### Basic Search
```bash
findbin -p "C:\MyFolder" -x "4D5A"
```

### Advanced Search with Context
```bash
findbin -p "C:\Games\MyGame" -x "E1 3A 03 00" -r -e .dat .bin -c 20
```

### Options

| Option | Description |
|--------|-------------|
| `-p, --path` | **Required.** Directory path to search in |
| `-x, --hex` | **Required.** Hex pattern to search for (without 0x prefix) |
| `-e, --extensions` | File extensions filter (e.g., `.exe .dll .bin`) |
| `-b, --big-endian` | Use big-endian byte order (default: little-endian) |
| `-r, --recursive` | Search recursively in subdirectories |
| `-c, --context` | Bytes to show before/after matches (default: 16) |
| `--version` | Show version information |
| `-h, --help` | Show help and usage |

## Examples

### Search for DOS/PE Header
```bash
findbin -p "C:\Windows\System32" -x "4D5A" -e .exe -c 12
```

### Search Game Files with Context
```bash
findbin -p "D:\Games\AnarchyOnline\data" -x "64 42 0F 00" -r -e .dat -c 20
```

### Big-Endian Search
```bash
findbin -p "C:\Data" -x "DEADBEEF" -b -r
```

## Output Format

```
🔍 Searching for hex pattern: 64 42 0F 00
📁 Directory: D:\Games\AnarchyOnline\data
🔄 Endianness: Little-endian
📂 Recursive: true
🗂️  Extensions filter: .dat
🏷️  FindBin v1.0.0 by Acatera

⠋ [██████░░░░░░░░░░░░░░] 34% ResourceDatabase.dat.007  [███████████░░░░] 77.1%

✓ Found in: D:\Games\AnarchyOnline\data\ResourceDatabase.dat.007
  → Offset: 0x0FC173EC (264,336,364 bytes)
    ... FA FA 43 00 00 00 30 00  00 00 64 42 0F 00 5D 0B  00 00 24 00 00 00 64 42 ...

🎉 Search complete! Found 146 matches in 2 files.
```

## Technical Details

- **Target Framework**: .NET 8.0
- **Buffer Size**: 1MB for optimal performance
- **Pattern Matching**: Boyer-Moore-inspired algorithm with overlap handling
- **Progress Display**: Unicode Braille spinners (⠋⠙⠹⠸⠼⠴⠦⠧⠇⠏)
- **Context Highlighting**: ANSI escape sequences with yellow background
- **Cross-Platform**: Windows x64 self-contained deployment

## Development

Built with modern C# features:
- Top-level statements
- System.CommandLine for professional CLI
- Async/await with ConfigureAwait(false)
- Memory-efficient buffered file I/O
- ANSI color support for enhanced terminal output

## Author

**Acatera** - 2025

## License

Copyright © Acatera 2025. All rights reserved.
