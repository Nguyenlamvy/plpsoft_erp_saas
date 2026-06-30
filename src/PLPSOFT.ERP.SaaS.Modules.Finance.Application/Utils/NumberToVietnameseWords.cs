using System;
using System.Text;

namespace PLPSOFT.ERP.SaaS.Modules.Finance.Application.Utils;

public static class NumberToVietnameseWords
{
    private static readonly string[] ChuSo = { " không", " một", " hai", " ba", " bốn", " năm", " sáu", " bảy", " tám", " chín" };
    private static readonly string[] Tien = { "", " nghìn", " triệu", " tỷ", " nghìn tỷ", " triệu tỷ" };

    public static string Convert(decimal number)
    {
        if (number == 0) return "Không đồng";
        if (number < 0) return "Trừ " + Convert(Math.Abs(number));

        string sNumber = number.ToString("0");
        int len = sNumber.Length;
        int pool = (len + 2) / 3;
        string[] groups = new string[pool];

        for (int i = 0; i < pool; i++)
        {
            int start = Math.Max(0, len - 3 * (i + 1));
            int length = Math.Min(3, len - 3 * i);
            groups[i] = sNumber.Substring(start, length);
        }

        StringBuilder rs = new StringBuilder();
        for (int i = pool - 1; i >= 0; i--)
        {
            string g = ReadGroup(groups[i], i == pool - 1);
            if (!string.IsNullOrEmpty(g))
            {
                rs.Append(g);
                rs.Append(Tien[i]);
            }
        }

        string result = rs.ToString().Trim();
        if (string.IsNullOrEmpty(result)) return "Không đồng";
        
        result = char.ToUpper(result[0]) + result.Substring(1) + " đồng chẵn./.";
        return result.Replace("  ", " ");
    }

    private static string ReadGroup(string g, bool isFirst)
    {
        int n = int.Parse(g);
        if (n == 0) return "";

        int tram = n / 100;
        int chuc = (n % 100) / 10;
        int donvi = n % 10;

        StringBuilder rs = new StringBuilder();
        
        if (!isFirst || tram > 0) rs.Append(ChuSo[tram] + " trăm");

        if (chuc > 1)
        {
            rs.Append(ChuSo[chuc] + " mươi");
            if (donvi == 1) rs.Append(" mốt");
            else if (donvi > 0 && donvi != 5) rs.Append(ChuSo[donvi]);
            else if (donvi == 5) rs.Append(" lăm");
        }
        else if (chuc == 1)
        {
            rs.Append(" mười");
            if (donvi == 5) rs.Append(" lăm");
            else if (donvi > 0) rs.Append(ChuSo[donvi]);
        }
        else if (tram > 0 && donvi > 0)
        {
            rs.Append(" lẻ");
            rs.Append(ChuSo[donvi]);
        }
        else if (isFirst && donvi > 0)
        {
            rs.Append(ChuSo[donvi]);
        }

        return rs.ToString();
    }
}
