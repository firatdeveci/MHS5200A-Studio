using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
namespace MHS5200A.Studio;
public static class LocalizationTests
{
    static IEnumerable<DependencyObject> All(DependencyObject root){var seen=new HashSet<DependencyObject>();var queue=new Queue<DependencyObject>();queue.Enqueue(root);while(queue.Count>0){var item=queue.Dequeue();if(!seen.Add(item))continue;yield return item;if(item is Visual)for(int i=0;i<VisualTreeHelper.GetChildrenCount(item);i++)queue.Enqueue(VisualTreeHelper.GetChild(item,i));foreach(var child in LogicalTreeHelper.GetChildren(item).OfType<DependencyObject>())queue.Enqueue(child);}}
    public static async Task Run(Window window,List<string> passed)
    {
        void Check(bool value,string name){if(!value)throw new Exception(name);passed.Add(name);}
        var tabs=All(window).OfType<TabControl>().Single();int selected=tabs.SelectedIndex;bool previous=Localization.English;
        try{
            Localization.SetLanguage(false,false);Localization.ObserveTree(window);
            for(int i=0;i<4;i++){
                tabs.SelectedIndex=i;window.UpdateLayout();Localization.ObserveTree(window);await window.Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);
                var inputs=All(window).OfType<TextBox>().Where(b=>!b.IsReadOnly).Select(b=>(Box:b,Value:b.Text)).ToArray();var combos=All(window).OfType<ComboBox>().Select(b=>(Box:b,Index:b.SelectedIndex,Item:b.SelectedItem)).ToArray();
                var originals=All(window).OfType<TextBlock>().Where(b=>b.Text.Length>0).Select(b=>(Block:b,Text:b.Text)).ToArray();
                Localization.SetLanguage(true,false);window.UpdateLayout();await window.Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);
                Check(inputs.All(b=>b.Box.Text==b.Value)&&combos.All(b=>b.Box.SelectedIndex==b.Index&&Equals(b.Box.SelectedItem,b.Item)),$"Dil değişimi sekme {i+1}: girişler ve seçili değerler korunuyor");
                Check(All(window).OfType<TabItem>().Any(t=>Equals(t.Header,"03   Waveform Editor")),$"Dil değişimi sekme {i+1}: İngilizce sekme başlıkları yerinde");
                Check(All(window).OfType<TextBlock>().Any(t=>t.Text==new[]{"Invert","Frequency Sweep","Result / Freehand Drawing","XY Drawing Preview"}[i]),$"Dil değişimi sekme {i+1}: panel içeriği İngilizce gösteriliyor");
                Localization.SetLanguage(false,false);window.UpdateLayout();await window.Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);
                Check(originals.All(b=>b.Block.Text==b.Text),$"Dil değişimi sekme {i+1}: bütün görünen metinler Türkçeye geri dönüyor");
            }
            await CheckFirstVisit(window,Check);
            var notice=new TextBlock{Text="Bağlantı bekleniyor"};Localization.Observe(notice);Localization.SetLanguage(true,false);notice.Text="CH1: anlık değişiklik cihazdan doğrulandı.";Check(notice.Text=="CH1: live change confirmed by device.","Yeni cihaz durum mesajı seçili dilde anında gösteriliyor");notice.ToolTip="Cihaz yanıt vermedi: :rab";Check(Equals(notice.ToolTip,"Device did not respond: :rab"),"Sonradan eklenen hata açıklaması çevriliyor, protokol komutu korunuyor");Localization.SetLanguage(false,false);Check(notice.Text=="CH1: anlık değişiklik cihazdan doğrulandı.","Dinamik durum mesajının Türkçe aslı korunuyor");
            Localization.SetLanguage(true,false);Check(Localization.T("Arb 02 yuvasındaki kayıt bu çizimle değiştirilecek.\n2048 örnek yazılacak ve geri okunarak doğrulanacak.\nDevam edilsin mi?").Contains("Continue?")&&!Localization.T("XY hazırlığı tamamlanamadı; Arb yuvaları kısmen değişmiş olabilir.").Contains("hazırlığı"),"Yazma onayları ve hata mesajları İngilizceye çevriliyor");
            Check(Localization.T(":sab1")==":sab1"&&Localization.T("-12.5 V")=="-12.5 V","Dil katmanı seri komutları ve sayısal değerleri değiştirmiyor");
            string preference=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"mhs-language-"+Guid.NewGuid(),"language.txt");try{Check(!Localization.ReadPreference(preference),"Dil tercihi olmayan ilk açılışta Türkçe seçiliyor");Localization.SavePreference(preference,true);Check(Localization.ReadPreference(preference),"İngilizce dil seçimi sonraki açılış için kaydediliyor");Localization.SavePreference(preference,false);Check(!Localization.ReadPreference(preference),"Türkçeye dönüş tercihi kaydediliyor");}finally{if(System.IO.File.Exists(preference))System.IO.File.Delete(preference);System.IO.Directory.Delete(System.IO.Path.GetDirectoryName(preference)!);}
        }finally{Localization.SetLanguage(previous,false);tabs.SelectedIndex=selected;}
    }
    // Opens a tab for the first time while English is already active, as MainWindow does.
    static async Task CheckFirstVisit(Window window,Action<bool,string> check)
    {
        var box=new ComboBox{ItemsSource=new[]{"Doğrusal","Logaritmik"},SelectedIndex=0};
        var probeTabs=new TabControl();probeTabs.Items.Add(new TabItem{Header="1",Content=new Grid()});probeTabs.Items.Add(new TabItem{Header="2",Content=box});
        var probe=new Window{Width=300,Height=200,ShowActivated=false,ShowInTaskbar=false,Content=probeTabs};probe.Resources.MergedDictionaries.Add(window.Resources);
        probe.Loaded+=(_,_)=>Localization.ObserveTree(probe);
        probeTabs.SelectionChanged+=(_,e)=>{if(e.Source==probeTabs)probe.Dispatcher.BeginInvoke(()=>Localization.ObserveTree(probe));};
        try{
            Localization.SetLanguage(true,false);probe.Show();await probe.Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);
            probeTabs.SelectedIndex=1;await probe.Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);
            var texts=All(box).OfType<TextBlock>().Select(t=>t.Text).ToArray();check(texts.Contains("Linear")&&!texts.Contains("Doğrusal"),"İngilizcede ilk kez açılan sekmede seçili liste değeri çevriliyor");
            box.IsDropDownOpen=true;await probe.Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ContextIdle);
            var items=Enumerable.Range(0,box.Items.Count).Select(i=>box.ItemContainerGenerator.ContainerFromIndex(i)).OfType<DependencyObject>().SelectMany(All).OfType<TextBlock>().Select(t=>t.Text).ToArray();
            check(items.Contains("Linear")&&items.Contains("Logarithmic"),"İngilizcede ilk kez açılan listede seçenekler çevriliyor");box.IsDropDownOpen=false;
        }finally{probe.Close();Localization.SetLanguage(false,false);}
    }
}
