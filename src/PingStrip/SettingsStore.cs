using System;
using System.IO;
using System.Xml.Serialization;

namespace PingStrip;

internal static class SettingsStore
{
    private static readonly XmlSerializer Serializer = new(typeof(AppSettings));

    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PingStrip", "settings.xml");

    public static AppSettings Load(string path)
    {
        if (!File.Exists(path))
            return AppSettings.CreateDefault();

        try
        {
            using FileStream stream = File.OpenRead(path);
            var settings = (AppSettings)Serializer.Deserialize(stream);
            settings.Normalize();
            return settings;
        }
        catch (InvalidOperationException)
        {
            // Unreadable XML: keep the user's file, because the next save overwrites it.
            File.Copy(path, path + ".bak", true);
            return AppSettings.CreateDefault();
        }
    }

    public static void Save(string path, AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + ".tmp";
        using (FileStream stream = File.Create(temporary))
            Serializer.Serialize(stream, settings);

        if (File.Exists(path))
            File.Replace(temporary, path, null);
        else
            File.Move(temporary, path);
    }
}
