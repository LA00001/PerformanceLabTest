using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

public static class Program
{
    /// <summary>
    /// Пытаемся достать int из JsonNode.
    /// В System.Text.Json.Nodes метод TryGetValue<T> есть у JsonValue,
    /// поэтому отдельно обрабатываем этот случай.
    /// </summary>
    private static bool TryGetInt(JsonNode node, out int value)
    {
        value = 0;
        if (node == null) return false;

        // TryGetValue<T> есть у JsonValue (например, если id хранится как число)
        if (node is JsonValue jv && jv.TryGetValue<int>(out value))
            return true;

        // На всякий случай: если id оказался строкой ("123"), пробуем распарсить
        return int.TryParse(node.ToString(), out value);
    }

    /// <summary>
    /// Рекурсивно обходим JSON-дерево tests и подставляем "value" по "id"
    /// из заранее собранной мапы (id -> value).
    /// </summary>
    private static void Walk(JsonNode node, Dictionary<int, JsonNode> map)
    {
        if (node == null) return;

        // Если текущий узел — объект { ... }
        if (node is JsonObject obj)
        {
            // Если у объекта есть поле "id" и поле "value",
            // и для этого id есть значение в map — подставляем его в "value"
            if (obj.TryGetPropertyValue("id", out var idNode) &&
                TryGetInt(idNode, out var id) &&
                obj.ContainsKey("value") &&
                map.TryGetValue(id, out var mappedValue))
            {
                // DeepClone нужен, чтобы корректно копировать JsonNode-значение
                obj["value"] = mappedValue == null ? null : mappedValue.DeepClone();
            }

            // Обходим все поля объекта и рекурсивно спускаемся дальше
            foreach (var kv in obj)
                Walk(kv.Value, map);
        }
        // Если текущий узел — массив [ ... ]
        else if (node is JsonArray arr)
        {
            foreach (var child in arr)
                Walk(child, map);
        }
    }

    public static void Main(string[] args)
    {
        // Ожидаем 3 аргумента: values.json tests.json report.json
        if (args.Length != 3) return;

        Console.OutputEncoding = Encoding.UTF8;

        string valuesPath = args[0]; // путь к файлу со значениями (id -> value)
        string testsPath = args[1];  // путь к файлу с деревом тестов
        string reportPath = args[2]; // путь, куда сохранить итоговый report.json

        // Загружаем JSON
        JsonNode valuesNode = JsonNode.Parse(File.ReadAllText(valuesPath, Encoding.UTF8));
        JsonNode testsNode = JsonNode.Parse(File.ReadAllText(testsPath, Encoding.UTF8));

        // Если парсинг не удался — выходим
        if (valuesNode == null || testsNode == null) return;

        // Собираем мапу: id -> value из values.json
        var map = new Dictionary<int, JsonNode>();

        // В values.json ожидаем объект вида { "values": [ { "id": ..., "value": ... }, ... ] }
        if (valuesNode is JsonObject valuesObj &&
            valuesObj.TryGetPropertyValue("values", out var valuesArrNode) &&
            valuesArrNode is JsonArray valuesArr)
        {
            foreach (var item in valuesArr)
            {
                // Берем id и value из каждого элемента массива
                if (item is JsonObject it &&
                    it.TryGetPropertyValue("id", out var idNode) &&
                    TryGetInt(idNode, out var id) &&
                    it.TryGetPropertyValue("value", out var valNode))
                {
                    // valNode может быть null — это нормально
                    map[id] = valNode;
                }
            }
        }

        // Обходим дерево tests и подставляем значения
        Walk(testsNode, map);

        // Сохраняем результат в report.json (с красивыми отступами)
        var options = new JsonSerializerOptions { WriteIndented = true };
        File.WriteAllText(reportPath, testsNode.ToJsonString(options), Encoding.UTF8);

        // Для удобства выводим полный путь, куда записали отчет
        var full = Path.GetFullPath(reportPath);
        Console.WriteLine("Report saved to: " + full);
    }
}
