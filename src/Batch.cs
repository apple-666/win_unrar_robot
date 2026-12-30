using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

internal sealed class Item {
    internal string FileName, Target;
    internal long Size;
    internal bool Exists { get { return File.Exists(Target) || Directory.Exists(Target); } }
}

internal static class Batch {
    internal static List<Item> Plan(string source, string output) {
        source = Path.GetFullPath(source);
        output = Path.GetFullPath(output);
        var items = new List<Item>();
        var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in Directory.GetFiles(source).OrderBy(x => x, StringComparer.OrdinalIgnoreCase)) {
            var ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext != ".rar" && ext != ".zip") continue;
            string name = Path.GetFileNameWithoutExtension(path);
            if (ext == ".rar") {
                var part = Regex.Match(name, @"\.part(\d+)$", RegexOptions.IgnoreCase);
                if (part.Success) {
                    if (part.Groups[1].Value.TrimStart('0') != "1") continue;
                    name = name.Substring(0, part.Index);
                }
            }
            name = name.TrimEnd(' ', '.');
            if (name.Length == 0) name = "Archive";
            var target = Path.Combine(output, name);
            if (!reserved.Add(target)) {
                int suffix = 2;
                do { target = Path.Combine(output, name + " (" + suffix++ + ")"); }
                while (!reserved.Add(target));
            }
            items.Add(new Item { FileName = path, Target = target, Size = new FileInfo(path).Length });
        }
        return items;
    }

    static string RarTool() {
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 }) {
            using (var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
            using (var key = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\WinRAR.exe")) {
                if (key == null) continue;
                string app = Convert.ToString(key.GetValue("")).Trim('"');
                if (!File.Exists(app)) continue;
                var tool = Path.Combine(Path.GetDirectoryName(app), "Rar.exe");
                if (File.Exists(tool)) return tool;
            }
        }
        throw new IOException("未找到 WinRAR 的 Rar.exe / Install WinRAR");
    }

    internal static bool Extract(Item item) {
        if (item.Exists) return false;
        var root = Path.GetDirectoryName(item.Target);
        Directory.CreateDirectory(root);
        var stage = Path.Combine(root, ".easyunzip-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        try {
            if (item.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) {
                using (var archive = ZipFile.OpenRead(item.FileName)) {
                    foreach (var entry in archive.Entries) {
                        string name = entry.FullName.Replace('/', '\\');
                        if (name.Contains(":") || name.StartsWith("\\") ||
                            name.Split('\\').Any(p => p == ".." || p.EndsWith(" ") || p.EndsWith(".")))
                            throw new InvalidDataException("不安全的路径 / Unsafe entry");
                        var dest = Path.GetFullPath(Path.Combine(stage, name));
                        if (!dest.StartsWith(stage + "\\", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("路径越界 / Invalid path");
                        if (name.EndsWith("\\")) Directory.CreateDirectory(dest);
                        else {
                            Directory.CreateDirectory(Path.GetDirectoryName(dest));
                            entry.ExtractToFile(dest, false);
                            if (new FileInfo(dest).Length != entry.Length) throw new InvalidDataException("Incomplete ZIP");
                        }
                    }
                }
            } else {
                var info = new ProcessStartInfo(RarTool(), "x -cfg- -o- -p- -idq -y -- \"" + item.FileName + "\"") {
                    WorkingDirectory = stage, UseShellExecute = false, CreateNoWindow = true
                };
                using (var proc = Process.Start(info)) {
                    if (!proc.WaitForExit(600000)) {
                        proc.Kill();
                        proc.WaitForExit();
                        throw new IOException("RAR 超时 / Timeout");
                    }
                    if (proc.ExitCode != 0) throw new IOException("RAR 失败 / Exit " + proc.ExitCode);
                }
            }
            Directory.Move(stage, item.Target);
            return true;
        } finally {
            if (Directory.Exists(stage)) Directory.Delete(stage, true);
        }
    }
}
