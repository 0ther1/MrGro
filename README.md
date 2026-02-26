# Mr Gro

[![.NET Version](https://img.shields.io/badge/dotnet-8.0-purple)](https://dotnet.microsoft.com/)

**[English](README.md)** | **[Русский](README.ru.md)**

A desktop WPF application for packing resource files for Serious Engine versions 2 and above into a GRO archive.

## Table of Contents

- [Features](#features)
- [Getting Started](#getting-started)
    - [Requirements](#requirements)
    - [Installation & Setup](#installation-setup)
- [Usage](#usage)
- [Conflicts](#conflicts)
- [Note](#note)

## Features

- **Dependency Search:** Automatically find dependent resources.
- **Includes and Excludes:** Allows you to specify GRO archives where resources should or should not be searched for.
- **Packing:** Creates a GRO archive with selected resources.

## Getting Started

### Requirements

- Windows 10/11
- [.NET 8.0 Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0/runtime) is required to run the portable version.

### Installation & Setup

1.  **Download the Build:**  
    [Download the Latest Version](https://github.com/0ther1/MrGro/releases/latest)  
    Or navigate to the [Releases](https://github.com/0ther1/MrGro/releases) page.

2.  **Extract the Program:**  
    Unzip the contents to a convenient location on your computer.

3.  **Run the Application:**  
    Execute  **MrGro.exe**.

## Usage

1. **Session parameters**  
    Select game directory and add include/exclude archives if needed. These parameters can be saved into a profile for future use.
2. **Selecting files for packing**  
    Add the files you would like to pack into a GRO archive. When you add files, the dependency search automatically finds dependent files. You can view the added files and dependencies in the table, along with their sources (disk, include/exlude GRO or "Missing" if a file is not found). You can also select which files you would like to pack.
3. **Packing**  
    Specify the file path for the output GRO and press "Start".
      
## Conflicts

A conflict occurs when a dependent file is found both on disk and inside one or more include/exclude GROs at the same time. There are several policies for resolving conflicts (click the "**!**" button on the toolbar when adding files):
1. **Manual** - The user is prompted to manually choose the source for each conflicting file.
2. **Prefer Disk** - The disk will be selected as the source for conflicting files (default policy).
3. **Prefer GRO** - The first GRO where the file was found will be selected as the source for conflicting files.

## Note

Some required resources cannot be found during dependency search and must be added manually:
- *.nfo files are not referenced by *.wld files and vice versa.
- Contents of Scripts/CustomWorldScripts are loaded by game separately and CCharacterBehavior not references scripts directly.