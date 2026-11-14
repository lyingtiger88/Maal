using System.Globalization;
using System.Text.RegularExpressions;

namespace AdvancedShoppingApp.Services;

public enum SmartCommandKind { Unknown, AddToCart, Price, Stock, Debt, Expense, Reminder }
public sealed record SmartCommand(SmartCommandKind Kind, string Query, int Quantity = 1, decimal Amount = 0);
public static class SmartCommandParser
{
    public static string Normalize(string? text)
    {
        var s = (text ?? "").Trim().Replace('ي','ی').Replace('ك','ک').Replace('ۀ','ه').Replace("\u200c"," ");
        const string persian = "۰۱۲۳۴۵۶۷۸۹";
        const string arabic = "٠١٢٣٤٥٦٧٨٩";
        for (var i=0;i<10;i++) { s=s.Replace(persian[i],(char)('0'+i)); s=s.Replace(arabic[i],(char)('0'+i)); }
        return Regex.Replace(s, @"\s+", " ").Trim();
    }

    public static SmartCommand Parse(string? input)
    {
        var value=Normalize(input);
        if (string.IsNullOrWhiteSpace(value)) return new(SmartCommandKind.Unknown, "");
        if (value.StartsWith("قیمت ") || value.StartsWith("قیمتِ "))
            return new(SmartCommandKind.Price, Clean(value[5..]));
        if (value.StartsWith("موجودی "))
            return new(SmartCommandKind.Stock, Clean(value[7..]));
        if (value.StartsWith("بدهی ") || value.StartsWith("طلب "))
            return new(SmartCommandKind.Debt, Clean(value[(value.StartsWith("بدهی ") ? 5 : 4)..]));
        if (value.StartsWith("هزینه "))
        {
            var m=Regex.Match(value, @"^هزینه\s+(?<n>[\d,٬]+)(?:\s+(?<desc>.*))?$");
            if (m.Success && decimal.TryParse(m.Groups["n"].Value.Replace(",","").Replace("٬",""),
                NumberStyles.Integer, CultureInfo.InvariantCulture,out var amount) && amount>0)
                return new(SmartCommandKind.Expense,m.Groups["desc"].Value.Trim(),1,amount);
            return new(SmartCommandKind.Unknown,value);
        }
        if (value.StartsWith("یادآوری "))
            return new(SmartCommandKind.Reminder, value[8..].Trim());
        if (value.StartsWith("بفروش ")) value=value[6..].Trim();
        if (value.StartsWith("فاکتور ")) value=value[7..].Trim();
        var match=Regex.Match(value, @"^(?<count>\d+)\s*(?:تا|عدد|بسته|قوطی)?\s+(?<name>.+)$");
        if (match.Success && int.TryParse(match.Groups["count"].Value,out var count) && count is >0 and <=10000)
            return new(SmartCommandKind.AddToCart,Clean(match.Groups["name"].Value),count);
        var numbers = new Dictionary<string,int> {
            ["یک"]=1,["یه"]=1,["دو"]=2,["سه"]=3,["چهار"]=4,["پنج"]=5,
            ["شش"]=6,["هفت"]=7,["هشت"]=8,["نه"]=9,["ده"]=10 };
        var first=value.Split(' ',2);
        if(first.Length==2 && numbers.TryGetValue(first[0],out var wordCount))
        {
            var item=Regex.Replace(first[1],@"^(تا|عدد|بسته|قوطی)\s+","");
            return new(SmartCommandKind.AddToCart,Clean(item),wordCount);
        }
        return new(SmartCommandKind.AddToCart,Clean(value));
    }

    private static string Clean(string input) =>
        Normalize(input).Trim(' ','.','،','؟','?');
}
