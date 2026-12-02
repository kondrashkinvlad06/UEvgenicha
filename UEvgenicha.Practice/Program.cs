using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Documents;
using System.Windows.Shapes;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using Microsoft.Win32;
using System.Media;
namespace UEvgenicha.Practice;
public static class Program
{
    [STAThread] public static void Main() => new Application().Run(new PracticeWindow());
}
public sealed class PracticeWindow : Window
{
    readonly TextBox output = new() { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, FontSize = 15, Padding = new Thickness(12) };
    readonly Canvas canvas = new() { Height = 115, Background = Brushes.WhiteSmoke, ClipToBounds = true };
    readonly SoundPlayer player = new();
    MemoryStream? audio;
    readonly HttpClient http = new() { BaseAddress = new Uri("http://localhost:5195/"), Timeout = TimeSpan.FromSeconds(10) };
    public PracticeWindow()
    {
        Title = "У Евгенича — учебные модули"; Width = 1000; Height = 730; MinWidth = 720; MinHeight = 550;
        Background = new SolidColorBrush(Color.FromRgb(245,247,244));
        var root = new DockPanel { Margin = new Thickness(20) }; Content = root;
        var head = new TextBlock { Text = "У Евгенича | Дополнительные задания", FontSize = 27, FontWeight = FontWeights.Bold, Margin = new Thickness(0,0,0,12) };
        DockPanel.SetDock(head,Dock.Top); root.Children.Add(head);
        var help = new TextBlock { Text = "F2 — случайные объекты, F3 — анимация, F4 — дополнительное окно. Для БД запусти сервер магазина.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,0,0,10) };
        DockPanel.SetDock(help,Dock.Top); root.Children.Add(help);
        var buttons = new WrapPanel(); DockPanel.SetDock(buttons,Dock.Top); root.Children.Add(buttons);
        void Add(string label, Action action) { var b = new Button { Content = label, Padding = new Thickness(12,9,12,9), Margin = new Thickness(0,0,8,8), Background = new SolidColorBrush(Color.FromRgb(40,86,63)), Foreground = Brushes.White }; b.Click += (_,_) => Guard(action); buttons.Children.Add(b); }
        Add("Случайные объекты", RandomObjects); Add("Анимация", Animate); Add("Аудио", PlayAudio); Add("Стоп аудио", () => player.Stop()); Add("Открыть TXT", OpenText); Add("Сохранить TXT", SaveText); Add("Новое окно", NewWindow); Add("Печать", Print); Add("Потоки", Threads); Add("Реестр Windows", RegistryDemo); Add("C# — примеры", LanguageDemo); Add("Рефакторинг", RefactorDemo);
        var db = new Button { Content = "Загрузить товары из БД", Padding = new Thickness(12,9,12,9), Margin = new Thickness(0,0,8,8) }; db.Click += async (_,_) => { db.IsEnabled = false; try { await LoadProducts(); } catch(Exception ex) { output.Text = ex.Message; } finally { db.IsEnabled = true; } }; buttons.Children.Add(db);
        DockPanel.SetDock(canvas,Dock.Top); root.Children.Add(canvas); root.Children.Add(output);
        PreviewKeyDown += (_,e) => { if(e.Key == Key.F2) Guard(RandomObjects); else if(e.Key == Key.F3) Guard(Animate); else if(e.Key == Key.F4) Guard(NewWindow); else return; e.Handled = true; };
        Closed += (_,_) => { player.Stop(); player.Dispose(); audio?.Dispose(); http.Dispose(); };
        output.Text = "Выберите учебный модуль. Данные магазина не изменяются.";
    }
    void Guard(Action action) { try { action(); } catch(Exception ex) { output.Text = "Ошибка: " + ex.Message; } }
    void RandomObjects() { canvas.Children.Clear(); var r = Random.Shared; for(int i=0;i<12;i++) { var shape = new Ellipse { Width = 18, Height = 18, Fill = new SolidColorBrush(Color.FromRgb((byte)r.Next(256),(byte)r.Next(256),(byte)r.Next(256))) }; Canvas.SetLeft(shape,r.NextDouble()*Math.Max(0,canvas.ActualWidth-18)); Canvas.SetTop(shape,r.Next(0,90)); canvas.Children.Add(shape); } output.Text = "Сгенерировано 12 объектов со случайными координатами и цветами."; }
    void Animate() { canvas.Children.Clear(); var shape = new Rectangle { Width=42,Height=42,RadiusX=8,RadiusY=8,Fill=Brushes.SeaGreen }; Canvas.SetTop(shape,32); Canvas.SetLeft(shape,0); canvas.Children.Add(shape); shape.BeginAnimation(Canvas.LeftProperty,new DoubleAnimation(0,Math.Max(0,canvas.ActualWidth-42),TimeSpan.FromSeconds(2)){AutoReverse=true,RepeatBehavior=new RepeatBehavior(2)}); output.Text="Анимация: перемещение прямоугольника, 2 повторения."; }
    void PlayAudio() { player.Stop(); audio?.Dispose(); audio = new MemoryStream(); using(var w=new BinaryWriter(audio,Encoding.ASCII,true)) { const int rate=22050,n=11025; w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(36+n*2);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);w.Write(Encoding.ASCII.GetBytes("data"));w.Write(n*2);for(int i=0;i<n;i++)w.Write((short)(5000*Math.Sin(2*Math.PI*440*i/rate)*Math.Min(1,Math.Min(i,n-1-i)/500.0))); } audio.Position=0; player.Stream=audio;player.Play();output.Text="Воспроизведение синтезированного WAV: 440 Гц, 0,5 с."; }
    void OpenText() { var d=new OpenFileDialog{Filter="Текстовые документы|*.txt"};if(d.ShowDialog()==true)output.Text=File.ReadAllText(d.FileName); }
    void SaveText() { var d=new SaveFileDialog{Filter="Текстовые документы|*.txt",FileName="report.txt"};if(d.ShowDialog()==true)File.WriteAllText(d.FileName,output.Text,Encoding.UTF8); }
    void NewWindow() => new Window{Owner=this,Title="Дополнительное окно",Width=470,Height=330,Content=new TextBox{Text=output.Text,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(10)}}.Show();
    void Print() { var d=new PrintDialog();if(d.ShowDialog()==true){var doc=new FlowDocument(new Paragraph(new Run(output.Text))){FontSize=12,PagePadding=new Thickness(40),ColumnWidth=Math.Max(1,d.PrintableAreaWidth-80),PageWidth=d.PrintableAreaWidth,PageHeight=d.PrintableAreaHeight};d.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator,"У Евгенича — отчёт");} }
    async Task LoadProducts() { var rows=await http.GetFromJsonAsync<List<ProductRow>>("api/products") ?? new(); output.Text="Товары из PostgreSQL через ASP.NET Core API\n\n"+string.Join("\n",rows.Select(p=>$"{p.Id}. {p.Name} — {p.Price:F2} руб., остаток {p.Stock}"))+ $"\n\nВсего: {rows.Count}"; }
    async void Threads() { try { output.Text="Потоки выполняются…"; var result=await Task.Run(()=> {var lines=new System.Collections.Concurrent.ConcurrentQueue<string>();var a=new Thread(()=>lines.Enqueue($"Поток A: {Environment.CurrentManagedThreadId}, сумма 1–100 = {Enumerable.Range(1,100).Sum()}"));var b=new Thread(()=>lines.Enqueue($"Поток B: {Environment.CurrentManagedThreadId}, сумма 1–200 = {Enumerable.Range(1,200).Sum()}"));lines.Enqueue($"До запуска A: {a.ThreadState}");a.Start();b.Start();a.Join();b.Join();lines.Enqueue($"После Join A: {a.ThreadState}");return string.Join("\n",lines);});output.Text=result; } catch(Exception ex){output.Text=ex.Message;} }
    void RegistryDemo() { using var key=Registry.CurrentUser.CreateSubKey(@"Software\UEvgenicha\Practice"); key.SetValue("Theme","Green",RegistryValueKind.String);output.Text=@"HKCU\Software\UEvgenicha\Practice"+"\nTheme = "+key.GetValue("Theme")+"\nЗапись выполнена только в собственный раздел пользователя."; }
    void RefactorDemo() { int[] ids=Enumerable.Range(1,5000).ToArray(); int[] queries=Enumerable.Range(2500,1000).ToArray(); var sw=System.Diagnostics.Stopwatch.StartNew(); int oldCount=queries.Count(x=>ids.Contains(x)); sw.Stop(); var oldTicks=sw.ElapsedTicks; sw.Restart(); var index=ids.ToHashSet(); int newCount=queries.Count(index.Contains); sw.Stop(); output.Text=$"Линейный поиск: {oldCount}, {oldTicks} ticks\nHashSet (включая построение): {newCount}, {sw.ElapsedTicks} ticks\nРезультаты совпадают: {oldCount==newCount}\nЗамеры демонстрационные, зависят от JIT и нагрузки."; }
    unsafe void LanguageDemo() { int value=7;int* ptr=&value;*ptr+=3;var basket=new Basket();basket.Changed+=(_,_)=>{};basket.Add(new Money(350));basket.Add(new Money(1290));int[] numbers={1,2,3,4};output.Text=$"Массив: {string.Join(", ",numbers)}\nСтрока: {"магазин".ToUpperInvariant()}\nЦикл: сумма {numbers.Sum()}\nРекурсия: 5! = {Algorithms.Factorial(5)}\nУказатель: {value}\nИндексатор: {basket[0].Amount}\nПерегрузка +: {(basket[0]+basket[1]).Amount}\nИнтерфейс и коллекция: {basket.Total()}\nСобытие: {basket.ChangeCount}\nАтрибут: {typeof(Basket).GetCustomAttributes(false).OfType<ModuleAttribute>().Single().Name}"; }
}
public sealed record ProductRow(long Id,string Name,decimal Price,int Stock);
