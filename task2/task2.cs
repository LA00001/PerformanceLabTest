using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;

/// <summary>
/// Точная десятичная арифметика на основе пары (Мантисса, Масштаб):
/// значение = Mantissa * 10^(-Scale).
/// Scale может быть отрицательным (тогда число умножается на 10^|Scale|).
/// </summary>
public readonly struct BigDec : IComparable<BigDec>
{
    public BigInteger Mantissa { get; }   // целая мантисса (хранит все цифры без точки)
    public int Scale { get; }             // сколько цифр после точки (может быть отрицательным)

    public BigDec(BigInteger mantissa, int scale)
    {
        Mantissa = mantissa;
        Scale = scale;
    }

    /// <summary>
    /// Парсинг числа из строки (поддерживает знак, точку и экспоненту e/E).
    /// Пример: "-12.34e2"
    /// </summary>
    public static BigDec Parse(string s)
    {
        s = s.Trim();
        if (s.Length == 0) throw new FormatException("Пустое число");

        // 1) Обрабатываем знак
        int sign = 1;
        if (s[0] == '+') s = s.Substring(1);
        else if (s[0] == '-')
        {
            sign = -1;
            s = s.Substring(1);
        }

        // 2) Обрабатываем экспоненту (e/E)
        int exp = 0;
        int ePos = s.IndexOfAny(new[] { 'e', 'E' });
        if (ePos >= 0)
        {
            exp = int.Parse(s.Substring(ePos + 1));
            s = s.Substring(0, ePos);
        }

        // 3) Учитываем десятичную точку: убираем точку, увеличиваем scale на длину дробной части
        int scale = 0;
        int dotPos = s.IndexOf('.');
        string digits;
        if (dotPos >= 0)
        {
            int fracLen = s.Length - dotPos - 1; // сколько цифр после точки
            scale = fracLen;
            digits = s.Remove(dotPos, 1);        // удаляем точку -> получаем все цифры подряд
        }
        else
        {
            digits = s;
        }

        // Если строка стала пустой, это 0
        if (digits.Length == 0) digits = "0";

        // Мантисса — большое целое число со знаком
        BigInteger mant = BigInteger.Parse(digits) * sign;

        // 4) Экспонента: value * 10^exp => уменьшаем scale на exp
        scale -= exp;

        // Нормализуем: убираем "лишние" нули в конце мантиссы при scale > 0
        return Normalize(new BigDec(mant, scale));
    }

    // Кэш степеней 10 для ускорения (10^p)
    private static readonly Dictionary<int, BigInteger> Pow10Cache =
        new Dictionary<int, BigInteger>() { { 0, BigInteger.One } };

    /// <summary>
    /// Возвращает 10^p (p >= 0), используя кэш.
    /// </summary>
    private static BigInteger Pow10(int p)
    {
        if (p < 0) throw new ArgumentOutOfRangeException(nameof(p));
        if (Pow10Cache.TryGetValue(p, out var v)) return v;

        // Строим итеративно от ближайшей закэшированной степени
        int best = 0;
        foreach (var k in Pow10Cache.Keys)
            if (k > best && k < p) best = k;

        v = Pow10Cache[best];
        for (int i = best; i < p; i++) v *= 10;

        Pow10Cache[p] = v;
        return v;
    }

    /// <summary>
    /// Нормализация: если scale > 0, убираем нули на конце мантиссы.
    /// Пример: 1200 * 10^-2 => 12 * 10^0
    /// </summary>
    public static BigDec Normalize(BigDec x)
    {
        BigInteger mant = x.Mantissa;
        int scale = x.Scale;

        // Ноль всегда храним в нормальном виде
        if (mant.IsZero) return new BigDec(BigInteger.Zero, 0);

        // Пока есть дробная часть (scale > 0) и мантисса делится на 10 без остатка — делим
        while (scale > 0)
        {
            BigInteger rem;
            var div = BigInteger.DivRem(mant, 10, out rem);
            if (!rem.IsZero) break; // дальше делить нельзя — потеряем точность

            mant = div;
            scale--;
        }

        return new BigDec(mant, scale);
    }

    /// <summary>
    /// Сложение с приведением к общему масштабу (общему scale).
    /// </summary>
    public static BigDec Add(BigDec a, BigDec b)
    {
        int common = Math.Max(a.Scale, b.Scale);

        BigInteger am = a.Mantissa;
        BigInteger bm = b.Mantissa;

        // Приводим мантиссы к одному масштабу
        if (a.Scale != common)
            am *= Pow10(common - a.Scale);

        if (b.Scale != common)
            bm *= Pow10(common - b.Scale);

        return Normalize(new BigDec(am + bm, common));
    }

    /// <summary>
    /// Вычитание = сложение с отрицательной мантиссой
    /// </summary>
    public static BigDec Sub(BigDec a, BigDec b) => Add(a, new BigDec(-b.Mantissa, b.Scale));

    /// <summary>
    /// Умножение: мантиссы перемножаются, масштабы складываются
    /// </summary>
    public static BigDec Mul(BigDec a, BigDec b)
    {
        return Normalize(new BigDec(a.Mantissa * b.Mantissa, a.Scale + b.Scale));
    }

    /// <summary>
    /// Сравнение чисел: приводим к общему масштабу и сравниваем мантиссы.
    /// </summary>
    public int CompareTo(BigDec other)
    {
        int common = Math.Max(this.Scale, other.Scale);

        BigInteger am = this.Mantissa;
        BigInteger bm = other.Mantissa;

        if (this.Scale != common)
            am *= Pow10(common - this.Scale);

        if (other.Scale != common)
            bm *= Pow10(common - other.Scale);

        return am.CompareTo(bm);
    }
}

