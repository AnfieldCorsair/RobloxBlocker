using System.Management;

namespace RobloxBlocker;

public sealed class ProcInfo
{
    public int Pid;
    public int ParentPid;
    public string Name = "";
    public string? Path;
    public string? CommandLine;
}

public sealed class ProcTreeNode
{
    public ProcTreeNode(ProcInfo info) => Info = info;

    public ProcInfo Info { get; }
    public List<ProcTreeNode> Children { get; } = new();
}

/// <summary>Снимок процессов через WMI и построение дерева дочерних процессов.</summary>
public static class ProcessTree
{
    public static Dictionary<int, ProcInfo> Snapshot()
    {
        var result = new Dictionary<int, ProcInfo>();

        using var searcher = new ManagementObjectSearcher(
            "SELECT ProcessId, ParentProcessId, Name, ExecutablePath, CommandLine FROM Win32_Process");
        using var items = searcher.Get();

        foreach (ManagementObject mo in items)
        {
            using (mo)
            {
                var info = new ProcInfo
                {
                    Pid = Convert.ToInt32(mo["ProcessId"]),
                    ParentPid = Convert.ToInt32(mo["ParentProcessId"]),
                    Name = mo["Name"] as string ?? "",
                    Path = mo["ExecutablePath"] as string,
                    CommandLine = mo["CommandLine"] as string,
                };
                result[info.Pid] = info;
            }
        }

        return result;
    }

    /// <summary>
    /// Корни дерева: целевые процессы, у которых родитель не является целевым.
    /// Остальные целевые процессы выводятся внутри дерева своего родителя.
    /// </summary>
    public static List<ProcTreeNode> BuildForest(Dictionary<int, ProcInfo> all, Func<ProcInfo, bool> isTarget)
    {
        var childrenOf = new Dictionary<int, List<int>>();
        foreach (var info in all.Values)
        {
            if (!childrenOf.TryGetValue(info.ParentPid, out var list))
            {
                list = new List<int>();
                childrenOf[info.ParentPid] = list;
            }
            list.Add(info.Pid);
        }

        var visited = new HashSet<int>();
        var roots = new List<ProcTreeNode>();

        foreach (var info in all.Values)
        {
            if (!isTarget(info))
                continue;

            if (all.TryGetValue(info.ParentPid, out var parent) && parent.Pid != info.Pid && isTarget(parent))
                continue;

            var node = Build(info.Pid, all, childrenOf, visited);
            if (node != null)
                roots.Add(node);
        }

        return roots;
    }

    private static ProcTreeNode? Build(
        int pid,
        Dictionary<int, ProcInfo> all,
        Dictionary<int, List<int>> childrenOf,
        HashSet<int> visited)
    {
        if (!all.TryGetValue(pid, out var info) || !visited.Add(pid))
            return null;

        var node = new ProcTreeNode(info);
        if (childrenOf.TryGetValue(pid, out var kids))
        {
            foreach (int kid in kids)
            {
                var child = Build(kid, all, childrenOf, visited);
                if (child != null)
                    node.Children.Add(child);
            }
        }

        return node;
    }
}
