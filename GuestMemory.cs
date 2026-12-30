using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PulseOfTime;

/// Read-only view of guest memory from outside the process (Triforce 1.0 native recompilation,
/// Lichii, and Fritchii).
/// - Triforce reserves a 512 GiB MEM_PRIVATE window at fixed host base 0x100000000000 (A64_HOST_BASE),
///   commits image.bin contiguously at guest VA 0x80000000 (main at 0x80020000), and commits heap pages
///   on-demand (64 KB via VEH).
/// - Lichii / Fritchii (common/host_memory.cpp) map guest DRAM as one big MEM_MAPPED section ("backing")
///   and reserve a 512 GiB + 2 MiB MEM_MAPPED fastmem arena where guest VA X lives at Arena + X.
sealed class GuestMemory : IDisposable
{
    public readonly IntPtr Handle;
    public readonly int Pid;
    public readonly string ProcessName;
    public bool IsTriforce => ProcessName.Equals("Triforce", StringComparison.OrdinalIgnoreCase);
    public ulong Arena;          // host address of guest VA 0
    public ulong Backing;        // host address of guest physical DRAM (Lichii/Fritchii)
    public ulong BackingSize;
    public static int LastAttachError { get; private set; }

    GuestMemory(IntPtr h, int pid, string processName) { Handle = h; Pid = pid; ProcessName = processName; }

    /// Supported targets by process name (case-insensitive on Windows).
    /// Note: Triforce spawns a second "Triforce" watchdog process ("--crash-watch") alongside the game.
    static readonly string[] Emulators = { "Triforce", "lichii", "fritchii" };

    static List<Process> FindCandidateProcesses()
    {
        var all = new List<Process>();
        foreach (var name in Emulators)
        {
            try { all.AddRange(Process.GetProcessesByName(name)); }
            catch { }
        }
        // Prefer processes with a visible window and larger working set so the real Triforce game process
        // comes before its lightweight "--crash-watch" watchdog child even when the child has a lower PID.
        all.Sort((a, b) =>
        {
            int wa = HasWindow(a) ? 1 : 0, wb = HasWindow(b) ? 1 : 0;
            if (wa != wb) return wb.CompareTo(wa);
            return SafeWorkingSet(b).CompareTo(SafeWorkingSet(a));
        });
        return all;
    }

    static bool HasWindow(Process p) { try { return !string.IsNullOrEmpty(p.MainWindowTitle); } catch { return false; } }
    static long SafeWorkingSet(Process p) { try { return p.WorkingSet64; } catch { return 0; } }

    public static Process? FindEmulator()
    {
        var all = FindCandidateProcesses();
        Process? chosen = all.Count > 0 ? all[0] : null;
        for (int i = 1; i < all.Count; i++) all[i].Dispose();
        return chosen;
    }

    public static GuestMemory? Attach()
    {
        LastAttachError = 0;
        var candidates = FindCandidateProcesses();
        GuestMemory? fallback = null;
        try
        {
            foreach (var p in candidates)
            {
                // Strictly read-only: PROCESS_QUERY_INFORMATION (0x0400) | PROCESS_VM_READ (0x0010).
                var h = OpenProcess(0x0410, false, p.Id);
                if (h == IntPtr.Zero)
                {
                    LastAttachError = Marshal.GetLastWin32Error();
                    continue;
                }
                var g = new GuestMemory(h, p.Id, p.ProcessName);
                g.FindLayout();
                if (g.Arena != 0)
                {
                    fallback?.Dispose();
                    return g;
                }
                if (fallback == null) fallback = g;
                else g.Dispose();
            }
            return fallback;
        }
        finally
        {
            foreach (var p in candidates) p.Dispose();
        }
    }

    public bool IsAlive() => GetExitCodeProcess(Handle, out uint code) && code == 259 /*STILL_ACTIVE*/;

    public record Region(ulong Base, ulong AllocBase, ulong Size, uint State, uint Protect, uint Type);