public static class Program
{
    /// <summary>
    /// Парсит строку с двумя числами "a b" (разделитель — пробел/таб).
    /// </summary>
    private static (BigDec, BigDec) ParseTwo(string line)
    {
        var parts = line.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2) throw new FormatException("В строке должно быть 2 числа");
        return (BigDec.Parse(parts[0]), BigDec.Parse(parts[1]));
    }

    public static void Main(string[] args)
    {
        // Ожидаем: путь к файлу эллипса и путь к файлу точек
        if (args.Length != 2) return;

        Console.OutputEncoding = Encoding.UTF8;

        string ellipsePath = args[0];
        string pointsPath = args[1];

        // Читаем эллипс: 2 непустые строки
        // 1-я: cx cy (центр)
        // 2-я: rx ry (радиусы)
        var ellipseLines = new List<string>();
        foreach (var ln in File.ReadAllLines(ellipsePath))
        {
            var t = ln.Trim();
            if (t.Length > 0) ellipseLines.Add(t);
        }

        var (cx, cy) = ParseTwo(ellipseLines[0]);
        var (rx, ry) = ParseTwo(ellipseLines[1]);

        // Подготовим константы:
        // Правая часть в уравнении: (x-cx)^2/ rx^2 + (y-cy)^2/ ry^2 ? 1
        // Чтобы не делить, используем форму:
        // (x-cx)^2 * ry^2 + (y-cy)^2 * rx^2 ? rx^2 * ry^2
        var rx2 = BigDec.Mul(rx, rx);
        var ry2 = BigDec.Mul(ry, ry);
        var right = BigDec.Mul(rx2, ry2);

        var outputs = new List<string>();

        // Читаем точки и для каждой определяем:
        // 0 — на границе
        // 1 — внутри
        // 2 — снаружи
        foreach (var ln in File.ReadAllLines(pointsPath))
        {
            var t = ln.Trim();
            if (t.Length == 0) continue;

            var (x, y) = ParseTwo(t);

            // dx = x - cx, dy = y - cy
            var dx = BigDec.Sub(x, cx);
            var dy = BigDec.Sub(y, cy);

            // dx^2, dy^2
            var dx2 = BigDec.Mul(dx, dx);
            var dy2 = BigDec.Mul(dy, dy);

            // left = dx^2 * ry^2 + dy^2 * rx^2
            var left = BigDec.Add(
                BigDec.Mul(dx2, ry2),
                BigDec.Mul(dy2, rx2)
            );

            int cmp = left.CompareTo(right);
            if (cmp == 0) outputs.Add("0");     // на границе
            else if (cmp < 0) outputs.Add("1"); // внутри
            else outputs.Add("2");              // снаружи
        }

        Console.Write(string.Join("\n", outputs));
    }
}
