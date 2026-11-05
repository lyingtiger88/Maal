using System.Globalization;
namespace AdvancedShoppingApp.Services;
/// <summary>Amounts stored in SQLite are always in toman; rial is a display/input unit only.</summary>
public static class Money
{
 public static string Unit {get;private set;}="تومان";
 public static bool IsRial=>Unit=="ریال";
 public static event Action? Changed;
 public static void SetUnit(string? unit)
 {
    Unit=unit=="ریال"?"ریال":"تومان";
    Changed?.Invoke();
 }
 public static decimal Display(decimal toman)=>IsRial?toman*10m:toman;
 public static decimal ToStored(decimal input)=>IsRial?input/10m:input;
 public static string Format(decimal toman)=>$"{Display(toman):N0} {Unit}";
 public static string Number(decimal toman)=>Display(toman).ToString("N0",CultureInfo.InvariantCulture);
 public static decimal ParseInput(string? value)
 {
    var n=(value??"").Trim().Replace('۰','0').Replace('۱','1').Replace('۲','2').Replace('۳','3').Replace('۴','4').Replace('۵','5').Replace('۶','6').Replace('۷','7').Replace('۸','8').Replace('۹','9').Replace('٬',',').Replace('٫','.');
    if(!decimal.TryParse(n,NumberStyles.Number,CultureInfo.InvariantCulture,out var v))
      throw new FormatException("مبلغ معتبر نیست.");
    return ToStored(v);
 }
}
public class MoneyConverter : Microsoft.Maui.Controls.IValueConverter
{
 public object Convert(object? value,Type targetType,object? parameter,CultureInfo culture)
 {
   return value is decimal number?Money.Format(number):"";
 }
 public object ConvertBack(object? value,Type targetType,object? parameter,CultureInfo culture)=>throw new NotSupportedException();
}
