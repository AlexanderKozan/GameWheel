namespace GameWheel.Core;

public static class PersonalFiles
{
    public static string Read(string defaults, string folder, string name)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name);
        if (!File.Exists(path))
            File.Copy(Path.Combine(defaults, name), path, overwrite: false);

        return File.ReadAllText(path);
    }
}