    public IEnumerable<Region> Regions(ulong from = 0, ulong to = 0x7FFF_FFFF_FFFF)
    {
        ulong a = from;
        while (a < to && VirtualQueryEx(Handle, (IntPtr)a, out var m, (IntPtr)Marshal.SizeOf<MBI>()) != IntPtr.Zero)
        {
            yield return new Region((ulong)m.BaseAddress, (ulong)m.AllocationBase, (ulong)m.RegionSize, m.State, m.Protect, m.Type);
            ulong next = (ulong)m.BaseAddress + (ulong)m.RegionSize;
            if (next <= a) break;
            a = next;
        }
    }

    bool TryQuery(ulong addr, out Region region)
    {
        if (VirtualQueryEx(Handle, (IntPtr)addr, out var m, (IntPtr)Marshal.SizeOf<MBI>()) != IntPtr.Zero)
        {
            region = new Region((ulong)m.BaseAddress, (ulong)m.AllocationBase, (ulong)m.RegionSize, m.State, m.Protect, m.Type);
            return true;
        }
        region = default!;
        return false;
    }

    static bool IsReadableCommitted(Region r)
        => r.State == 0x1000 /*MEM_COMMIT*/
           && (r.Protect & 0xEE) != 0 /*R, RW, WC, RX, RWX, EWC*/
           && (r.Protect & 0x100) == 0 /*not PAGE_GUARD*/;

    void FindLayout()
    {
        if (IsTriforce)
        {
            Arena = FindTriforceArena();
            return;
        }

        // Lichii / Fritchii: group regions by allocation base; the arena spans 512 GiB + 2 MiB (MEM_MAPPED),
        // and the backing is the largest single MEM_MAPPED read-write view outside it.
        var groups = new Dictionary<ulong, (ulong lo, ulong hi)>();
        Region? bestMapped = null;
        foreach (var r in Regions())
        {
            if (r.State == 0x10000 /*FREE*/) continue;
            var key = r.AllocBase;
            groups[key] = groups.TryGetValue(key, out var g) ? (Math.Min(g.lo, r.Base), Math.Max(g.hi, r.Base + r.Size)) : (r.Base, r.Base + r.Size);
            if (r.Type == 0x40000 /*MAPPED*/ && r.State == 0x1000 /*COMMIT*/ && (r.Protect & 0x04) != 0
                && (bestMapped == null || r.Size > bestMapped.Size))
                bestMapped = r;
        }
        if (bestMapped != null) { Backing = bestMapped.Base; BackingSize = bestMapped.Size; }
        Arena = FindArena();
    }

    public const ulong ArenaSize = 1UL << 39;
    const ulong HugePage = 0x200000;
    const ulong TriforceFixedBase = 0x1000_0000_0000UL; // A64_HOST_BASE (16 TiB)
    const ulong TriforceImageBase = 0x8000_0000UL;      // rtld at 0x80000000, main at 0x80020000

    bool IsValidTriforceArena(ulong baseAddr)
    {
        // Reservation must start and end inside non-FREE MEM_PRIVATE (handles both standard single-VirtualAlloc
        // and HOS_LARGE_PAGES 3-part contiguous VirtualAlloc across [baseAddr, baseAddr + 512 GiB)).
        if (!TryQuery(baseAddr, out var head) || head.State == 0x10000 /*FREE*/ || head.Type != 0x20000 /*PRIVATE*/)
            return false;
        if (!TryQuery(baseAddr + ArenaSize - 0x1000, out var tail) || tail.State == 0x10000 || tail.Type != 0x20000)
            return false;
        // image.bin is committed up front at guest VA 0x80000000 (rtld) + 0x80020000 (main).
        if (TryQuery(baseAddr + TriforceImageBase, out var img) && img.Type == 0x20000 && IsReadableCommitted(img))
            return true;
        if (TryQuery(baseAddr + TriforceImageBase + 0x20000, out var mainReg) && mainReg.Type == 0x20000 && IsReadableCommitted(mainReg))
            return true;
        return false;
    }

