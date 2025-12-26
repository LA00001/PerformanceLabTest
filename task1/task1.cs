using System;
using System.Text;

public static class Program
{
    /// <summary>
    /// Строит путь обхода для круга из n элементов при шаге m.
    /// Мы стартуем с элемента 1 и каждый раз смещаемся на (m-1) позиций по кругу,
    /// записывая посещённые элементы, пока снова не вернёмся к 1.
    /// </summary>
    private static string BuildPath(int n, int m)
    {
        int i = 0; // индекс текущего элемента в массиве (0-based: 0 соответствует элементу "1")
        var sb = new StringBuilder();

        while (true)
        {
            // добавляем номер текущего элемента (переводим из индекса в номер: i=0 -> "1")
            sb.Append(i + 1);

            // переходим на следующий элемент по кругу:
            // шаг m означает "перескочить" (m-1) элементов вперёд
            i = (i + (m - 1)) % n;

            // если вернулись к началу (элемент 1), завершаем
            if (i == 0) break;
        }

        return sb.ToString();
    }

    public static void Main(string[] args)
    {
        // Ожидаем 4 аргумента: n1 m1 n2 m2
        // где (n1, m1) — параметры первого круга, (n2, m2) — второго
        if (args.Length != 4) return;

        int n1 = int.Parse(args[0]);
        int m1 = int.Parse(args[1]);
        int n2 = int.Parse(args[2]);
        int m2 = int.Parse(args[3]);

        // Склеиваем путь для первого круга и путь для второго круга
        Console.Write(BuildPath(n1, m1) + BuildPath(n2, m2));
    }
}
