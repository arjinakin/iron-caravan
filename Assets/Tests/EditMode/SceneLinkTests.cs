using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Sahne ve prefab'lardaki düğme bağlantıları var olan sınıfları göstermeli. Sınıf başka derlemeye taşınınca
/// eski ad kalırsa Unity hata vermez, düğme sessizce çalışmaz.
/// </summary>
public class SceneLinkTests
{
    static readonly Regex Link = new Regex(@"m_(?:Target|ObjectArgument)AssemblyTypeName: (\S[^\r\n]*)");

    [Test]
    public void ButtonLinks_PointToExistingTypes()
    {
        var missing = new HashSet<string>();
        int count = 0;
        foreach (string pattern in new[] { "*.unity", "*.prefab" })
            foreach (string file in Directory.GetFiles(Application.dataPath, pattern, SearchOption.AllDirectories))
                foreach (Match match in Link.Matches(File.ReadAllText(file)))
                {
                    count++;
                    if (Type.GetType(match.Groups[1].Value) == null) missing.Add(Path.GetFileName(file) + ": " + match.Groups[1].Value);
                }
        Assert.Greater(count, 0);
        Assert.IsEmpty(missing, "Bulunamayan sınıflar:\n" + string.Join("\n", missing));
    }
}