    ulong FindTriforceArena()
    {
        if (IsValidTriforceArena(TriforceFixedBase))
            return TriforceFixedBase;

        // Fallback scan if a future Triforce build relocates A64_HOST_BASE: find a contiguous 512 GiB
        // MEM_PRIVATE reservation containing committed readable guest memory.
        var all = Regions().ToList();
        int i = 0;
        while (i < all.Count)
        {
            if (all[i].State == 0x10000 || all[i].Type != 0x20000) { i++; continue; }
            ulong runStart = all[i].Base;
            ulong runEnd = all[i].Base + all[i].Size;
            int j = i + 1;
            while (j < all.Count && all[j].State != 0x10000 && all[j].Type == 0x20000 && all[j].Base == runEnd)
            {
                runEnd += all[j].Size;
                j++;
            }
            if (runEnd - runStart == ArenaSize)
            {
                if (IsValidTriforceArena(runStart)) return runStart;
                for (int k = i; k < j; k++)
                    if (IsReadableCommitted(all[k])) return runStart;
            }
            else if (runEnd - runStart > ArenaSize)
            {
                ulong prevAb = ulong.MaxValue;
                for (int k = i; k < j; k++)
                {
                    ulong ab = all[k].AllocBase;
                    if (ab == prevAb || ab < runStart || ab + ArenaSize > runEnd) continue;
                    prevAb = ab;
                    if (IsValidTriforceArena(ab)) return ab;
                }
            }
            i = j;
        }
        return 0;
    }

    /// Placeholders split the arena reservation (2^39 + 2 MiB, host_memory.cpp) into many pieces with
    /// their own allocation bases, so find it by shape: a start S where S and S + size are both region
    /// boundaries, all address space in between is in use, and it holds mapped views (guest pages).
    /// virtual_base is S rounded up to 2 MiB.
    ulong FindArena()
    {
        var all = Regions().ToList();
        var bounds = new HashSet<ulong>();
        foreach (var r in all) { bounds.Add(r.Base); bounds.Add(r.Base + r.Size); }
        foreach (var r in all)
        {
            if (r.State == 0x10000 || r.Base == Backing) continue;
            ulong s = r.Base, e = s + ArenaSize + HugePage;
            if (!bounds.Contains(e)) continue;
            bool contiguous = true; int views = 0;
            foreach (var q in all)
            {
                if (q.Base + q.Size <= s || q.Base >= e) continue;
                if (q.State == 0x10000) { contiguous = false; break; }
                if (q.Type == 0x40000 && q.State == 0x1000) views++;
            }
            if (contiguous && views > 0) return (s + HugePage - 1) & ~(HugePage - 1);
        }
        return 0;
    }

    /// Committed, readable guest pages as (guest VA, size).
    public IEnumerable<(ulong va, ulong size)> GuestRegions()
    {
        if (Arena == 0) yield break;
        ulong arenaEnd = Arena + ArenaSize;
        foreach (var r in Regions(Arena, arenaEnd))
        {
            if (!IsReadableCommitted(r)) continue;
            ulong start = Math.Max(r.Base, Arena);
            ulong end = Math.Min(r.Base + r.Size, arenaEnd);
            if (end > start) yield return (start - Arena, end - start);
        }
    }

    /// Reads guest virtual memory safely; returns false on out-of-range VAs or uncommitted VEH pages.
    public bool ReadVa(ulong va, byte[] buf, int len)
    {
        if (Arena == 0 || len < 0 || (uint)len > (uint)buf.Length) return false;
        if (len == 0) return true;
        if (va >= ArenaSize || (ulong)len > ArenaSize - va) return false;
        return Read(Arena + va, buf, len);
    }

    public ulong ReadU64(ulong va) { var b = new byte[8]; return ReadVa(va, b, 8) ? BitConverter.ToUInt64(b) : 0; }

    public bool Read(ulong host, byte[] buf, int len)
        => ReadProcessMemory(Handle, (IntPtr)host, buf, (IntPtr)len, out var n) && (long)n == len;

    public void Dispose() => CloseHandle(Handle);

    [StructLayout(LayoutKind.Sequential)]
    struct MBI
    {
        public IntPtr BaseAddress, AllocationBase; public uint AllocationProtect; public ushort PartitionId;
        public IntPtr RegionSize; public uint State, Protect, Type;
    }
    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr h, out uint exitCode);
    [DllImport("kernel32.dll")] static extern IntPtr VirtualQueryEx(IntPtr h, IntPtr a, out MBI m, IntPtr len);
    [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr h, IntPtr a, byte[] buf, IntPtr len, out IntPtr read);
}
