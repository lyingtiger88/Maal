using AdvancedShoppingApp.Models;
using System.Net;
using System.Text;

namespace AdvancedShoppingApp.Services;

public static class StoreCatalogExporter
{
    public static async Task<string> CreateAsync(string storeName, IReadOnlyList<Product> products)
    {
        var escapedName=WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(storeName)?"فروشگاه مال":storeName);
        var html=new StringBuilder();
        html.Append("""
<!DOCTYPE html><html lang="fa" dir="rtl"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>کاتالوگ فروشگاه</title><style>
*{box-sizing:border-box}body{margin:0;background:#f3f7fb;color:#15293d;font-family:Tahoma,Arial,sans-serif}
header{background:#123d48;color:#fff;padding:28px 18px;text-align:center}header h1{margin:0 0 8px}
main{max-width:1100px;margin:auto;padding:24px 15px}
h2{border-bottom:2px solid #e3eaf1;padding-bottom:9px}
.grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(185px,1fr));gap:14px}
.card{padding:12px;background:#fff;border:1px solid #dce6ef;border-radius:15px;box-shadow:0 3px 8px #00000009}
.photo{height:128px;width:100%;object-fit:contain;background:#f5f7fa;border-radius:10px}
.icon{font-size:58px;height:128px;display:grid;place-items:center;background:#f5f7fa;border-radius:10px}
.price{font-weight:bold;color:#087f70}.stock{font-size:12px;color:#65758b}
footer{padding:20px;text-align:center;color:#65758b;font-size:12px}
</style></head><body><header><h1>
""");
        html.Append(escapedName);
        html.Append("</h1><div>کاتالوگ محصولات</div></header><main>");
        foreach(var group in products.OrderBy(x=>x.Category).ThenBy(x=>x.Name)
                     .GroupBy(x=>string.IsNullOrWhiteSpace(x.Category)?"سایر محصولات":x.Category))
        {
            html.Append("<section><h2>").Append(WebUtility.HtmlEncode(group.Key)).Append("</h2><div class='grid'>");
            foreach(var p in group)
            {
                html.Append("<article class='card'>");
                var path=p.ImageSourcePath;
                if(p.HasImage && new FileInfo(path).Length<=1_500_000)
                {
                    var extension=Path.GetExtension(path).ToLowerInvariant();
                    var mime=extension switch {".png"=>"image/png",".webp"=>"image/webp",_=>"image/jpeg"};
                    var bytes=await File.ReadAllBytesAsync(path);
                    html.Append("<img class='photo' alt='تصویر محصول' src='data:")
                      .Append(mime).Append(";base64,").Append(Convert.ToBase64String(bytes)).Append("'>");
                }
                else html.Append("<div class='icon'>").Append(WebUtility.HtmlEncode(p.IconGlyph)).Append("</div>");
                html.Append("<h3>").Append(WebUtility.HtmlEncode(p.Name)).Append("</h3><p class='price'>")
                    .Append(WebUtility.HtmlEncode(Money.Format(p.SellingPrice))).Append("</p><p class='stock'>")
                    .Append(p.StockQuantity>0?"موجود":"ناموجود").Append("</p></article>");
            }
            html.Append("</div></section>");
        }
        html.Append("</main><footer>قیمت و موجودی مربوط به زمان تهیه این فایل است؛ پیش از خرید استعلام کنید.</footer></body></html>");
        var file=Path.Combine(FileSystem.CacheDirectory,"maal-catalog-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".html");
        await File.WriteAllTextAsync(file,html.ToString(),Encoding.UTF8);
        return file;
    }
}
