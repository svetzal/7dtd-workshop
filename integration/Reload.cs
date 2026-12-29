using System;
using System.IO;
using System.Reflection;
using Workshop;

class Reload
{
    static void Check(bool result, string message)
    {
        if (!result) throw new Exception(message);
    }

    static void Main(string[] args)
    {
        var loader = new ReloadableView();
        string file = "Diagnostics.bytes";
        bool Apply(string build, int? percent = null)
        {
            File.Copy(build + "/Workshop.Diagnostics.dll", file, true);
            return loader.Refresh(file, percent);
        }
        Check(Apply("first") && loader.Current.LineCount(0) == 100, "Initial scan failed");
        Check(!Apply("first", 25) && loader.Current.LineCount(0) == 125, "Unchanged file did not rescan");
        Check(Apply("second", 25) && loader.Current.LineCount(0) == 225, "Replacement did not run");
        try { Apply("broken"); throw new Exception("Failed scan accepted"); }
        catch (InvalidOperationException) { }
        File.WriteAllText(file, "incomplete update");
        try { loader.Refresh(file, null); throw new Exception("Invalid image accepted"); }
        catch (BadImageFormatException) { }
        Check(loader.Current.LineCount(0) == 225 && loader.Revision == 2 && loader.Count == 1,
            "Replacement damaged the last good snapshot");
        Check(Apply("first") && loader.Current.LineCount(0) == 100, "Could not revert");
        var actual = Assembly.Load(File.ReadAllBytes(args[0]));
        Check(actual.CreateInstance("Workshop.Diagnostics") is IWorkshopView, "Incompatible game view");
        Console.WriteLine("Mono passed initial load, refresh, replacement, failed updates, revert and production view creation.");
    }
}
