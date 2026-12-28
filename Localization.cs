using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Data;
using System.Windows.Threading;
namespace MHS5200A.Studio;

// Localizes presentation properties only. Protocol values, selected indices and editable
// user data remain unchanged, so switching language never writes to the instrument.
public static class Localization
{
    public static bool English{get;private set;}
    public static event Action? Changed;
    static readonly ConditionalWeakTable<DependencyObject,Dictionary<DependencyProperty,Entry>> observed=new();
    static readonly List<WeakReference<DependencyObject>> elements=new();
    sealed class Entry{public string? Original;public bool Updating;}
    static readonly string preference=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MHS5200A-Studio","language.txt");
    static readonly Dictionary<string,string> catalog=LocalizationCatalog.Data.Split('\n',StringSplitOptions.RemoveEmptyEntries).Select(l=>l.TrimEnd('\r').Split(" => ",2,StringSplitOptions.None)).Where(p=>p.Length==2).ToDictionary(p=>p[0],p=>p[1],StringComparer.Ordinal);
    static readonly Regex words=new(string.Join("|",catalog.Keys.OrderByDescending(k=>k.Length).Select(k=>@"(?<![\p{L}])"+Regex.Escape(k)+@"(?![\p{L}])")),RegexOptions.CultureInvariant);
    public static string T(string value){if(!English||value.Length==0)return value;if(catalog.TryGetValue(value,out var translated))return translated;return words.Replace(value,m=>catalog[m.Value]);}
    public static void Initialize(bool persist=true)
    {
        English=persist&&ReadPreference(preference);
        EventManager.RegisterClassHandler(typeof(FrameworkElement),FrameworkElement.LoadedEvent,new RoutedEventHandler((sender,_)=>Observe((FrameworkElement)sender)),true);
    }
    public static void SetLanguage(bool english,bool save=true)
    {
        if(English==english)return;English=english;
        foreach(Window window in Application.Current.Windows)ObserveTree(window);
        for(int i=elements.Count-1;i>=0;i--){if(!elements[i].TryGetTarget(out var element)){elements.RemoveAt(i);continue;}if(observed.TryGetValue(element,out var properties))foreach(var pair in properties)Apply(element,pair.Key,pair.Value);if(element is UIElement ui)ui.InvalidateVisual();}
        Changed?.Invoke();
        if(save)try{SavePreference(preference,english);}catch{/* Language still changes if preferences cannot be written. */}
    }
    internal static bool ReadPreference(string path){try{return File.Exists(path)&&File.ReadAllText(path).Trim()=="en";}catch{return false;}}
    internal static void SavePreference(string path,bool english){Directory.CreateDirectory(Path.GetDirectoryName(path)!);File.WriteAllText(path,english?"en":"tr");}
    public static void ObserveTree(DependencyObject root)
    {
        var seen=new HashSet<DependencyObject>();void Visit(DependencyObject item){if(!seen.Add(item))return;if(item is FrameworkElement element)Observe(element);if(item is Visual)for(int i=0;i<VisualTreeHelper.GetChildrenCount(item);i++)Visit(VisualTreeHelper.GetChild(item,i));foreach(var child in LogicalTreeHelper.GetChildren(item).OfType<DependencyObject>())Visit(child);}Visit(root);
    }
    public static void Observe(FrameworkElement element)
    {
        if(!observed.TryGetValue(element,out _)){observed.Add(element,new());elements.Add(new(element));}
        if(element is TextBlock block&&!InsideInput(block))Watch(block,TextBlock.TextProperty);
        if(element is ContentControl content&&element is not ComboBoxItem)Watch(content,ContentControl.ContentProperty);
        if(element is HeaderedContentControl header)Watch(header,HeaderedContentControl.HeaderProperty);
        Watch(element,FrameworkElement.ToolTipProperty);
        if(element is ComboBox combo&&combo.ItemTemplate is null&&combo.DisplayMemberPath.Length==0){var factory=new FrameworkElementFactory(typeof(TextBlock));factory.SetBinding(TextBlock.TextProperty,new Binding{Converter=new DisplayConverter()});combo.ItemTemplate=new DataTemplate{VisualTree=factory};combo.SelectionChanged+=(_,_)=>combo.Dispatcher.BeginInvoke(()=>ObserveTree(combo));combo.DropDownOpened+=(_,_)=>combo.Dispatcher.BeginInvoke(()=>{for(int i=0;i<combo.Items.Count;i++)if(combo.ItemContainerGenerator.ContainerFromIndex(i) is DependencyObject item)ObserveTree(item);},DispatcherPriority.Loaded);
            // A combo on an unopened tab is observed before its selection text exists; translate again once it is laid out.
            combo.Loaded+=(_,_)=>ObserveTree(combo);if(combo.IsLoaded)combo.Dispatcher.BeginInvoke(()=>ObserveTree(combo),DispatcherPriority.Loaded);}
    }
    static bool InsideInput(DependencyObject element){for(var parent=VisualTreeHelper.GetParent(element);parent is not null;parent=VisualTreeHelper.GetParent(parent))if(parent is TextBox)return true;return false;}
    static void Watch(DependencyObject element,DependencyProperty property)
    {
        var values=observed.GetOrCreateValue(element);if(values.ContainsKey(property))return;
        var entry=new Entry{Original=element.GetValue(property) as string};values[property]=entry;
        DependencyPropertyDescriptor.FromProperty(property,element.GetType()).AddValueChanged(element,(_,_)=>{if(entry.Updating)return;entry.Original=element.GetValue(property) as string;Apply(element,property,entry);});Apply(element,property,entry);
    }
    static void Apply(DependencyObject element,DependencyProperty property,Entry entry){if(entry.Original is null)return;string text=T(entry.Original);if(Equals(element.GetValue(property),text))return;entry.Updating=true;try{element.SetCurrentValue(property,text);}finally{entry.Updating=false;}}
    sealed class DisplayConverter:IValueConverter{public object Convert(object value,Type targetType,object parameter,CultureInfo culture)=>value?.ToString()??"";public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>throw new NotSupportedException();}
    public static MessageBoxResult Show(string message,string caption)=>MessageBox.Show(T(message),T(caption));
    public static MessageBoxResult Show(string message,string caption,MessageBoxButton buttons,MessageBoxImage image)=>MessageBox.Show(T(message),T(caption),buttons,image);
}
