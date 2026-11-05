namespace AdvancedShoppingApp.Services;
public static class ProductCategorySuggester
{
    private static readonly (string Category,string[] Keywords)[] Rules =
    {
        ("کنسروها", new[]{"تن ماهی","تن‌ماهی","کنسرو","قوطی لوبیا","لوبیا قوطی","قوطی ذرت","ذرت قوطی","رب گوجه","کمپوت","ساردین","خوراک آماده"}),
        ("حبوبات", new[]{"لوبیا","عدس","نخود","لپه","ماش","باقلا"}),
        ("لبنیات", new[]{"شیر","ماست","پنیر","خامه","کره","دوغ","کشک"}),
        ("نوشیدنی‌ها", new[]{"آب معدنی","نوشابه","آبمیوه","دلستر","ماءالشعیر","چای سرد","قهوه آماده"}),
        ("تنقلات", new[]{"چیپس","پفک","بیسکویت","کیک","شکلات","آدامس","پاستیل","ویفر","آجیل"}),
        ("مواد شوینده", new[]{"مایع ظرفشویی","پودر لباسشویی","شامپو","جرم‌گیر","سفیدکننده","مایع دستشویی","نرم‌کننده","شیشه‌شوی"}),
        ("برنج و غلات", new[]{"برنج","ماکارونی","رشته","جو پرک","بلغور","آرد","گندم"}),
        ("روغن و چاشنی", new[]{"روغن","رب","سرکه","سس","آبلیمو","نمک","فلفل","ادویه"}),
        ("مواد پروتئینی", new[]{"مرغ","گوشت","ماهی","سوسیس","کالباس","همبرگر","میگو"}),
        ("بهداشت شخصی", new[]{"مسواک","خمیردندان","دستمال کاغذی","نوار بهداشتی","پوشک","دئودورانت","تیغ اصلاح"})
    };
    public static string? Suggest(string? productName)
    {
        if(string.IsNullOrWhiteSpace(productName)) return null;
        var name=Normalize(productName);
        // More specific canned-food patterns are evaluated before generic legumes.
        foreach(var rule in Rules)
            if(rule.Keywords.Any(k=>name.Contains(Normalize(k),StringComparison.Ordinal)))
                return rule.Category;
        return null;
    }
    private static string Normalize(string value)
    {
        return value.Trim().Replace('ي','ی').Replace('ك','ک').Replace("‌"," ")
            .Replace("ـ","").ToLowerInvariant();
    }
}
