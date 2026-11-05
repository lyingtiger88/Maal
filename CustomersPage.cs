using AdvancedShoppingApp.Models;
using AdvancedShoppingApp.Services;
using System.Globalization;
namespace AdvancedShoppingApp;
public sealed class CustomersPage : ContentPage
{
 readonly StoreDatabase db;
 readonly Entry name = new() { Placeholder="نام و نام خانوادگی مشتری", TextColor=Colors.Black };
 readonly Entry phone = new() { Placeholder="شماره تماس", Keyboard=Keyboard.Telephone, TextColor=Colors.Black };
 readonly Entry address = new() { Placeholder="نشانی", TextColor=Colors.Black };
 readonly Entry note = new() { Placeholder="توضیحات مشتری", TextColor=Colors.Black };
 readonly Entry amount = new() { Placeholder="مبلغ (واحد انتخاب‌شده)", Keyboard=Keyboard.Numeric, TextColor=Colors.Black };
 readonly Entry details = new() { Placeholder="شرح بدهی یا پرداخت", TextColor=Colors.Black };
 readonly Picker customerPicker = new() { Title="انتخاب مشتری", TextColor=Colors.Black };
 readonly Label balance = new() { TextColor=Color.FromArgb("#172B4D"), FontSize=18, FontAttributes=FontAttributes.Bold };
 readonly VerticalStackLayout debtors = new() { Spacing=8 };
 readonly VerticalStackLayout history = new() { Spacing=5 };
 List<Customer> customers = new();
 public CustomersPage(StoreDatabase database)
 {
    db=database; Title="مشتریان و بدهکاران"; FlowDirection=FlowDirection.RightToLeft;
    BackgroundColor=Color.FromArgb("#F4F7FB");
    var add=Btn("ثبت مشخصات مشتری","#2457C5");
    add.Clicked+=async (_,_)=>{
      if(string.IsNullOrWhiteSpace(name.Text)){await DisplayAlert("نام مشتری","نام مشتری الزامی است.","باشه");return;}
      try { await db.SaveCustomerAsync(new Customer {Name=name.Text.Trim(),Phone=phone.Text?.Trim()??"",Address=address.Text?.Trim()??"",Notes=note.Text?.Trim()??""});
      name.Text=phone.Text=address.Text=note.Text="";await RefreshAsync(); }
      catch(Exception ex){await DisplayAlert("خطا",ex.Message,"باشه");}
    };
    customerPicker.SelectedIndexChanged+=async (_,_)=>await RefreshLedgerAsync();
    var debt=Btn("ثبت بدهی","#B45309"); debt.Clicked+=async (_,_)=>await AddEntryAsync(false);
    var payment=Btn("ثبت پرداخت مشتری","#087F70"); payment.Clicked+=async (_,_)=>await AddEntryAsync(true);
    var refresh=Btn("بروزرسانی لیست","#2457C5");refresh.Clicked+=async (_,_)=>await RefreshAsync();
    Content=new ScrollView { Content=new VerticalStackLayout { Padding=18, Spacing=12, Children={
        Header("مشخصات مشتری"),name,phone,address,note,add,
        Header("حساب بدهی مشتری"),customerPicker,balance,amount,details,
        new Grid { ColumnDefinitions=new ColumnDefinitionCollection {new ColumnDefinition(GridLength.Star),new ColumnDefinition(GridLength.Star)},ColumnSpacing=8,
            Children={debt,payment} },
        Header("سوابق حساب"),history,
        Header("مشاهده بدهکاران"),refresh,debtors
    }}};
    Grid.SetColumn(payment,1);
 }
 static Label Header(string title)=>new(){Text=title,FontSize=21,FontAttributes=FontAttributes.Bold,TextColor=Color.FromArgb("#172B4D")};
 static Button Btn(string text,string color)=>new(){Text=text,BackgroundColor=Color.FromArgb(color),TextColor=Colors.White};
 protected override async void OnAppearing(){base.OnAppearing();await RefreshAsync();}
 public async Task RefreshAsync()
 {
   try{
    var previous=(customerPicker.SelectedItem as Customer)?.Id;
    customers=await db.GetCustomersAsync();
    customerPicker.ItemsSource=null;
    customerPicker.ItemDisplayBinding=new Binding(nameof(Customer.Name));
    customerPicker.ItemsSource=customers;
    customerPicker.SelectedItem=customers.FirstOrDefault(c=>c.Id==previous);
    debtors.Children.Clear();
    var balances=await db.GetDebtorBalancesAsync();
    if(balances.Count==0)debtors.Children.Add(new Label{Text="بدهکاری ثبت نشده است.",TextColor=Colors.Gray});
    foreach(var item in balances) {
      var button=Btn($"{item.Customer.Name} | {Money.Format(item.Balance)}","#E8EEFF");
      button.TextColor=Color.FromArgb("#172B4D");
      button.Clicked+=(_,_)=>customerPicker.SelectedItem=customers.First(c=>c.Id==item.Customer.Id);
      debtors.Children.Add(button);
    }
    await RefreshLedgerAsync();
   }catch(Exception ex){await DisplayAlert("خطا در نمایش مشتریان",ex.Message,"باشه");}
 }
 async Task RefreshLedgerAsync()
 {
   history.Children.Clear();
   if(customerPicker.SelectedItem is not Customer customer){balance.Text="مشتری انتخاب نشده است";return;}
   var entries=await db.GetCustomerLedgerAsync(customer.Id);
   balance.Text=$"مانده بدهی: {Money.Format(entries.Sum(x=>x.Amount))}";
   foreach(var entry in entries.OrderByDescending(x=>x.CreatedUtc))
       history.Children.Add(new Label {Text=entry.Display,TextColor=Color.FromArgb("#425466")});
 }
 async Task AddEntryAsync(bool payment)
 {
   if(customerPicker.SelectedItem is not Customer c){await DisplayAlert("مشتری","ابتدا مشتری را انتخاب کنید.","باشه");return;}
   var digits=(amount.Text??"").Replace('۰','0').Replace('۱','1').Replace('۲','2').Replace('۳','3').Replace('۴','4').Replace('۵','5').Replace('۶','6').Replace('۷','7').Replace('۸','8').Replace('۹','9').Replace('٬',',');
   if(!decimal.TryParse(digits,NumberStyles.Number,CultureInfo.InvariantCulture,out var value)||value<=0)
   {await DisplayAlert("مبلغ","مبلغ مثبت و معتبر وارد کنید.","باشه");return;}
   try {await db.AddCustomerLedgerEntryAsync(c.Id,payment?-Money.ToStored(value):Money.ToStored(value),details.Text?.Trim()??(payment?"دریافت وجه":"ثبت بدهی"));
        amount.Text=details.Text="";await RefreshAsync();}
   catch(Exception ex){await DisplayAlert("خطا",ex.Message,"باشه");}
 }
}
