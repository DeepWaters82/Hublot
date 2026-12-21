using System.Runtime.InteropServices;

namespace Hublot.Interop;

/// <summary>Mise en veille du PC (Caféine › « Mettre en veille dans », 3.9.5 ; « veille prolongée », 3.9.6).</summary>
internal static unsafe partial class SleepPower
{
    private const uint TOKEN_ADJUST_PRIVILEGES = 0x20, TOKEN_QUERY = 0x8, SE_PRIVILEGE_ENABLED = 0x2;

    [StructLayout(LayoutKind.Sequential, Pack = 4)] // LUID : deux DWORD, alignés sur 4 (pas sur 8)
    private struct TOKEN_PRIVILEGES
    {
        public uint PrivilegeCount;
        public long Luid;
        public uint Attributes;
    }

    /// <summary>
    /// Veille (S3, ou veille moderne selon le PC ; jamais la mise en veille prolongée). SetSuspendState demande le
    /// privilège SeShutdownPrivilege, que tout utilisateur possède mais désactivé : on l'active d'abord. Renvoie
    /// false si Windows refuse (code d'erreur dans <paramref name="error"/>).
    /// </summary>
    public static bool Sleep(out int error) => Suspend(hibernate: false, out error);

    /// <summary>Veille prolongée (S4, 3.9.6) : refusée par Windows si elle est désactivée (powercfg /h off).</summary>
    public static bool Hibernate(out int error) => Suspend(hibernate: true, out error);

    /// <summary>La veille prolongée est-elle possible (activée, fichier d'hibernation présent) ?</summary>
    public static bool HibernateAllowed()
    {
        try
        {
            return IsPwrHibernateAllowed() != 0;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static bool Suspend(bool hibernate, out int error)
    {
        EnableShutdownPrivilege();
        if (SetSuspendState(hibernate ? (byte)1 : (byte)0, 0, 0) != 0)
        {
            error = 0;
            return true;
        }
        error = Marshal.GetLastPInvokeError();
        return false;
    }

    [LibraryImport("powrprof.dll")]
    private static partial byte IsPwrHibernateAllowed();

    private static void EnableShutdownPrivilege()
    {
        nint token;
        if (OpenProcessToken(GetCurrentProcess(), TOKEN_ADJUST_PRIVILEGES | TOKEN_QUERY, &token) == 0) return;
        try
        {
            long luid;
            if (LookupPrivilegeValueW(null, "SeShutdownPrivilege", &luid) == 0) return;
            var privileges = new TOKEN_PRIVILEGES { PrivilegeCount = 1, Luid = luid, Attributes = SE_PRIVILEGE_ENABLED };
            AdjustTokenPrivileges(token, 0, &privileges, 0, null, null);
        }
        finally
        {
            CloseHandle(token);
        }
    }

    [LibraryImport("powrprof.dll", SetLastError = true)]
    private static partial byte SetSuspendState(byte hibernate, byte force, byte wakeupEventsDisabled);

    [LibraryImport("kernel32.dll")]
    private static partial nint GetCurrentProcess();

    [LibraryImport("kernel32.dll")]
    private static partial int CloseHandle(nint handle);

    [LibraryImport("advapi32.dll")]
    private static partial int OpenProcessToken(nint process, uint access, nint* token);

    [LibraryImport("advapi32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int LookupPrivilegeValueW(string? system, string name, long* luid);

    [LibraryImport("advapi32.dll")]
    private static partial int AdjustTokenPrivileges(nint token, int disableAll, TOKEN_PRIVILEGES* state, uint length, void* previous, uint* returnLength);
}
