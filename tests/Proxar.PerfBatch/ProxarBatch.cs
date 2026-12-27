/*
 * Copyright 2026 Proxar
 * SPDX-License-Identifier: Apache-2.0
 * 
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 * 
 *     http://www.apache.org/licenses/LICENSE-2.0
 * 
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

using System.Diagnostics;
using System.Text.Json;

internal static class Program
{
    private sealed class BatchConfig
    {
        public int GapSeconds { get; set; } = 5;
        public string Configuration { get; set; } = "Release";
        public string TargetFramework { get; set; } = "net10.0";
        public string Project { get; set; } = "Proxar.Perf.csproj";
        public string LaunchSettings { get; set; } = "Properties/launchSettings.json";
        public string[] Profiles { get; set; } = Array.Empty<string>();
    }

    private static int Main()
    {
        string baseDir = AppContext.BaseDirectory;
        var cfg = JsonSerializer.Deserialize<BatchConfig>(File.ReadAllText(Path.Combine(baseDir, "batch.json")));
        if (cfg is null || cfg.Profiles.Length == 0)
        {
            Console.WriteLine("[ERROR] batch.json 无效或 Profiles 为空");
            return 1;
        }

        string root;
        string targetPath;
        string resultRoot;
        try
        {
            root = FindProjectDir(baseDir, cfg.Project);
            targetPath = GetTargetPath(root, cfg);
            resultRoot = Path.GetFullPath(Path.Combine(FindBinParent(baseDir), "results"));
        }
        catch (Exception e)
        {
            Console.WriteLine($"[ERROR] {e.Message}");
            return 1;
        }

        string workDir = Path.GetDirectoryName(targetPath)!;
        Console.WriteLine($"Target : dotnet {targetPath}");
        Console.WriteLine($"Batch : {cfg.Profiles.Length} profiles, gap={cfg.GapSeconds}s");

        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, cfg.LaunchSettings)));
        var profiles = doc.RootElement.GetProperty("profiles");

        int failures = 0;
        for (int i = 0; i < cfg.Profiles.Length; i++)
        {
            string name = cfg.Profiles[i];
            Console.WriteLine();
            Console.WriteLine($"[{i + 1}/{cfg.Profiles.Length}]  {name}  start {DateTime.Now:yyyy-MM-dd HH:mm:ss}");

            if (!profiles.TryGetProperty(name, out var profile))
            {
                Console.WriteLine($"[FAILED] launchSettings.json 中无此 profile: {name}");
                failures++;
                continue;
            }

            string args = (profile.GetProperty("commandLineArgs").GetString() ?? "")
                .Replace('\r', ' ')
                .Replace('\n', ' ');

            var psi = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = workDir,
                UseShellExecute = false,
                Arguments = "\"" + targetPath + "\" " + args,
            };
            psi.Environment["PROXAR_RESULT_ROOT"] = resultRoot;

            using var proc = Process.Start(psi);
            if (proc is null)
            {
                Console.WriteLine($"[FAILED] 进程未启动: {name}");
                failures++;
            }
            else
            {
                Console.WriteLine($"Results : PROXAR_RESULT_ROOT={resultRoot}");
                proc.WaitForExit();
                if (proc.ExitCode != 0)
                {
                    Console.WriteLine($"[FAILED] {name}  exit code {proc.ExitCode}");
                    failures++;
                }
                else
                {
                    Console.WriteLine($"[OK] {name}");
                }
            }

            if (i < cfg.Profiles.Length - 1)
            {
                Console.WriteLine($"Waiting {cfg.GapSeconds}s before next batch ...");
                Thread.Sleep(cfg.GapSeconds * 1000);
            }
        }

        Console.WriteLine();
        Console.WriteLine($"Batch done: {cfg.Profiles.Length} profiles, {failures} failure(s).");
        Console.WriteLine($"Results : PROXAR_RESULT_ROOT={resultRoot}");
        return failures == 0 ? 0 : 1;
    }

    private static string FindProjectDir(string startDir, string project)
    {
        string name = Path.GetFileNameWithoutExtension(project);
        string? dir = Path.GetFullPath(startDir);
        while (dir is not null)
        {
            string sibling = Path.Combine(dir, name, project);
            if (File.Exists(sibling))
            {
                return Path.GetDirectoryName(sibling)!;
            }
            if (File.Exists(Path.Combine(dir, project)))
            {
                return dir;
            }
            dir = Path.GetDirectoryName(dir);
        }
        throw new InvalidOperationException($"未找到 {project}，起始目录 {startDir}");
    }

    private static string FindBinParent(string startDir)
    {
        string? dir = Path.GetFullPath(startDir);
        while (dir is not null)
        {
            if (string.Equals(Path.GetFileName(dir), "bin", StringComparison.OrdinalIgnoreCase))
            {
                return Path.GetDirectoryName(dir)!;
            }
            dir = Path.GetDirectoryName(dir);
        }
        throw new InvalidOperationException($"未在输出路径中找到 bin 目录: {startDir}");
    }

    private static string GetTargetPath(string root, BatchConfig cfg)
    {
        var psi = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        string projectPath = Path.Combine(root, cfg.Project);
        psi.ArgumentList.Add("msbuild");
        psi.ArgumentList.Add(projectPath);
        psi.ArgumentList.Add("-getProperty:TargetPath");
        psi.ArgumentList.Add($"-p:Configuration={cfg.Configuration}");
        psi.ArgumentList.Add($"-p:TargetFramework={cfg.TargetFramework}");

        using var p = Process.Start(psi)!;
        var stdout = p.StandardOutput.ReadToEndAsync();
        var stderr = p.StandardError.ReadToEndAsync();
        p.WaitForExit();
        string output = LastNonEmptyLine(stdout.GetAwaiter().GetResult());
        string err = stderr.GetAwaiter().GetResult().Trim();

        if (p.ExitCode != 0)
        {
            throw new InvalidOperationException($"无法解析目标路径 (dotnet msbuild -getProperty:TargetPath 退出码 {p.ExitCode})" +
                                               Environment.NewLine + "Base : " + AppContext.BaseDirectory +
                                               Environment.NewLine + "Root : " + root +
                                               Environment.NewLine + "Project : " + projectPath +
                                               (output.Length > 0 ? Environment.NewLine + "stdout : " + output : "") +
                                               (err.Length > 0 ? Environment.NewLine + "stderr : " + err : ""));
        }
        if (!File.Exists(output))
        {
            throw new InvalidOperationException($"目标文件不存在，项目尚未编译: {(output.Length > 0 ? output : "(msbuild 未返回路径)")}" +
                                               Environment.NewLine + "请先执行: dotnet build " + projectPath +
                                               " -c " + cfg.Configuration + " -f " + cfg.TargetFramework);
        }
        return output;
    }

    private static string LastNonEmptyLine(string text)
    {
        string[] lines = text.Split('\n');
        for (int i = lines.Length - 1; i >= 0; i--)
        {
            string line = lines[i].Trim();
            if (line.Length > 0)
            {
                return line;
            }
        }
        return string.Empty;
    }
}
