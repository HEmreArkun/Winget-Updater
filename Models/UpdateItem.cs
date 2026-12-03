namespace WingetUpdater.Models;

public sealed record UpdateItem(string Name, string Id, string InstalledVersion, string AvailableVersion, string Source);
