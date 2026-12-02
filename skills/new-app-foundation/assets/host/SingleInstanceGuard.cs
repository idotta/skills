namespace App.Host.Services;

internal static class SingleInstanceGuard
{
    // The file is the mutex. All processes that can open the same data root contend on the same file,
    // across login sessions and path aliases. Keep the handle until every store using this root has closed.
    public static FileStream Acquire(DevInstance instance)
    {
        Directory.CreateDirectory(instance.DataRoot);
        string path = Path.Combine(instance.DataRoot, ".app-instance");
        FileStream lease = File.Open(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        try
        {
            if (instance.IsSynthetic)
            {
                File.Delete(instance.DriverPortFile);
            }
            return lease;
        }
        catch
        {
            lease.Dispose();
            throw;
        }
    }
}
