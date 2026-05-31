using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using Newtonsoft.Json;

// Модели данных
public enum Rarity { Common, Rare, Epic, Legendary }

public abstract class Artifact
{
    public int Id { get; set; }
    public string Name { get; set; }
    public int PowerLevel { get; set; }
    public Rarity Rarity { get; set; }
    public abstract string ExportToJson();
    public abstract string ExportToXml();
}

public class AntiqueArtifact : Artifact
{
    public int Age { get; set; }
    public string OriginRealm { get; set; }
    public override string ExportToJson() => JsonConvert.SerializeObject(this, Formatting.Indented);
    public override string ExportToXml() => new XElement("AntiqueArtifact",
        new XElement("Id", Id), new XElement("Name", Name),
        new XElement("PowerLevel", PowerLevel), new XElement("Rarity", Rarity),
        new XElement("Age", Age), new XElement("OriginRealm", OriginRealm)).ToString();
}

public class ModernArtifact : Artifact
{
    public double TechLevel { get; set; }
    public string Manufacturer { get; set; }
    public override string ExportToJson() => JsonConvert.SerializeObject(this, Formatting.Indented);
    public override string ExportToXml() => new XElement("ModernArtifact",
        new XElement("Id", Id), new XElement("Name", Name),
        new XElement("PowerLevel", PowerLevel), new XElement("Rarity", Rarity),
        new XElement("TechLevel", TechLevel), new XElement("Manufacturer", Manufacturer)).ToString();
}

public class LegendaryArtifact : Artifact
{
    public string CurseDescription { get; set; }
    public bool IsCursed { get; set; }
    public override string ExportToJson() => JsonConvert.SerializeObject(this, Formatting.Indented);
    public override string ExportToXml() => new XElement("LegendaryArtifact",
        new XElement("Id", Id), new XElement("Name", Name),
        new XElement("PowerLevel", PowerLevel), new XElement("Rarity", Rarity),
        new XElement("CurseDescription", CurseDescription), new XElement("IsCursed", IsCursed)).ToString();
}

// Интерфейсы
public interface IExportable { string ExportToJson(); string ExportToXml(); }
public interface IDataProcessor<T> where T : Artifact
{
    List<T> LoadData(string filePath);
    void SaveData(List<T> data, string filePath);
}

// Обработчики файлов
public class XmlProcessor : IDataProcessor<AntiqueArtifact>
{
    public List<AntiqueArtifact> LoadData(string filePath)
    {
        try
        {
            var serializer = new XmlSerializer(typeof(List<AntiqueArtifact>), new XmlRootAttribute("ArrayOfAntiqueArtifact"));
            using var reader = new StreamReader(filePath);
            return (List<AntiqueArtifact>)serializer.Deserialize(reader);
        }
        catch { throw new Exception("Ошибка загрузки XML"); }
    }
    public void SaveData(List<AntiqueArtifact> data, string filePath) { /* не требуется */ }
}

public class JsonProcessor : IDataProcessor<ModernArtifact>
{
    public List<ModernArtifact> LoadData(string filePath)
    {
        try { return JsonConvert.DeserializeObject<List<ModernArtifact>>(File.ReadAllText(filePath)); }
        catch { throw new Exception("Ошибка загрузки JSON"); }
    }
    public void SaveData(List<ModernArtifact> data, string filePath) { }
}

public class LegendaryProcessor : IDataProcessor<LegendaryArtifact>
{
    public List<LegendaryArtifact> LoadData(string filePath)
    {
        var result = new List<LegendaryArtifact>();
        try
        {
            int id = 100;
            foreach (var line in File.ReadAllLines(filePath))
            {
                var parts = line.Split('|');
                if (parts.Length != 5) continue;
                result.Add(new LegendaryArtifact
                {
                    Id = id++,
                    Name = parts[0],
                    PowerLevel = int.Parse(parts[1]),
                    Rarity = Enum.Parse<Rarity>(parts[2]),
                    CurseDescription = parts[3],
                    IsCursed = bool.Parse(parts[4])
                });
            }
        }
        catch { throw new Exception("Ошибка загрузки текстового файла"); }
        return result;
    }
    public void SaveData(List<LegendaryArtifact> data, string filePath) { }
}

// Менеджер магазина
public class ShopManager
{
    public List<Artifact> AllArtifacts { get; private set; } = new List<Artifact>();

