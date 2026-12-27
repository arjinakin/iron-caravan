using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

/// <summary>Oyun kodunda yasak olan hazır koleksiyon ve sıralamaları yakalar (proje sunumu, "Six rules").</summary>
public class BannedApiTests
{
    static readonly Regex Banned = new Regex(
        @"\b(Stack|Queue|LinkedList|PriorityQueue|SortedList|SortedSet|SortedDictionary)\s*<" +
        @"|\.Sort\s*\(|\bOrderBy(Descending)?\b|\busing\s+System\.Linq\b");

    static readonly Regex Comments = new Regex(@"//[^\n]*|/\*.*?\*/", RegexOptions.Singleline);

    [Test]
    public void GameplayCode_UsesNoBannedApi()
    {
        var found = new List<string>();
        string[] files = Directory.GetFiles(Path.Combine(Application.dataPath, "Scripts"), "*.cs", SearchOption.AllDirectories);
        Assert.Greater(files.Length, 0);
        foreach (string file in files)
        {
            // Yorumlar silinir, satır sonları kalır: satır numarası doğru çıkar.
            string code = Comments.Replace(File.ReadAllText(file), m => Regex.Replace(m.Value, @"[^\n]", " "));
            foreach (Match match in Banned.Matches(code))
            {
                int line = 1;
                for (int i = 0; i < match.Index; i++) if (code[i] == '\n') line++;
                found.Add($"{Path.GetFileName(file)}:{line} {match.Value}");
            }
        }
        Assert.IsEmpty(found, "Yasak kullanım:\n" + string.Join("\n", found));
    }

    [TestCase("var s = new Stack<int>();")]
    [TestCase("Queue<Passenger> line;")]
    [TestCase("System.Collections.Generic.LinkedList<int> cars;")]
    [TestCase("goods.Sort(compare);")]
    [TestCase("Array.Sort(goods);")]
    [TestCase("goods.OrderBy(g => g.Price);")]
    [TestCase("using System.Linq;")]
    public void Pattern_CatchesBannedApi(string code) => Assert.IsTrue(Banned.IsMatch(code));

    [TestCase("var s = new ArrayStack<int>();")]
    [TestCase("RingQueue<Passenger> line;")]
    [TestCase("MarketBoard.InsertionSort(goods, compare);")]
    public void Pattern_AllowsOwnCollections(string code) => Assert.IsFalse(Banned.IsMatch(code));
}
