using System.Text;

namespace Memory.Core.Services;

/// <summary>
/// 取汉字拼音首字母，用于搜索（输入 zx 命中「张迅」）。
/// GB2312 一级汉字按拼音排序，用 23 个边界码判断首字母；
/// 非常用字（二级汉字）不在此列，原样跳过。
/// </summary>
public static class PinyinInitials
{
    private const string Letters = "ABCDEFGHJKLMNOPQRSTWXYZ";

    private static readonly int[] Boundaries =
    {
        0xB0A1, 0xB0C5, 0xB2C1, 0xB4EE, 0xB6EA, 0xB7A2, 0xB8C1,
        0xB9FE, 0xBBF7, 0xBFA6, 0xC0AC, 0xC2E8, 0xC4C3, 0xC5B6,
        0xC5BE, 0xC6DA, 0xC8BB, 0xC8F6, 0xCBFA, 0xCDDA, 0xCEF4,
        0xD1B9, 0xD4D1,
    };

    private static readonly Encoding Gb2312 = CreateEncoding();

    private static Encoding CreateEncoding()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding("gb2312");
    }

    /// <summary>整段文字转拼音首字母，英文数字保留并转大写，其他字符忽略。</summary>
    public static string Of(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(text.Length);

        foreach (var ch in text)
        {
            if (ch >= 0x4E00 && ch <= 0x9FFF)
            {
                var initial = InitialOf(ch);

                if (initial != '\0')
                {
                    builder.Append(initial);
                }
            }
            else if (char.IsLetterOrDigit(ch))
            {
                builder.Append(char.ToUpperInvariant(ch));
            }
        }

        return builder.ToString();
    }

    private static char InitialOf(char ch)
    {
        var bytes = Gb2312.GetBytes([ch]);

        if (bytes.Length != 2)
        {
            return '\0';
        }

        var code = (bytes[0] << 8) | bytes[1];

        // 一级汉字区间 B0A1–D7F9；二级汉字不按拼音排列，直接放弃
        if (code < 0xB0A1 || code > 0xD7F9)
        {
            return '\0';
        }

        var index = 0;

        for (var i = 0; i < Boundaries.Length; i++)
        {
            if (code >= Boundaries[i])
            {
                index = i;
            }
            else
            {
                break;
            }
        }

        return Letters[index];
    }
}
