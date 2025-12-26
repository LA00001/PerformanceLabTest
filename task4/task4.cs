using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

public static class Program
{
    // Максимально допустимое количество ходов по условию
    private const int LIMIT = 20;

    // Сообщение, если за 20 ходов привести массив к одному числу нельзя
    private const string MSG = "20 ходов недостаточно для приведения всех элементов массива к одному числу";

    /// <summary>
    /// Считает минимальное количество ходов, чтобы сделать все элементы массива одинаковыми.
    /// Один ход — это изменение элемента на 1 (по сути, сумма модулей отклонений от выбранного числа).
    ///
    /// Из математики: сумма |x - a| минимальна, когда a — медиана массива.
    /// Для чётного количества элементов медиан две — проверяем обе и берём минимум.
    /// </summary>
    private static int MinMoves(List<int> nums)
    {
        // Сортируем, чтобы удобно брать медиану
        nums.Sort();

        int n = nums.Count;
        if (n == 0) return 0;

        // Функция стоимости: сколько ходов нужно, чтобы все стали равны med
        int Cost(int med) => nums.Sum(x => Math.Abs(x - med));

        // Если элементов нечётное количество — медиана одна
        if (n % 2 == 1)
        {
            int med = nums[n / 2];
            return Cost(med);
        }
        // Если элементов чётное количество — медианы две (серединные элементы)
        else
        {
            int med1 = nums[n / 2 - 1];
            int med2 = nums[n / 2];
            return Math.Min(Cost(med1), Cost(med2));
        }
    }

    public static void Main(string[] args)
    {
        // Ожидаем 1 аргумент: путь к файлу с числами
        if (args.Length != 1) return;

        Console.OutputEncoding = Encoding.UTF8;

        var path = args[0];
        var nums = new List<int>();

        // Читаем числа: по одному числу в строке
        foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
        {
            var t = line.Trim();
            if (t.Length == 0) continue;
            nums.Add(int.Parse(t));
        }

        // Считаем минимальные ходы
        int moves = MinMoves(nums);

        // Если больше 20 — печатаем сообщение, иначе печатаем число
        if (moves > LIMIT) Console.Write(MSG);
        else Console.Write(moves);
    }
}
