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
        try
        {
            root = FindProjectDir(baseDir, cfg.Project);
            targetPath = GetTargetPath(root, cfg);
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

            using var proc = Process.Start(psi);
            if (proc is null)
            {
                Console.WriteLine($"[FAILED] 进程未启动: {name}");
                failures++;
            }
            else
            {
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
        string output = p.StandardOutput.ReadToEnd().Trim();
        string err = p.StandardError.ReadToEnd().Trim();
        p.WaitForExit();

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
}