    public void LoadAllData()
    {
        AllArtifacts.Clear();
        AllArtifacts.AddRange(new XmlProcessor().LoadData("antique.xml"));
        AllArtifacts.AddRange(new JsonProcessor().LoadData("modern.json"));
        AllArtifacts.AddRange(new LegendaryProcessor().LoadData("legends.txt"));
    }

    public IEnumerable<Artifact> FindCursedArtifacts() =>
        AllArtifacts.OfType<LegendaryArtifact>().Where(l => l.IsCursed && l.PowerLevel > 50);

    public var GroupByRarity() =>
        AllArtifacts.GroupBy(a => a.Rarity).Select(g => new { Rarity = g.Key, Count = g.Count() });

    public IEnumerable<Artifact> TopByPower(int count) =>
        AllArtifacts.OrderByDescending(a => a.PowerLevel).Take(count);

    public void GenerateReport()
    {
        var stats = AllArtifacts.GroupBy(a => a.Rarity)
            .Select(g => $"{g.Key}: средняя сила = {g.Average(a => a.PowerLevel):F2}, кол-во = {g.Count()}");
        File.WriteAllLines("report.txt", stats);
    }

    public void ExportResults(IEnumerable<Artifact> artifacts, string jsonPath, string xmlPath)
    {
        var list = artifacts.ToList();
        File.WriteAllText(jsonPath, JsonConvert.SerializeObject(list, Formatting.Indented));
        var xml = new XElement("Artifacts", list.Select(a => XElement.Parse(a.ExportToXml())));
        File.WriteAllText(xmlPath, xml.ToString());
    }
}

// Консольное приложение
class Program
{
    static void CreateSampleFiles()
    {
        if (!File.Exists("antique.xml"))
        {
            var antiques = new List<AntiqueArtifact>
            {
                new AntiqueArtifact { Id = 1, Name = "Amulet of Yendor", PowerLevel = 95, Rarity = Rarity.Legendary, Age = 1200, OriginRealm = "Arcadia" }
            };
            var serializer = new XmlSerializer(typeof(List<AntiqueArtifact>), new XmlRootAttribute("ArrayOfAntiqueArtifact"));
            using var writer = new StreamWriter("antique.xml");
            serializer.Serialize(writer, antiques);
        }
        if (!File.Exists("modern.json"))
            File.WriteAllText("modern.json", "[{\"Id\":2,\"Name\":\"Hyper Phase Blaster\",\"PowerLevel\":88,\"Rarity\":\"Epic\",\"TechLevel\":9.5,\"Manufacturer\":\"TechMage Inc.\"}]");
        if (!File.Exists("legends.txt"))
            File.WriteAllText("legends.txt", "Sword of Destiny|100|Legendary|Drains life from the wielder|true");
    }

    static void Main()
    {
        CreateSampleFiles();
        var shop = new ShopManager();
        try { shop.LoadAllData(); Console.WriteLine($"Загружено артефактов: {shop.AllArtifacts.Count}"); }
        catch (Exception ex) { Console.WriteLine($"Ошибка: {ex.Message}"); return; }

        while (true)
        {
            Console.WriteLine("\n1 - Проклятые (сила>50)\n2 - Группировка по редкости\n3 - Топ N по силе\n4 - Отчёт\n5 - Экспорт проклятых\n0 - Выход");
            var choice = Console.ReadLine();
            if (choice == "0") break;
            switch (choice)
            {
                case "1":
                    var cursed = shop.FindCursedArtifacts();
                    foreach (var a in cursed) Console.WriteLine($"{a.Name} ({a.PowerLevel}) - проклят");
                    break;
                case "2":
                    foreach (var g in shop.GroupByRarity()) Console.WriteLine($"{g.Rarity}: {g.Count}");
                    break;
                case "3":
                    Console.Write("Введите N: ");
                    if (int.TryParse(Console.ReadLine(), out int n))
                        foreach (var a in shop.TopByPower(n)) Console.WriteLine($"{a.Name} - сила {a.PowerLevel}");
                    break;
                case "4":
                    shop.GenerateReport();
                    Console.WriteLine("Отчёт сохранён в report.txt");
                    break;
                case "5":
                    shop.ExportResults(shop.FindCursedArtifacts(), "cursed.json", "cursed.xml");
                    Console.WriteLine("Экспорт завершён (cursed.json, cursed.xml)");
                    break;
                default: Console.WriteLine("Неверный ввод"); break;
            }
        }
    }
}